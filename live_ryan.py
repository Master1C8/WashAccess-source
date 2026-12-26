"""Render the continuous English first shift from Unity frames and stereo output."""
import argparse
import hashlib
import inspect
import json
from pathlib import Path
import re
import subprocess as sp
from types import SimpleNamespace

from PIL import Image, ImageDraw
from ryan_video import draw, font, parse, views, tunnel, FPS, RATE
from ryan_layout import NAVY, WHITE, LIGHT, GOLD, MINT, SKY, PANEL, LINE, MUTED, wrap, paint_plate, encode

from tutorial_modes import NAMES, OUTPUT, OUTPUTS, TASKS, mode_of, check_controls, task_chapters
REPLY = re.compile(r"Reply (\d+) of (\d+)\. (.+)")
STATES = dict(zip('WaitingToAppear WalkingToWindow WaitingToBeLetIn WaitingOnIntroDialogue WalkingToWash WaitingOnBeingWashed WaitingOnExitButton WalkingToExit Exited'.split(),
    ['Wake up', 'Ryan approaches', 'Meet Ryan', 'At the window', 'Ryan enters', 'Wash Ryan', 'Open the exit gate', 'Ryan leaves', 'Shift complete']))

def require(ok,msg):
    if not ok:raise ValueError(msg)

def speech(events):
    lines=[]
    for t,k,x in events:
        if k!='spoken':continue
        role,n,hz,words=x.split(' ',3)
        require(not re.search('[а-яА-ЯёЁ]',words),f'Non-English speech at {t}, {words}')
        if lines:lines[-1][1]=min(lines[-1][1],t)
        lines.append([t,t+int(n)/int(hz),int(role),words])
    return lines

def replies(events,partial=False):
    # A group consists entirely of focus events heard before the real Enter press.
    group=[]
    menus={}
    for t,k,x in events:
        if k=='spoken' and x.startswith('5 '):
            m=REPLY.fullmatch(x.split(' ',3)[3])
            require(m,f'Missing position at {t}')
            group.append((t,int(m[1]),int(m[2]),m[3]))
        if k=='keys' and x=='Enter' and group:
            require(group,f'No reply read before Enter at {t}')
            n=group[0][2]
            require([r[1] for r in group]==list(range(1,n+1))+([1] if n>1 else []),group)
            require(all(r[2]==n for r in group) and group[0][3]==group[-1][3],group)
            labels=tuple(row[3] for row in group[:n])
            for at,i,_,_ in group:menus[at]=(i,labels)
            group=[]
    require(partial or not group,'Unconfirmed menu')
    return menus

def check_pacing(events,frames):
    # Ambient reaction descriptions can accompany continuous work. The
    # line itself, every reply and invitations still require a response gap.
    keys=[(t,x) for t,k,x in events if k=='keys' and x]
    spoken=[(t,x.split(' ',3)) for t,k,x in events if k=='spoken']
    task=''
    for i,(t,(role,n,hz,s)) in enumerate(spoken):
        end=t+int(n)/int(hz)
        if role not in ('1','5') and not s.startswith(('F2 describes','The dragon','Upper landing','Wash bay')):continue
        following=spoken[i+1][0] if i+1<len(spoken) else frames/FPS
        require(following+.001>=end,('Truncated speech',s))
        if role=='0' and s=='The dragon reacts to the cold water':
            task=next((x for at,k,x in reversed(events) if at<=t and k=='task'),'')
            if task=='Rinse':
                allowed=set('YIJKLWASD')|{'Enter','LeftCtrl','RightShift'}
                require(all('Y' in key.split(',') and set(key.split(','))<=allowed
                            for at,key in keys if t<at<end+.65),'Non-rinse input during reaction')
                continue
        nextkey=next((at for at,key in keys if at>t),frames/FPS)
        require(nextkey>=end+.65,('Early input',s,nextkey-t))

def check_bucket(lines):
    """The first shift has one bucket. Compare readings until the next dip or refill."""
    remaining=None
    failures=[]
    for at,_,role,text in lines:
        if role!=0:continue
        if 'Bucket filled' in text or 'Bucket already full' in text:
            remaining=100
        if 'Bucket empty' in text:
            remaining=0
        reading=re.search(r'Bucket water (\d+) percent',text)
        if not reading:continue
        amount=int(reading[1])
        if 'Sponge wet.' in text or remaining is None:
            remaining=amount
        elif amount!=remaining:
            failures.append(f'{at:.3f}s expected {remaining}, heard {amount}')
    require(not failures,'Stale bucket reading: '+', '.join(failures))

