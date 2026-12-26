"""Assemble the two English editions of the first-shift keyboard lesson."""
from pathlib import Path
from functools import lru_cache
from bisect import bisect_right
import argparse
import hashlib
import re
import subprocess as sp

import numpy as np
from PIL import Image, ImageDraw, ImageFont

FPS, RATE = 24, 48000
W, H, w, h = 1920, 1080, 616, 346
NAVY, WHITE, MINT, MUTED = '#0a101b', '#f7f9ff', '#68e8ce', '#bbc8da'
GOLD, RULE = '#ffcd78', '#304157'
views = ('Severely reduced visual acuity', 'Original view', 'Tunnel vision',
         'Silhouettes only', 'Very low contrast', 'Light perception only')
places = [(20+632*(i%3),112+398*(i//3)) for i in range(6)]
titles = ('Wake up', 'Meet Ryan', 'Open the gate', 'Prepare the sponge',
          'Wash Ryan', 'Rinse the foam', 'Say goodbye', 'Finish the shift')
legend = (('F1','Controls'),('F2','Status'),('F3','Next step'),('F4','Assist'))
@lru_cache(None)
def font(n,bold=False):
    return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial'+(' Bold' if bold else '')+'.ttf',n)

def draw(d,x,y,s,size=24,color=WHITE,bold=False,anchor='lm',limit=None):
    f=font(size,bold)
    if limit:
        while f.getlength(s)>limit and size>20:
            size-=1
            f=font(size,bold)
        assert f.getlength(s)<=limit,(s,limit)
    d.text((x,y),s,font=f,fill=color,anchor=anchor)

def template():
    board=Image.new('RGB',(W,H),NAVY)
    d=ImageDraw.Draw(board)
    draw(d,20,34,'WashAccess',34,WHITE,True)
    draw(d,260,34,'First shift with Ryan',34,MINT,True)
    draw(d,1900,35,'Automated play    /    Illustrative simulations    /    Individual experiences vary',22,MUTED,anchor='rm')
    d.rectangle((20,64,1899,68),fill=RULE)
    for i,(x,y) in enumerate(places):
        draw(d,x,y-21,views[i],24,MINT if i==1 else WHITE,True)
        if i==1:d.rounded_rectangle((x-3,y-3,x+w+2,y+h+2),5,fill=MINT)
        d.rectangle((x,y,x+w-1,y+h-1),fill='black')
    d.line((20,874,1900,874),fill=RULE,width=2)
    d.line((20,989,1900,989),fill=RULE,width=2)
    return board

base=template()
strip_base=Image.new('RGB',(W,280),NAVY)
strip_base.paste(base.crop((0,0,W,72)),(0,0))
strip_base.paste(base.crop((0,872,W,H)),(0,72))
yy,xx=np.mgrid[:h,:w]
u=np.clip((1-np.hypot(xx-w/2,yy-h/2)/(.069*h))/.18,0,1)
tunnel=Image.fromarray(np.uint8(255*u*u*(3-2*u)))
def overlay(path):
    # The video graph supplies the six synchronized views under this plate.
    plate=base.convert('RGBA')
    for i,(x,y) in enumerate(places):
        plate.paste((0,0,0,0),(x,y,x+w,y+h))
        if i==2:plate.paste((0,0,0,255),(x,y,x+w,y+h),Image.eval(tunnel,lambda v:255-v))
    plate.save(path/'plate.png')

def clock(t):
    return f'{int(t)//60:02}:{int(t)%60:02}'

class Timeline:
    def __init__(self,events):
        self.events=sorted(events,key=lambda e:e[0])
        self.times=[e[0] for e in self.events]
    def at(self,t):
        return self.events[bisect_right(self.times,t)-1]

def events(log):
    return [(int(t)/1000,kind,value or '') for t,kind,value in
            re.findall(r'^\[take\] (\d+) (\w+)(?: (.*))?$',log,re.M)]

def action(name):
    for prefix,label in [
        ('Окно','Walk to the window'),('Взять: Губка','Pick up the sponge'),
        ('Смочить губку','Wet the sponge'),('Мою участок','Scrub the dirty areas'),
        ('Поговорить','Approach Ryan to talk'),('Вернуть: Губка','Return the sponge'),
        ('Взять: Распылитель','Pick up the sprayer'),('Смываю пену','Rinse off the foam'),
        ('Кнопка ворот. Впустить','Let Ryan in'),('Кнопка ворот. Выпустить','Let Ryan out'),
        ('Поставить ведро','Place the bucket under the tap'),('Набрать воду','Fill the bucket'),
        ('Взять: Ведро','Pick up the bucket')]:
        if name.startswith(prefix): return label
    raise ValueError('Unknown interaction '+name)

def parse(folder,preview):
    log=(folder/'game.log').read_text()
    assert 'musicMuted=True' in log
    assert not re.search(r'Exception:|\[lesson\] FAIL|\[watchdog\]|Exited ->|\[WA\] assistance',log)
    end=re.search(r'\[lesson\] end frames=(\d+) samples=(\d+)',log)
    if not preview:
        assert end and '[four] saved and stopped levelIndex=1' in log
        assert log.count('WalkingToExit -> Exited')==1 and 'id level_1_complete value True' in log
        assert 'Running node Ryan_1_Outro' in log
        assert (folder/'audio.txt').read_text()=='48000 2'
        assert (folder/'audio.f32').stat().st_size==int(end[2])*8
        assert abs(int(end[2])-int(end[1])*RATE/FPS)<RATE*.04
        for n,s,c in re.findall(r'\[lesson\] frame=(\d+) samples=(\d+) clock=([\d.]+)',log):
            assert abs(int(n)-1-float(c)*FPS)<.1 and abs(int(s)/RATE-int(n)/FPS)<.04
    frames=int(end[1]) if end else len(list(folder.glob('0*.jpg')))-1
    return events(log),frames

class Lesson:
    def __init__(self,ev,frames):
        self.ev=ev
        self.rawframes=frames
        self.frames=frames+12*FPS
        self.duration=self.frames/FPS
        self.keys=Timeline([(0,'')]+[(t,x) for t,k,x in ev if k=='keys'])
        self.meter=Timeline([(0,0,0)]+[(t,*map(int,x.split())) for t,k,x in ev if k=='meter'])
        self.controls=[(t,x) for t,k,x in ev if k=='guide']
        self.work=[(t,action(x[9:])) for t,k,x in ev if k=='speech' and x.startswith('Помогаю. ')]
        self.states={x:t for t,k,x in ev if k=='state'}
        self.invites={x:t for t,k,x in ev if k=='invite'}
        self.dips=[t for t,k,x in ev if k=='speech' and x.startswith('Губка намочена')]
        steps=[(0,'Wake up on the upper landing')]
        changes=[(0,0)]
        for t,k,x in ev:
            if k=='speech' and x.startswith('Помогаю. '):
                verb=action(x[9:])
                steps.append((t,verb))
                if verb=='Scrub the dirty areas' and changes[-1][1]<4:changes.append((t,4))
                if verb=='Pick up the sprayer' and changes[-1][1]<5:changes.append((t,5))
            if k=='invite':
                steps.append((t,'Ryan is waiting at the window' if x=='window' else 'Ryan wants to talk'))
                if x in ('window','done'):changes.append((t,1 if x=='window' else 6))
            if k=='state':
                if x=='WalkingToWash':steps.append((t,'Wait for Ryan to reach the wash bay'))
                if x=='WaitingOnBeingWashed':
                    steps.append((t,'Check the wash bay'));changes.append((t,3))
                if x=='WaitingOnExitButton':steps.append((t,'Find the gate button'))
                if x=='WalkingToExit':
                    steps.append((t,'Let Ryan leave the wash bay'));changes.append((t,7))
            if k=='line':steps.append((t,'Follow the conversation'))
            if k=='choice' or (k=='speech' and x.startswith('Ответ ')):steps.append((t,'Choose your reply'))
            if k=='guide':
                if x=='next':
                    if changes[-1][1]==1 and t>self.states.get('WaitingOnIntroDialogue',1e9):
                        changes.append((t,2))
                    steps.append((t,'Ask for the next step'))
                if x in ('help','status','floor','progress','release'):
                    steps.append((t,dict(help='Learn the four keys',status='Locate Ryan',floor='Check the wash bay',
                                         progress='Check water and progress',release='Release F4 to stop')[x]))
        self.chapters=Timeline(changes)
        self.steps=Timeline(steps)

    def input(self,t):
        at,key=self.keys.at(t)
        if not key and at and t-at<.69:
            old,prev=self.keys.at(at-.01)
            if at-old<.35:key=prev
        return key,at

    def strip(self,n,sub):
        t=n/FPS
        board=strip_base.copy()
        d=ImageDraw.Draw(board)
        _,section=self.chapters.at(t)
        for i in range(len(titles)):
            x=20+i*235
            d.rectangle((x,64,x+234,68),fill=NAVY)
            d.rectangle((x,64,x+229,68),fill=MINT if i<=section else RULE)
        _,verb=self.steps.at(t)
        _,clean,foam=self.meter.at(t)
        if section in (4,5):
            score=f'Clean {min(clean//100,100)}%     Foam {min((foam+99)//100,100)}%'
        elif section>=6:score='Wash complete'
        else:score='Stereo audio   /   English guide'
        draw(d,645,35,score,23,MINT,True,limit=390)
        draw(d,20,107,f'{section+1:02}  /  08',23,MUTED,True)
        draw(d,155,107,titles[section],30,MINT,True)
        draw(d,600,107,verb,26,WHITE,True,limit=650)
        key,at=self.input(t)
        if key:
            label={'Period':'Period','Enter':'Enter'}.get(key,key)
            if key=='F4' and t-at>.45:label='Holding F4'
            d.rounded_rectangle((1596,86,1760,128),7,fill=MINT)
            draw(d,1678,107,label,24,NAVY,True,'mm')
        draw(d,1900,107,clock(t),21,MUTED,anchor='rm')
        _,until,role,line=sub.at(t)
        if t>=until:
            role='Tip'
            line=('Press F1 to hear the controls for this moment.' if section==0 else
                  'Press the period key to continue. Use Tab and Enter to choose a reply.' if verb in ('Follow the conversation','Choose your reply') else
                  'Release F4 to stop. Press F2 to check your progress.' if section in (4,5) else
                  'Ryan is leaving. The first shift ends when he exits.' if section==7 else
                  'Press F3 for guidance. Tap F4 to perform one step.')
        draw(d,20,156,"Tip" if role=="Narrator" else role,25,GOLD if role=='Narrator' else MINT,True)
        draw(d,155,156,line,28,WHITE,limit=1730)
        for j,(button,name) in enumerate(legend):
            x=20+455*j
            hot=key==button
            d.rounded_rectangle((x,210,x+68,258),8,fill=MINT if hot else '#1a293c',outline=MINT if hot else '#425974',width=2)
            draw(d,x+34,234,button,24,NAVY if hot else WHITE,True,'mm')
            draw(d,x+88,234,name,24,MINT if hot else MUTED,True)
        draw(d,1900,234,'Scripted input',20,MUTED,anchor='rm')
        return board

def closing_card(work):
    card=Image.new('RGB',(W,H),NAVY)
    d=ImageDraw.Draw(card)
    draw(d,160,124,'WashAccess',38,WHITE,True)
    draw(d,1760,124,'First shift with Ryan    /    08 of 08',32,MINT,True,'rm')
    d.rectangle((160,186,1760,192),fill=MINT)
    draw(d,160,302,'Shift complete',80,WHITE,True)
    draw(d,160,405,'Ryan has left the wash bay. The game has saved the first shift.',38,MUTED)
    for i,label in enumerate(('Hear the available controls, including F2, F3 and F4.',
                              'Check your location, tools and progress.',
                              'Ask what to do next.',
                              'Tap for one step. Hold to continue. Release to stop.')):
        y=556+116*i
        d.rounded_rectangle((160,y-36,262,y+36),10,fill=MINT)
        draw(d,211,y,'F'+str(i+1),36,NAVY,True,'mm')
        draw(d,304,y,label,36,WHITE,True)
    card.save(work/'end.png')

def encode(folder,work,lesson,captions,preview=None,start=0,cut=None,filename='picture.mp4'):
    overlay(work)
    closing_card(work)
    sub=Timeline([(0,0,'','')]+captions)
    # All effects use the same source frame. Use the same blur, field aperture,
    # contrast and spatial averaging as in the earlier three-row lesson.
    graph=(
        '[0:v]scale=616:346:flags=lanczos:out_range=tv,setsar=1,format=yuv420p,split=6[a][b][c][d][e][f];'
        '[a]scale=26:16:flags=area,scale=616:346:flags=bilinear,gblur=sigma=9:steps=3[blur];'
        '[d]scale=12:8:flags=area,scale=616:346:flags=bilinear,'
        "lutyuv=y='if(lt(val,92),42,161)':u=128:v=128,gblur=sigma=12:steps=3[sil];"
        '[e]gblur=sigma=3:steps=3,'
        "lutyuv=y='141+0.055*(val-126)':u='128+0.055*(val-128)':v='128+0.055*(val-128)'[low];"
        '[f]format=gray,scale=1:1:flags=area,scale=616:346:flags=neighbor,format=yuv420p[light];'
        '[blur][b][c][sil][low][light]xstack=inputs=6:layout=0_0|632_0|1264_0|0_398|632_398|1264_398:fill=black,'
        'pad=1920:1080:20:112[tiles];'
        '[tiles][1:v]overlay=0:0[layout];[2:v]split[top][bottom];'
        '[top]crop=1920:72:0:0[head];[bottom]crop=1920:208:0:72[foot];'
        f'[layout]tpad=stop_mode=clone:stop={lesson.frames-lesson.rawframes}[extended];'
        '[extended][head]overlay=0:0:shortest=1[upper];[upper][foot]overlay=0:872:shortest=1[body];'
        f"[body][3:v]overlay=enable='gte(n,{lesson.rawframes-start})',format=yuv420p[out]")
    if preview is not None:start=round(preview*FPS)
    total=(cut or lesson.frames)-start if preview is None else 1
    cmd=['ffmpeg','-nostdin','-v','error','-y','-filter_complex_threads','3',
         '-framerate','24','-start_number',str(start),'-threads','2','-i',str(folder/'%06d.jpg'),
         '-i',str(work/'plate.png'),'-f','rawvideo','-pix_fmt','rgb24','-s','1920x280','-r','24','-i','pipe:0',
         '-i',str(work/'end.png'),'-filter_complex',graph,'-map','[out]','-frames:v',str(total)]
    if preview is None:
        cmd+=['-c:v','libx264','-threads','4','-crf','17','-preset','veryfast','-g','48','-pix_fmt','yuv420p',
              '-color_primaries','bt709','-color_trc','bt709','-colorspace','smpte170m',str(work/filename)]
    else:cmd+=[str(work/'preview.png')]
    with sp.Popen(cmd,stdin=sp.PIPE) as proc:
        for n in range(start,start+total):
            proc.stdin.write(lesson.strip(n,sub).tobytes())
            if not n%720:print('Picture',n,'of',start+total,flush=True)
        proc.stdin.close()
        if proc.wait():raise RuntimeError('picture encode failed')

def script(lesson):
    lines=[]
    def guide(at,text,stop=None):
        lines.append((at,'Guide',text,stop))
    def note(at,text,stop=None):
        lines.append((at,'Narrator',text,stop))
    def control(key):
        return next(t for t,k in lesson.controls if k==key)
    def work(verb):
        return next(t for t,x in lesson.work if x==verb)
    def state(name):
        return lesson.states[name]
    def after(at,key):
        return next(t for t,k,x in lesson.ev if t>at and k=='keys' and x==key)
    def at_control(at,verb):
        return next(t for t,name in lesson.controls if name==verb and t>at)
    # The first line leads into F1. Responses follow the recorded key, and a
    # spoken instruction gets a reaction interval before the next key.
    guide(.12,'Press F one for help.',control('help'))
    guide(control('help')+.08,'F two describes the scene. F three suggests a step. F four does it for you.')
    guide(lesson.invites['window']+.14,'Ryan is at the window. Press F two.',control('status'))
    guide(control('status')+.1,'Upper landing. Ryan is below you, at ten o’clock.')
    next_steps=[t for t,k in lesson.controls if k=='next']
    guide(next_steps[0]-2.45,'Press F three.',next_steps[0])
    guide(next_steps[0]+.08,'Go to the window. Tap F four once.',after(next_steps[0],'F4'))
    note(work('Walk to the window')+.65,'One tap takes the kobold downstairs and starts the conversation.')
    start=state('WaitingOnIntroDialogue')
    guide(start-3.95,'Use the period key for the next line.',after(start,'Period'))
    answer=next(t for t,k,x in lesson.ev if k=='choice')
    guide(answer+.2,'Review replies with Tab. Press Enter to answer.',after(answer,'Enter'))
    note(answer+8.1,'The helper stops at each choice. You decide what the kobold says.')
    note(answer+19.6,'Ryan wants to come inside. First finish the conversation.')
    guide(next_steps[1]+.1,'Open the gate. Tap F four.',after(next_steps[1],'F4'))
    note(work('Let Ryan in')+.25,'Listen for the gate as the kobold reaches the button.')
    gate=state('WalkingToWash')
    guide(gate+1.35,'Wait for Ryan to settle. Then press F two.',control('floor'))
    guide(control('floor')+.12,'Wash bay. Your hands are empty. Press F three.',next_steps[2])
    guide(next_steps[2]+.1,'Hold F four to pick up and wet the sponge.',after(next_steps[2],'F4'))
    note(work('Pick up the sponge')+.15,'Listen for the splash at the bucket.',lesson.dips[0])
    guide(lesson.dips[0]+.52,'Release F four to stop.',control('release'))
    # Read the actual F2 result instead of inventing a fixed sponge level.
    status=next(x for t,k,x in lesson.ev if t>=control('progress') and k=='speech' and 'Вода:' in x)
    wet=re.search(r'Вода: (\d+)%',status)[1]
    clean=re.search(r'Чистота (\d+)',status)[1]
    guide(control('progress')+.1,f'Sponge water, {wet} percent. Ryan is {clean} percent clean.')
    guide(next_steps[3]+.1,'Hold F four again to keep washing.',after(next_steps[3],'F4'))
    resume=after(next_steps[3],'F4')
    note(resume+2,'The rising tone means the sponge has lifted some dirt.')
    if len(lesson.dips)>1 and lesson.dips[1]>resume+10:
        note(lesson.dips[1]-4.8,'The sponge is running low. Listen for another dip.',lesson.dips[1])
    if lesson.rawframes/FPS>165:
        note(resume+26,'To work by hand, hold Y to find dirt. Hold Enter and move the sponge with I, J, K and L.')
    if lesson.rawframes/FPS>184:
        note(resume+48,'Listen for two rising notes near Ryan’s head. They mean he wants to talk.')
    if 'wash' in lesson.invites:
        talk=lesson.invites['wash']
        guide(talk+.6,'Ryan wants to talk. Release F four.')
        nxt=at_control(talk,'next')
        guide(nxt+.1,'Tap F four to approach Ryan.',after(nxt,'F4'))
        chat=next(t for t,k,x in lesson.ev if k=='line' and t>nxt)
        note(chat+.14,'Ryan has a question. The wash pauses here.')
        nxt=at_control(chat,'next')
        if nxt-chat>17:
            note(chat+8,'If you miss a line, press V to hear it again.')
            guide(nxt-4.5,'After the conversation, press F three.',nxt)
        guide(nxt+.08,'Hold F four to resume the wash.',after(nxt,'F4'))
        note(after(nxt,'F4')+2,'The sponge still works where you left off. You can take over with a movement key.')
    if any(x=='Pick up the bucket' for t,x in lesson.work):
        bucket=work('Pick up the bucket')
        if bucket-resume>42:
            note(bucket-23,'The clean reading tracks dirt. Foam builds up as you scrub. You will rinse it away later.')
        guide(bucket-1.8,'The bucket is empty. Keep holding F four to refill it.')
        full=next(t for t,k,x in lesson.ev if t>bucket and k=='speech' and x=='Ведро наполнено')
        guide(full+.1,'Bucket full.')
        wet_again=next(t for t in lesson.dips if t>full)
        note(wet_again+1.2,'The helper has picked up the sponge and wet it again. The wash continues.')
    if any(x=='Pick up the sprayer' for t,x in lesson.work):
        back=max(t for t,x in lesson.work if x=='Return the sponge' and t<work('Pick up the sprayer'))
        guide(back+.05,'Time to switch to the sprayer.')
    if any(x=='Rinse off the foam' for t,x in lesson.work):
        rinse=work('Rinse off the foam')
        spray=work('Pick up the sprayer')
        if rinse-spray>7:
            note(spray+.6,'Ryan is clean enough now. The next job is to rinse off the foam.')
        guide(rinse+.35,'Keep holding F four to rinse.')
        note(rinse+5,'The sponge made a rising sound. A falling tone means the spray is removing foam.')
        end=lesson.invites.get('done',1e8)
        reactions=[t for t,k,x in lesson.ev if rinse<t<end and k=='line']
        if reactions and reactions[0]-rinse>20:
            note(reactions[0]-10,'Cold water can interrupt the rinse. Let go of F four, advance the line, then ask F three again.')
            guide(reactions[0]+.1,'Press period.',after(reactions[0],'Period'))
        prompts=[t for t,k in lesson.controls if k=='next' and rinse<t<end]
        for i,t in enumerate(prompts):
            if i==0:guide(t+.1,'Hold F four to continue rinsing.',after(t,'F4'))
            elif i==1:guide(t+.1,'There is still foam. Hold F four again.',after(t,'F4'))
            elif i==2:guide(t+.1,'Resume with F four.',after(t,'F4'))
    if 'done' in lesson.invites:
        done=lesson.invites['done']
        guide(done+.5,'Wash complete. Ryan wants to talk.')
        nxt=at_control(done,'next')
        guide(nxt+.1,'Tap F four to talk to Ryan.',after(nxt,'F4'))
        chat=next(t for t,k,x in lesson.ev if k=='line' and t>nxt)
        note(chat+.15,'Ryan is ready to leave. Choose your reply, then finish the conversation.')
    if 'WaitingOnExitButton' in lesson.states:
        nxt=at_control(state('WaitingOnExitButton'),'next')
        guide(nxt+.12,'Tap F four to open the exit gate.',after(nxt,'F4'))
    if 'WalkingToExit' in lesson.states:
        leave=state('WalkingToExit')
        guide(leave+1.2,'The gate is open. Let Ryan walk out.')
        if lesson.rawframes/FPS-leave>10:
            note(leave+5.25,'Next time, start with F one. The controls change with each situation.')
        guide(lesson.rawframes/FPS+.15,'Ryan has left. First shift complete.')
        note(lesson.rawframes/FPS+3.8,'F one for controls. F two for status. F three for the next step. F four to do it.')
    return sorted(lines)

def speak(work,role,line):
    speaker,speed=('Daniel',158) if role=='Narrator' else ('Samantha',155)
    stem=hashlib.sha256(f'{speaker}/{speed}/{line}'.encode()).hexdigest()[:16]
    wav=work/(stem+'.aiff')
    raw=work/(stem+'.mono')
    if not raw.exists():
        sp.run(['say','-v',speaker,'-r',str(speed),'-o',str(wav),line],check=True)
        signal=np.frombuffer(sp.check_output(['ffmpeg','-v','error','-i',str(wav),'-ar','48000','-ac','1','-f','f32le','-']),'<f4')
        nz=np.flatnonzero(abs(signal)>.002)
        assert len(nz),line
        signal[max(0,nz[0]-800):nz[-1]+1250].tofile(raw)
    return np.fromfile(raw,'<f4')

def voices(lesson,work,draft=False):
    queue=script(lesson)
    cues=[]
    for i,(at,role,text,button) in enumerate(queue):
        voice=speak(work,role,text)
        stop=queue[i+1][0]-.24 if i<len(queue)-1 else lesson.duration-.45
        if button:stop=min(stop,button-.85)
        room=stop-at
        tempo=len(voice)/RATE/room if room>0 else 99
        print(f'{at:7.2f} {len(voice)/RATE:4.2f} {tempo:5.2f}',role,text,flush=True)
        if draft:continue
        if tempo>1:
            assert tempo<1.27,(text,tempo,room)
            voice=np.frombuffer(sp.check_output(['ffmpeg','-v','error','-f','f32le','-ar','48000','-ac','1','-i','-',
                    '-af',f'atempo={tempo*1.02}','-f','f32le','-'],input=voice.tobytes()),'<f4')
        end=at+len(voice)/RATE
        assert end<=stop+.02 and at>=0,(text,stop,end)
        cues.append((at,end,role,text,voice,button))
    return cues

def main():
    from ryan_mix import make_audio, package
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder',type=Path)
    cli.add_argument('--output',type=Path,default=Path('Видео/Первая смена с Райаном'))
    mode=cli.add_mutually_exclusive_group()
    mode.add_argument('--prefix',action='store_true',help='Render the first four complete minutes during capture')
    mode.add_argument('--join',action='store_true',help='Finish from the verified four-minute prefix')
    mode.add_argument('--draft',action='store_true',help='Check speech timing on a partial or complete recording')
    mode.add_argument('--preview',type=float,help='Render one frame at this many seconds')
    mode.add_argument('--audio-only',action='store_true',help='Prepare the mixes and captions without video')
    args=cli.parse_args()
    work=args.folder/'edit'
    work.mkdir(exist_ok=True)
    lesson=Lesson(*parse(args.folder,args.draft or args.prefix or args.preview is not None))
    cues=voices(lesson,work,args.draft)
    if args.draft:return
    if args.preview is None and not args.prefix:
        make_audio(args.folder,work,lesson,cues,titles)
        if args.audio_only:return
    captions=[(a,b,r,text) for a,b,r,text,*_ in cues]
    if args.prefix or args.join:
        cut=240*FPS
        assert lesson.rawframes>cut+FPS
        # Only reuse a prefix from the same take, layout, events and cue timings.
        # Caption text and timing are hashed below. A change confined to the
        # later script cannot affect the already rendered picture.
        source=Path(__file__).read_text()
        digest=hashlib.sha256((source[:source.index('def script(')]+source[source.index('def speak('):]).encode())
        for event in lesson.ev+captions:
            if event[0]<cut/FPS:digest.update(repr(event).encode())
        for i in range(cut):
            frame=(args.folder/f'{i:06}.jpg').stat()
            digest.update(f'{frame.st_size} {frame.st_mtime_ns}\n'.encode())
        key=work/'prefix.sha256'
        if args.prefix:
            encode(args.folder,work,lesson,captions,cut=cut,filename='prefix.mp4')
            key.write_text(digest.hexdigest())
            return
        assert key.read_text()==digest.hexdigest(),'Changed prefix inputs. Render without --join.'
        encode(args.folder,work,lesson,captions,start=cut,filename='suffix.mp4')
        (work/'segments.txt').write_text('file prefix.mp4\nfile suffix.mp4\n')
        sp.run(['ffmpeg','-v','error','-y','-f','concat','-i',str(work/'segments.txt'),
                '-c','copy',str(work/'picture.mp4')],check=True)
    else:encode(args.folder,work,lesson,captions,args.preview)
    if args.preview is None:package(work,args.output)

if __name__=='__main__':main()
