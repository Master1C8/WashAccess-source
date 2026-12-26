"""A fixed reference column and a persistent, event-driven reading area."""
import subprocess as sp
from PIL import Image, ImageDraw

W,H=2560,1440
LEFT,FOOT=1920,902
NAVY='#09111f'
PANEL='#131f31'
LINE='#344862'
LIGHT='#e3ebf7'
WHITE='#ffffff'
MINT='#72edd5'
GOLD='#ffd178'
SKY='#a9ccff'
MUTED='#b8c9df'

def words(text):
    for key,name in enumerate(['one','two','three','four'],1):
        text=text.replace('F '+name,'F'+str(key))
    return text

def paint_plate(draw,views,tunnel,live=False,mode="mixed"):
    board=Image.new('RGBA',(W,H),NAVY)
    d=ImageDraw.Draw(board)
    draw(d,24,43,'WashAccess',45,WHITE,True)
    draw(d,342,43,'First shift with Ryan',42,MINT,True)
    label='Live game audio' if live else 'Reading pauses'
    draw(d,1898,43,'Scripted play    /    Illustrative views    /    '+label,30,MUTED,anchor='rm')
    d.rectangle((20,79,1899,82),fill=LINE)
    for i,view in enumerate(views):
        x,y=20+632*(i%3),134+412*(i//3)
        draw(d,x,y-27,view,31,MINT if i==1 else LIGHT,True,limit=612)
        if i==1:d.rounded_rectangle((x-4,y-4,x+619,y+349),5,fill=MINT)
        board.paste((0,0,0,0),(x,y,x+616,y+346))
        if i==2:board.paste((0,0,0,255),(x,y,x+616,y+346),Image.eval(tunnel,lambda v:255-v))
    d.rectangle((LEFT,0,W,H),fill=PANEL)
    d.line((LEFT,0,LEFT,H),fill=LINE,width=3)
    x=1956
    from tutorial_modes import NAMES
    draw(d,x,58,NAMES.get(mode,'Keyboard controls'),42,GOLD if mode=='guided' else WHITE,True,limit=566)
    entries=[
        ('F1','Available keys',['Hear F2, F3 and F4, then the','keys you can use right now.']),
        ('F2','Current situation',['Hear where you are, what you','hold and how the wash is going.']),
        ('F3','Next step',['Hear what to do next and how','to do it yourself.']),
        ('F4','Automatic help',['Tap for one step. Hold to keep','going. Release to stop.'])]
    if mode=='guided':
        entries=entries[1:3]+[
            ('N','Find a target',['Shift + N goes back. Hold R for','the beacon. E interacts.']),
            ('Y','Scan the surface',['Add O to check your aim. Hold','Enter to scrub or rinse.'])]
    for i,(key,head,lines) in enumerate(entries):
        y=151+i*204
        d.line((x,y-49,2524,y-49),fill=LINE,width=2)
        d.rounded_rectangle((x,y-31,x+96,y+32),10,fill=GOLD if i>1 and mode=='guided' else MINT)
        draw(d,x+48,y,key,37,NAVY,True,'mm')
        draw(d,x+122,y,head,37,WHITE,True,limit=438)
        for j,part in enumerate(lines):draw(d,x,y+75+j*44,part,35,LIGHT,limit=565)
    d.line((x,933,2524,933),fill=LINE,width=3)
    draw(d,x,992,'Talk and move' if mode=='guided' else 'Conversation',40,GOLD,True)
    bindings=[('Period','Next line'),('V','Repeat the line'),('Tab','Next reply'),
              ('Shift + Tab','Previous reply'),('Enter','Confirm reply')]
    if mode=='guided':
        bindings=[('Period','Next line'),('Tab','Next reply'),('Enter','Confirm reply'),
                  ('W A S D','Walk'),('I J K L','Look and aim')]
    for j,(name,detail) in enumerate(bindings):
        y=1076+76*j
        d.rounded_rectangle((x,y-28,x+204,y+28),8,fill='#23354d',outline='#516b87',width=2)
        draw(d,x+102,y,name,31,WHITE,True,'mm')
        draw(d,x+232,y,detail,34,LIGHT,limit=336)
    return board

def wrap(draw,font,d,x,y,text,width=1450,size=41,color=WHITE,lines=2):
    for point in range(size,31,-1):
        f=font(point,True)
        rows=['']
        for word in words(text).split():
            row=(rows[-1]+' '+word).strip()
            if f.getlength(row)>width:rows.append(word)
            else:rows[-1]=row
        if len(rows)<=lines:break
    assert len(rows)<=lines,(text,rows)
    for i,line in enumerate(rows):
        draw(d,x,y+round((i-(len(rows)-1)/2)*(point+12)),line,point,color,True,limit=width)

def reading_area(movie,cues,titles,draw,font):
    # Emit a new panel only at an actual content change. Guide and commentary
    # have independent slots. Neither disappears when its audio ends.
    events={0,movie.rawframes}
    keys=[(0,'Ready')]
    for at,key in movie.keys.events:
        if key:
            keys.append((at,'Last key   '+key))
    for at,label in movie.controls:
        if label=='hold':
            i=next(i for i,(t,key) in enumerate(keys) if t==at)
            keys[i]=(at,'Holding   F4')
            end=next(t for t,x in movie.keys.events if t>at and not x)
            keys.append((end,'Released   F4'))
    keys.sort()
    for t,_ in keys+movie.chapters.events:events.add(round(24*t))
    for a,_,_,_,_,_ in cues:events.add(round(24*a))
    for p in movie.panels:
        for t in [p['start'],p['stop'],*p.get('reads',[]),p.get('press',0)]:events.add(round(24*t))
    def last(seq,t):
        return next(value for at,value in reversed(seq) if round(at*24)<=t)
    notes={role:[] for role in ('Guide','Narrator')}
    for a,b,r,text,_,_ in cues:
        if r in notes and not any(p['start']<=a<p['stop'] for p in movie.panels):
            notes[r].append((a,text))
    prev=None
    for frame in sorted(events):
        if frame>=movie.rawframes:break
        page=last(movie.chapters.events,frame)
        key=last(keys,frame)
        p=next((p for p in movie.panels if round(p['start']*24)<=frame<round(p['stop']*24)),None)
        if p:
            index=sum(round(t*24)<=frame for t in p.get('reads',[]))
            confirmed=frame>=round(p.get('press',1e8)*24)
            content=(p['line'],p.get('options'),index,confirmed)
        else:
            content=[]
            for role in notes:
                visible=[(t,s) for t,s in notes[role] if round(t*24)<=frame]
                value=words(visible[-1][1]) if visible else ''
                content.append(value)
        state=(page,key,content)
        if state==prev:continue
        prev=state
        card=Image.new('RGB',(LEFT,H-FOOT),NAVY)
        d=ImageDraw.Draw(card)
        d.line((20,7,1899,7),fill=LINE,width=3)
        draw(d,26,67,f'{page+1:02}   /   08',32,MUTED,True)
        draw(d,235,67,titles[page],45,WHITE,True)
        d.rounded_rectangle((1450,25,1898,108),14,fill='#18363b')
        draw(d,1674,66,key,36,MINT,True,'mm')
        if p:
            line,options,index,confirmed=content
            draw(d,28,175,'Ryan',40,MINT,True)
            wrap(draw,font,d,310,175,line,width=1570,size=44)
            if options:
                d.line((22,234,1899,234),fill=LINE,width=2)
                draw(d,28,289,'Replies',36,GOLD,True)
                draw(d,28,351,str(len(options))+' available',30,LIGHT)
                for i,label in enumerate(options,1):
                    y=290+(i-1)*90
                    active=(i==p['selected']) if confirmed else i==index
                    shade=(MINT if confirmed else GOLD) if active else LIGHT
                    d.rounded_rectangle((295,y-38,1898,y+38),12,fill='#18363b' if active and confirmed else
                                        '#332d21' if active else PANEL,outline=shade if active else PANEL,width=3)
                    draw(d,342,y,str(i),36,shade,True,'mm')
                    draw(d,408,y,label,38,WHITE,True,limit=1210)
                    if active:draw(d,1866,y,'Selected' if confirmed else 'Reading',32,shade,True,'rm')
            else:
                d.rounded_rectangle((24,266,1898,497),15,fill=PANEL)
                draw(d,55,336,'During dialogue',36,SKY,True)
                draw(d,55,422,'Press V to repeat this line. Press the period key when you are ready.',40,LIGHT,limit=1810)
        else:
            guide,note=content
            # Long-lived defaults appear only before the very first line of a voice.
            for y,label,line,color in [(214,'Guide',guide or 'Press F1 for help.',MINT),
                    (409,'Explanation',note or 'The kobold has just woken up. The first visitor is on his way.',GOLD)]:
                d.rounded_rectangle((22,y-87,1898,y+87),16,fill=PANEL)
                d.rounded_rectangle((22,y-76,29,y+76),3,fill=color)
                draw(d,54,y,label,36,color,True,limit=254)
                wrap(draw,font,d,340,y,line,width=1520,size=40)
        yield frame,card

def make_files(work,movie,cues,titles,draw,font,views,tunnel):
    plate=paint_plate(draw,views,tunnel)
    plate.save(work/'plate.png')
    paths=[]
    for frame,card in reading_area(movie,cues,titles,draw,font):
        name=f'panel-{frame:06}.png'
        card.save(work/name,compress_level=2)
        paths.append((frame,name))
    # Use 24 Hz for PNG packets too, so every change lands on a game frame.
    listing=['ffconcat version 1.0']
    for (frame,name),end in zip(paths,[i for i,_ in paths[1:]]+[movie.frames]):
        listing.extend(['file '+name,'option framerate 24',f'duration {(end-frame)/24:.9f}'])
    (work/'panels.txt').write_text('\n'.join(listing)+'\n')
    return paths


def encode(folder,work,movie,paths,preview=None):
    # Repeat frames only at reading breaks. Both HUD and captions use the
    # resulting 24 Hz timeline. Each tile is derived from one captured frame.
    cmd=['ffmpeg','-nostdin','-v','error','-y','-filter_complex_threads','3']
    if preview is None:
        cmd+=['-framerate','24','-threads','2','-start_number',str(getattr(movie,'start',0)),'-i',str(folder/'%06d.jpg'),
              '-i',str(work/'plate.png'),'-f','concat','-safe','0','-i',str(work/'panels.txt')]
        additions=''.join(f'+{extra}*gte(N,{at})' for at,extra in movie.holds)
        timing=f"setpts='PTS{additions}',fps=24,tpad=stop_mode=clone:stop={movie.frames-movie.rawframes},"
    else:
        frame=round(preview*24)
        source=frame
        for at,extra in movie.holds:
            if source<at:break
            source=max(at-1,source-extra)
        filename=next(file for f,file in reversed(paths) if f<=frame)
        cmd+=['-i',str(folder/f'{min(source,round(movie.rawframes-sum(n for _,n in movie.holds))-1):06}.jpg'),
              '-i',str(work/'plate.png'),'-i',str(work/filename)]
        timing=''
    live=not movie.holds and movie.frames==movie.rawframes
    if live:timing=''
    graph=(
        '[0:v]scale=616:346:flags=lanczos:out_range=tv,setsar=1,format=yuv420p,split=6[a][b][c][d][e][f];'
        '[a]scale=26:16:flags=area,scale=616:346:flags=bilinear,gblur=sigma=9:steps=3[blur];'
        '[d]scale=12:8:flags=area,scale=616:346:flags=bilinear,'
        "lutyuv=y='if(lt(val,92),42,161)':u=128:v=128,gblur=sigma=12:steps=3[sil];"
        '[e]gblur=sigma=3:steps=3,'
        "lutyuv=y='141+0.055*(val-126)':u='128+0.055*(val-128)':v='128+0.055*(val-128)'[low];"
        '[f]format=gray,scale=1:1:flags=area,scale=616:346:flags=neighbor,format=yuv420p[light];'
        '[blur][b][c][sil][low][light]xstack=inputs=6:layout=0_0|632_0|1264_0|0_412|632_412|1264_412:fill=black,'
        +timing+'pad=2560:1440:20:134[tiles];'
        '[tiles][1:v]overlay=0:0[layout];[layout][2:v]overlay=0:902[body];'
        f"[body][3:v]overlay=enable='gte(n,{movie.rawframes})',format=yuv420p[out]")
    if live:
        graph=graph.split('[body][3:v]')[0]+'[body]format=yuv420p[out]'
    else:cmd+=['-i',str(work/'end.png')]
    cmd+=['-filter_complex',graph,'-map','[out]']
    if preview is None:
        cmd+=['-frames:v',str(movie.frames),'-c:v','libx264','-threads','5','-crf','17','-preset','veryfast',
              '-g','48','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','smpte170m',
              '-progress',str(work/'encoder.log'),str(work/'picture.mp4')]
    else:cmd+=['-frames:v','1',str(work/f'proof-{frame}.png')]
    sp.run(cmd,check=True)

def recap(work,draw):
    card=Image.new('RGB',(W,H),NAVY)
    d=ImageDraw.Draw(card)
    draw(d,190,153,'WashAccess',52,WHITE,True)
    draw(d,2370,153,'First shift with Ryan    /    08 of 08',43,MINT,True,'rm')
    d.rectangle((190,232,2370,239),fill=MINT)
    draw(d,190,381,'Shift complete',102,WHITE,True)
    draw(d,190,512,'Ryan has left the wash bay. The game has saved the first shift.',49,LIGHT)
    for i,label in enumerate(('Hear the available controls, including F2, F3 and F4.',
                              'Check your location, tools and progress.',
                              'Ask what to do next and how to do it.',
                              'Tap for one step. Hold to continue. Release to stop.')):
        y=715+158*i
        d.rounded_rectangle((190,y-48,326,y+48),14,fill=MINT)
        draw(d,258,y,'F'+str(i+1),48,NAVY,True,'mm')
        draw(d,388,y,label,47,WHITE,True)
    card.save(work/'end.png')