def check(take,events,frames):
    log=(take/'game.log').read_text()
    require('[four] saved and stopped levelIndex=1' in log and '[lesson] end frames=' in log,'Incomplete recording')
    require(not re.search(r'Exception:|\[watchdog\]|\[lesson\] FAIL|speech retry scheduled|id level_2 value True|FAILED TO SAVE',log),'Capture error')
    states=list(STATES)
    require(re.findall(r'^Dragon state changed: (\w+) -> (\w+)$',log,re.M)==list(zip(states,states[1:])),'Unexpected visitor sequence')
    profile,=re.findall(r'^\[WA\] installed (.+)$',log,re.M)
    root=Path(profile).resolve()
    require(root.parent==(Path.home()/'Library/Application Support/org.washaccess.test').resolve(),'Wrong profile')
    save,=root.glob('*/slot1/savegame.dgn')
    data=json.loads(save.read_text())
    require([r['levelIndex'] for r in data if 'levelIndex' in r]==[1] and
            [r['boolValue'] for r in data if r.get('id')=='level_1_complete']==[True],'Missing first save')
    require(sorted(int(x.stem) for x in take.glob('0*.jpg'))==list(range(frames)),'Frame gap')
    lines=speech(events)
    require([s for _,_,r,s in lines if r==1]==['Ryan pauses.' if s in ('...','…') else s for _,k,s in events if k=='line'],'Dialogue mismatch')
    mode=mode_of(events)
    check_controls(events)
    if mode!='guided':
        help_line,=[row for row in lines if row[3].startswith('F2 describes')]
        require(help_line[1]-help_line[0]>42 and all(k in help_line[3] for k in ('F3','F4','W, A, S, D','I, J, K, L','arrow keys','or C','O reports','Enter to yip','Shift T','Escape','Z repeats')),'Short F1')
    require([x for t,k,x in events if k=='invite']==['window','wash','done'],'Missing invitation')
    require(sum('wants to talk' in s and s.startswith('The dragon') for _,_,_,s in lines)==3,'Missing voiced invitation')
    require(all(any(k=='contact' and x==name for _,k,x in events) for name in ['dragon','kobold']),'Missing contacts')
    require(any(k=='breath' and float(x.split()[0])>.25 and float(x.split()[1])<7 for _,k,x in events),'No nearby breathing')
    require('[sponge] progress ' in log and '[rinse] foam ' in log,'Incomplete cleaning')
    menus=replies(events)
    keys=[(t,x) for t,k,x in events if k=='keys' and x]
    require(sum(k=='choice' for _,k,_ in events)==15 and sum(x=='Tab' for t,x in keys)==9,'Unexpected dialogue branch')
    if mode=='mixed':
        legs=leg_passes(events)
        require(legs,'Missing leg comparison')
        a,b,_,_,_,_=legs
        manual=[(t,x.split(',')) for t,x in keys if a<=t<b]
        require(all('F4' not in keys for t,keys in manual),'F4 during manual wash')
        for combo in [('LeftShift','Y'),('Y','O'),('Y','Enter')]:
            require(any(set(combo)<=set(keys) for _,keys in manual),combo)
        require(any(set(keys)&set('IJKL') and 'Enter' in keys for _,keys in manual),'Missing manual strokes')
        require(any(set(keys)&set('WASD') for _,keys in manual),'Missing manual travel')
        require(any('Radar.' in text and 'front leg' in text for t,_,_,text in lines if a<=t<b),'No leg announcement')
    if mode=="guided":check_bucket(lines)
    check_pacing(events,frames)
    print('Save SHA256',hashlib.sha256(save.read_bytes()).hexdigest())
    print(frames,'frames,',len(lines),'spoken prompts,',sum(r==1 for _,_,r,_ in lines),'Ryan cues,',len(menus),'reply readings')

def leg_passes(events,partial=False):
    markers={x:t for t,k,x in events if k=='leg'}
    readings=[]
    for t,k,x in events:
        if k=='legs':
            side,*counts=x.split()
            readings.append((t,side,*map(int,counts)))
    if not readings or 'start' not in markers:return None
    start=markers['start']
    end=markers.get('covered',markers.get('pass',float('inf')))
    auto=markers.get('automatic',float('inf'))
    side=readings[0][1]
    require(all(x[1]==side and x[3]==readings[0][3] and x[5]==readings[0][5] for x in readings),'Leg mapping changed')
    left='Left' if side=='.l' else 'Right'
    right='Right' if side=='.l' else 'Left'
    manual=[row for row in readings if start<=row[0]<end]
    changed=[row for old,row in zip(readings,readings[1:]) if row[0]>=auto and row[6] and row[4]>old[4]]
    # Foam can brush a few neighbouring points before the actual pass.
    # Chapter the sustained interval with the greatest increase on this leg.
    groups=[]
    for old,row in zip(readings,readings[1:]):
        if row[0]<auto or not row[6] or row[4]<=old[4]:continue
        if not groups or row[0]-groups[-1][1]>3:groups.append([row[0],row[0],0])
        groups[-1][1]=row[0]
        groups[-1][2]+=row[4]-old[4]
    first,last,gain=max(groups,key=lambda g:g[2],default=(float('inf'),float('inf'),0))
    if not partial:
        require(start<end<auto<first<=last and manual and changed,'Missing separate leg passes')
        require(not any(r[6] for r in manual),'Assistance running during manual segment')
        require(manual[0][2]==0 and manual[-1][2]>=.99*manual[-1][3]>0,'Manual leg incomplete')
        require(max(r[4] for r in manual)<.1*manual[0][5],'Opposite leg washed before F4')
        require(max(r[4] for r in changed)>.8*changed[0][5]>0,'Automatic leg incomplete')
        require(gain>.4*changed[0][5] and last>first,'No sustained F4 pass')
        print('Manual',left,start,end,manual[-1][2:6],'Automatic',right,auto,first,last,max(r[4] for r in changed),changed[0][5])
    return start,end,first,last,left,right

def cards(events,frames,partial,start_frame=0):
    menus=replies(events,partial)
    # Brief notices can be overtaken by the next game event. Reserve a second
    # row for the incoming message instead of replacing the first in a flash.
    voices=[(t,x.split(' ',3)) for t,k,x in events if k=='spoken']
    rows={}
    for (at,a),(next_at,b) in zip(voices,voices[1:]):
        if a[0]==b[0]=='0' and next_at-at<.95:
            rows[at]=(a[3],'')
            rows[next_at]=(a[3],b[3])
    mode=mode_of(events)
    comparison=leg_passes(events,partial)
    changes={0:('Wake up','','WashAccess','',None,None,'')}
    manual=False
    auto=False
    last_call=''
    f4={t:x for t,k,x in events if k=='guide' and x in ('tap','hold')}
    highlight=None
    state='Wake up'
    key=''
    label='WashAccess'
    words=''
    menu=None
    ryan=''
    chosen=''
    for t,k,x in events:
        f=round(t*FPS)
        if f>=frames:break
        if k=='state':state=STATES[x]
        elif k=='task':
            state=TASKS[x]
            key=''
        elif k=='leg':
            manual=x=='start'
            if manual:key=''
            if x=='automatic':auto=True
        elif k=='legs' and comparison:
            start,end,first,last,side,other=comparison
            if manual:highlight=('Manual wash',side+' front leg')
            elif auto and 'F4' in last_call:
                highlight=('Automatic wash',other+' front leg') if first<=t<=last+1 else None
            else:highlight=None
        elif k=='keys':
            last_call=x
            if manual:
                # Preserve the teaching panel across small steering and posture corrections.
                if 'O' in x.split(','):key='Y + O'
                elif 'Enter' in x:key='Y + Enter'
                elif 'E' in x.split(','):key='E'
                elif 'Y' in x and key in ('','E'):key='Shift + Y'
            elif x and mode=='guided':
                bits=set(x.split(','))
                # Label the current technique. Do not flash each small turn.
                if 'Y' in bits:
                    if 'O' in bits:key='Y + O'
                    elif 'Enter' in bits:key='Y + Enter'
                    elif key not in ('Y + O','Y + Enter'):key='Y'
                elif 'R' in bits:key='R'
                elif 'N' in bits:key='Shift + N' if 'LeftShift' in bits else 'N'
                elif len(bits)==1:key=x
            elif mode=='assisted' and x=='F4':
                key='Hold F4' if f4.get(t)=='hold' else 'Tap F4'
            elif mode=='assisted' and key=='Hold F4' and not x:
                key='Release F4'
            elif x:key=x
            if not manual and not x and highlight and highlight[0]=='Automatic wash':highlight=None
            if key=='Enter' and menu:
                label='Reply confirmed'
                chosen=menu[1][menu[0]-1]
        elif k=='spoken':
            r,_,_,words=x.split(' ',3)
            if r=='1':ryan=words
            else:chosen=''
            label={'1':'Ryan','5':'Your reply','6':'Menu'}.get(r,'WashAccess')
            menu=menus.get(t)
            if menu:words=ryan
            elif t in rows:words=rows[t]
        else:continue
        if k=='leg' and not manual:highlight=None
        changes[f]=(state,key,label,words,menu,highlight,chosen)
    last=None
    initial=max(f for f in changes if f<=start_frame)
    for f,item in sorted(changes.items()):
        if f<initial:continue
        if item==last:continue
        last=item
        state,key,label,words,menu,highlight,chosen=item
        img=Image.new('RGB',(1920,538),NAVY)
        d=ImageDraw.Draw(img)
        d.line((22,14,1898,14),fill=LINE,width=3)
        if highlight:
            method,leg=highlight
            tone=GOLD if method=='Manual wash' else MINT
            draw(d,26,66,method,46,tone,True)
            draw(d,480,66,leg,44,WHITE,True)
        else:draw(d,26,66,state,46,WHITE,True)
        if key:
            draw(d,1650,66,'Controls' if highlight or mode=='guided' else 'Last key',32,MUTED,anchor='rm')
            d.rounded_rectangle((1676,30,1898,103),10,fill=SKY)
            draw(d,1787,66,key,37,NAVY,True,'mm',limit=200)
        if isinstance(words,tuple):
            for j,message in enumerate(words):
                y=208+j*192
                d.rounded_rectangle((22,y-83,1898,y+83),15,fill=PANEL)
                draw(d,54,y,'WashAccess' if j==0 else 'Update',36,MINT if j==0 else GOLD,True)
                if message:wrap(draw,font,d,366,y,message,1460,40,LIGHT,2)
        elif highlight and not menu:
            d.rounded_rectangle((22,125,1898,301),16,fill=PANEL)
            if method=='Manual wash':
                draw(d,55,180,'Left Shift + Y    Scan the nearest front leg. Keep Y held.     Y + O    Check your aim.',37,GOLD,True,limit=1780)
                draw(d,55,254,'W A S D    Move.     I J K L    Aim.     Enter    Scrub.     E    Wet the sponge at the bucket.',35,LIGHT,limit=1780)
            else:
                draw(d,55,180,'Hold F4    WashAccess moves, aims and scrubs.',40,MINT,True)
                draw(d,55,254,'Release F4 to stop. The assistant can continue to other areas.',36,LIGHT)
            draw(d,40,362,label,32,SKY,True)
            if words:wrap(draw,font,d,40,446,words,1820,38,WHITE,3)
        elif menu:
            i,options=menu
            draw(d,28,179,'Ryan',39,SKY,True)
            wrap(draw,font,d,309,179,words,1540,40,LIGHT,2)
            draw(d,28,296,'Replies',37,GOLD,True)
            draw(d,28,353,f'{i} of {len(options)}',32,LIGHT)
            for n,option in enumerate(options,1):
                y=296+86*(n-1)
                active=i==n
                confirmed=label=='Reply confirmed'
                tone=MINT if confirmed else GOLD
                d.rounded_rectangle((290,y-38,1898,y+38),12,fill=PANEL,outline=tone if active else PANEL,width=3)
                draw(d,323,y,str(n),36,tone if active else LIGHT,True)
                draw(d,403,y,option,39,WHITE,True,limit=1245)
                if active:draw(d,1862,y,'Selected' if confirmed else 'Focus',31,tone,True,'rm')
        elif chosen and label=='Ryan':
            d.rounded_rectangle((22,128,1898,260),16,fill=PANEL)
            draw(d,54,194,'Selected reply',34,MINT,True)
            draw(d,362,194,chosen,38,LIGHT,limit=1500)
            draw(d,54,378,'Ryan',41,SKY,True)
            wrap(draw,font,d,362,378,words,1490,44,WHITE,3)
        elif words.startswith('F2 describes'):
            draw(d,28,123,'F1    •    Available controls',39,MINT,True)
            # Keep both columns fixed for the entire spoken list.
            before,sep,after=words.partition('F checks')
            require(sep,'Unknown F1 structure')
            d.line((955,182,955,494),fill=LINE,width=3)
            for x,s in [(28,before),(983,sep+after)]:
                wrap(draw,font,d,x,337,s,905,32,LIGHT,9)
        else:
            d.rounded_rectangle((22,132,1898,492),18,fill=PANEL)
            draw(d,65,204,label,40,SKY if label=='Ryan' else MINT,True)
            if words:wrap(draw,font,d,65,344,words,1765,49,WHITE,4)
        yield f,img

def panels(work,events,frames,partial,start=0):
    paint_plate(draw,views,tunnel,live=True,mode=mode_of(events)).save(work/'plate.png')
    paths=[]
    for offset,img in cards(events,frames,partial,start):
        frame=max(0,offset-start)
        name=f'panel-{frame:06}.png'
        img.save(work/name,compress_level=2)
        paths.append((frame,name))
    listing=['ffconcat version 1.0']
    for (f,name),end in zip(paths,[n for n,_ in paths[1:]]+[frames-start]):
        listing.extend(['file '+name,'option framerate 24',f'duration {(end-f)/24:.9f}'])
    (work/'panels.txt').write_text('\n'.join(listing)+'\n')
    return paths

# Encode immutable sections while the game is still running. A later render
# checks every input and panel before reusing a section. Boundaries use whole seconds.
SECTION=120*FPS
def render_sections(take,work,ev,n,partial):
    chunks=[]
    total=n if not partial else max(0,(n-28*FPS)//SECTION*SECTION)
    for start in range(0,total,SECTION):
        end=min(start+SECTION,total)
        chunk=work/f'part-{start:06}'
        chunk.mkdir(exist_ok=True)
        paths=panels(chunk,ev,end,partial,start)
        digest=hashlib.sha256(inspect.getsource(encode).encode())
        for f in ['plate.png','panels.txt']+[p for _,p in paths]:
            digest.update((chunk/f).read_bytes())
        for i in range(start,end):
            digest.update((take/f'{i:06}.jpg').read_bytes())
        stamp=chunk/'signature.txt'
        picture=chunk/'picture.mp4'
        def signature():
            return digest.hexdigest()+' '+hashlib.sha256(picture.read_bytes()).hexdigest()
        if not (picture.exists() and stamp.exists() and stamp.read_text()==signature()):
            print('Encoding',start,end,flush=True)
            model=SimpleNamespace(start=start,holds=[],frames=end-start,rawframes=end-start)
            encode(take,chunk,model,paths)
            actual=sp.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_entries',
                                     'stream=nb_frames','-of','csv=p=0',str(picture)])
            require(int(actual)==end-start,'Section length')
            stamp.write_text(signature())
        else:print('Verified section',start,end,flush=True)
        chunks.append('file '+str(picture.relative_to(work)))
    if partial:return
    (work/'sections.txt').write_text('\n'.join(chunks)+'\n')
    sp.run(['ffmpeg','-nostdin','-v','error','-y','-f','concat','-safe','0','-i',str(work/'sections.txt'),
            '-c','copy',str(work/'picture.mp4')],check=True)

def stamp(seconds):
    ms=round(seconds*1000)
    return f'{ms//3600000:02}:{ms//60000%60:02}:{ms//1000%60:02},{ms%1000:03}'

def tracks(work,events,frames):
    cues=[]
    chapters=[(0,'Wake up')]
    mode=mode_of(events)
    if mode=='mixed':
        start,end,first,last,left,right=leg_passes(events)
        automatic,=[t for t,k,x in events if k=='leg' and x=='automatic']
        chapters.extend([(start,'Manual wash | '+left+' front leg'),(end,'Check progress'),
                         (automatic,'F4 assistance'),(first,'Automatic wash | '+right+' front leg'),
                         (last,'Continue scrubbing')])
    else:chapters.extend(task_chapters(events))
    for t,k,x in events:
        if k=='state' and x not in ('WaitingToAppear','WalkingToWindow','Exited'):
            chapters.append((t,STATES[x]))
        if k=='invite' and x!='window':chapters.append((t,'Talk to Ryan' if x=='wash' else 'Say goodbye'))
        if mode=='mixed' and k=='spoken' and 'Assisting. Pick up the Sprayer' in x:chapters.append((t,'Rinse the foam'))
    chapters.sort()
    chapters.append((frames/FPS,''))
    metadata=[';FFMETADATA1','title=WashAccess | First shift with Ryan']
    if mode in NAMES:metadata[1]+=' | '+NAMES[mode]
    for (t,label),(end,_) in zip(chapters,chapters[1:]):
        if end>t:
            metadata.extend(['[CHAPTER]','TIMEBASE=1/1000',f'START={round(t*1000)}',f'END={round(end*1000)}','title='+label])
    (work/'chapters.txt').write_text('\n'.join(metadata)+'\n')
    lines=speech(events)
    for idx,(t,end,r,words) in enumerate(lines):
        if t>=frames/FPS:break
        limit=lines[idx+1][0] if idx+1<len(lines) else frames/FPS
        who={1:'Ryan',5:'Kobold',6:'Menu'}.get(r,'WashAccess')
        end=min(limit,max(t+1.5,end+.15))
        # The entire controls list is visible throughout F1. Split long subtitle
        # packets at sentence boundaries, keeping the measured utterance endpoints.
        blocks=['']
        for sentence in re.split(r'(?<=\.) +',words):
            if len(blocks[-1])+len(sentence)>104 and blocks[-1]:blocks.append('')
            blocks[-1]=(blocks[-1]+' '+sentence).strip()
        weights=[len(s)+6*s.count(',')+4*s.count('.') for s in blocks]
        start=t
        for n,block in enumerate(blocks):
            stop=t+(end-t)*sum(weights[:n+1])/sum(weights)
            if stop-start>=.05:cues.append((start,stop,who+' — '+block))
            start=stop
    # Only add spatial events in available gaps in the speech track.
    for actor,description in [('dragon','Ryan approaches with heavy footsteps'),('kobold','Kobold footsteps')]:
        hits=[t for t,k,x in events if k=='contact' and x==actor]
        for t in hits:
            if not any(a<t+1.7 and b>t for a,b,_ in cues) and sum(t<=p<t+1.7 for p in hits)>=3:
                cues.append((t,t+1.7,'['+description+']'));break
    for t,k,x in events:
        if k=='breath' and float(x.split()[0])>.32 and float(x.split()[1])<6 and not any(a<t+1.8 and b>t for a,b,_ in cues):
            cues.append((t,t+1.8,'[Ryan breathes nearby]'));break
    (work/'english.srt').write_text('\n\n'.join(f'{i}\n{stamp(t)} --> {stamp(b)}\n{s}' for i,(t,b,s) in enumerate(sorted(cues),1))+'\n')

def output_gain(take):
    # A single constant for both channels. Leave headroom for AAC reconstruction.
    import numpy as np
    raw=np.memmap(take/'audio.f32',mode='r',dtype='<f4')
    peak=max(float(abs(raw[i:i+RATE*10]).max()) for i in range(0,len(raw),RATE*10))
    require(peak>0,'Silent capture')
    return min(1.,.82/peak)

def package(take,work,path):
    path.parent.mkdir(exist_ok=True,parents=True)
    sp.run(['ffmpeg','-nostdin','-v','error','-n','-i',str(work/'picture.mp4'),
            '-f','f32le','-ar',str(RATE),'-ac','2','-i',str(take/'audio.f32'),
            '-i',str(work/'english.srt'),'-i',str(work/'chapters.txt'),
            '-map','0:v','-map','1:a','-map','2:s','-map_metadata','3','-map_chapters','3',
            '-c:v','copy','-af',f'volume={output_gain(take):.9f}','-c:a','aac','-b:a','288k','-c:s','mov_text',
            '-metadata:s:a:0','language=eng','-metadata:s:a:0','handler_name=Game and WashAccess',
            '-metadata:s:s:0','language=eng','-disposition:a:0','default','-disposition:s:0','0',
            '-movie_timescale','1000','-movflags','+faststart',str(path)],check=True)

def verify_chapters(info,metadata):
    expected=re.findall(r'TIMEBASE=1/1000\nSTART=(\d+)\nEND=(\d+)\ntitle=(.+)',metadata)
    require(len(expected)>=8 and len(info['chapters'])==len(expected),'Chapter count')
    for (a,b,title),row in zip(expected,info['chapters']):
        require(row['tags']['title']==title and
                abs(float(row['start_time'])*1000-int(a))<1 and
                abs(float(row['end_time'])*1000-int(b))<1,'Chapter boundary '+title)

def verify(take,path,n):
    import numpy as np
    info=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_streams','-show_chapters',str(path)]))
    verify_chapters(info,(take/'live/chapters.txt').read_text())
    streams=info['streams']
    v,=[s for s in streams if s['codec_type']=='video']
    a,=[s for s in streams if s['codec_type']=='audio']
    sub,=[s for s in streams if s['codec_type']=='subtitle']
    require((v['width'],v['height'],int(v['nb_frames']),v['avg_frame_rate'])==(2560,1440,n,'24/1'),'Frame count or size')
    require(a['channels']==2 and a['disposition']['default'] and a['tags']['language']=='eng','Audio layout')
    require(sub['tags']['language']=='eng' and len(info['chapters'])>=6,'Captions or chapters')
    require(abs(float(a['duration'])-n/FPS)<.05,'Clock drift')
    sp.run(['ffmpeg','-nostdin','-v','error','-xerror','-i',str(path),'-map','0:v','-an','-f','null','-'],check=True)
    raw=np.memmap(take/'audio.f32',mode='r',dtype='<f4').reshape(-1,2)
    cmd=['ffmpeg','-nostdin','-v','error','-xerror','-i',str(path),'-map','0:a:0','-f','f32le','-']
    gain=output_gain(take)
    energy=error=peak=0.
    count=0
    with sp.Popen(cmd,stdout=sp.PIPE) as proc:
        while True:
            part=proc.stdout.read(8*RATE)
            if not part:break
            wave=np.frombuffer(part,dtype='<f4').reshape(-1,2)
            ref=raw[count:count+len(wave)]*gain
            peak=max(peak,float(abs(wave).max()))
            energy+=float((ref**2).sum())
            error+=float(((ref-wave[:len(ref)])**2).sum())
            count+=len(wave)
    require(proc.returncode==0 and abs(count-len(raw))<=1024,'Audio length')
    require(energy>0 and error/energy<.06,'Encoded track differs from Unity output')
    require(peak<=1.,'Decoded signal clips')
    print('Decoded stereo samples',count,'peak',peak,'gain',gain,'relative error',error/energy)
    print(sp.check_output(['shasum','-a','256',str(path)]).decode().strip())

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('take',type=Path)
    parser.add_argument('--output',type=Path)
    parser.add_argument('--mode',choices=OUTPUTS,help='Require this recorded control mode')
    mode=parser.add_mutually_exclusive_group()
    mode.add_argument('--preview',type=float)
    mode.add_argument('--prepare',action='store_true')
    mode.add_argument('--check-only',action='store_true')
    mode.add_argument('--verify',action='store_true')
    args=parser.parse_args()
    take=args.take
    partial=args.preview is not None or args.prepare
    ev,n=parse(take,partial)
    mode=mode_of(ev)
    require(not args.mode or args.mode==mode,'Unexpected control mode')
    if not args.output:args.output=OUTPUTS[mode]
    for label,path in OUTPUTS.items():
        require(mode==label or args.output.resolve()!=path.resolve(),'Wrong delivery filename')
    if not partial:check(take,ev,n)
    if args.check_only:return
    if args.verify:return verify(take,args.output,n)
    if args.preview is not None:require(0<=round(args.preview*FPS)<n,'Preview frame not yet captured')
    else:require(not args.output.exists(),'Output exists')
    work=take/('review' if args.preview is not None else 'live')
    work.mkdir(exist_ok=True)
    if args.preview is not None:
        paths=panels(work,ev,n,partial)
        movie=SimpleNamespace(holds=[],frames=n,rawframes=n)
        return encode(take,work,movie,paths,args.preview)
    render_sections(take,work,ev,n,partial)
    if args.prepare:return
    tracks(work,ev,n)
    package(take,work,args.output)
    verify(take,args.output,n)

if __name__=='__main__':main()
