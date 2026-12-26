"""Два дубля одной задачи: исходный звук Unity и подсказки WashAccess."""
from pathlib import Path
import re, sys, subprocess, hashlib, bisect
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps

leg='--leg' in sys.argv
narrated='--narrated' in sys.argv
realtime=False
if leg:mod=Path(sys.argv[1])
else:base,mod=map(Path,sys.argv[1:3])
slow='--slow' in sys.argv or leg
stem='WashAccess - Audio Guide 3x3' if slow else 'WashAccess — сравнение'
work=mod/('english' if slow else 'comparison')
if leg:stem='WashAccess - Front Leg 3x3'
work.mkdir(exist_ok=True)
fps,rate=24,48000
W,H=1920,1320
w,h=616,346
intro,first,bridge,last=7,22.65,6,26.95
speed=2 if slow else 1
if slow:intro,bridge=12,10
stops=[(5.30,4),(14.50,4),(21.54,4),(24.59,5)] if slow else []
if leg:
    intro=first=bridge=0
    log=(mod/'game.log').read_text()
    def event(regex):
        return int(re.search(r'^\[take\] (\d+) '+regex,log,re.M)[1])/1000
    pickup=event('speech Губка сухая')-.24
    dip=event('speech Губка намочена')-.28
    search=event('leg start')
    scrub=event('keys .*Enter')-.12
    finish=event('leg covered')
    speed,last=2,finish+3.7
    refill=event('speech В губке мало воды') if 'speech В губке мало воды' in log else None
    stops=[(pickup,3),(dip,4),(scrub,4),(last-.2,6)]
    stem='WashAccess - Front Leg Stereo'
    guide=[(int(t)/1000,tag) for t,tag in re.findall(r'^\[take\] (\d+) guide (\w+)',log,re.M)]
    realtime=bool(guide)
    if realtime:
        speed,last,stops=1,finish+8.6,[]
        stem='WashAccess - Real Time'
        if narrated:
            assert mod.name=='.movie-KLbcwy'
            stem='WashAccess - Narrated Demo'
            work=mod/'narrated'
            work.mkdir(exist_ok=True)
def elapsed(t):
    return t*speed+sum(span for pos,span in stops if pos<t)
def playhead(t):
    for pos,span in stops:
        if t<pos*speed:break
        if t<pos*speed+span:return pos,True
        t-=span
    return t/speed,False
switch=intro+first*speed
second=switch+bridge
length=second+elapsed(last)
mint='#68E8CE'
amber='#FFCD78'
white='#F7F9FF'
muted='#BBC8DA'
navy='#0A101B'
def font(n,bold=False):
    return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial'+(' Bold' if bold else '')+'.ttf',n)
heading,small,body,tag,sub=font(34,True),font(21),font(27,True),font(24,True),font(31)

class Take:
    def __init__(self,path,duration):
        self.path=path
        self.files={int(p.stem):p for p in path.glob('0*.jpg')}
        self.frames=sorted(self.files)
        self.log=(path/'game.log').read_text()
        self.events=[(int(t)/1000,v.split(',') if v else []) for t,v in re.findall(r'^\[take\] (\d+) keys (.*)$',self.log,re.M)]
        self.lines=[(int(t)/1000,v) for t,v in re.findall(r'^\[take\] (\d+) speech (.*)$',self.log,re.M)]
        assert self.frames[-1]/fps>duration and ('[leg] complete 7234/7234' if leg else '[walk] washed') in self.log
        assert (path/'audio.txt').read_text().split()==['48000','2']
        self.audio=np.fromfile(path/'audio.f32','<f4').reshape(-1,2)[:round(rate*duration)].copy()
        assert np.std(self.audio)>.0001 and len(self.audio)==round(rate*duration)
    def frame(self,t):
        idx=max(0,bisect.bisect_right(self.frames,round(t*fps))-1)
        image=Image.open(self.files[self.frames[idx]])
        if leg:
            image=image.crop((92,100,868,537))
        elif slow:
            # Keep the crosshair centered and exclude the localized progress bar.
            image=image.crop((112,63,848,477))
        return image.resize((w,h),Image.Resampling.LANCZOS)
    def keys(self,t):
        state=set()
        for at,keys in self.events:
            if at>t:break
            state=set(keys)
        # Keep short presses legible, including the one-frame action and query keys.
        for at,keys in self.events:
            if at>t:break
            if at>t-.45:state.update(set(keys)&{'N','Q','E','Enter'})
        return [k for k in ('N','R','Y','W','A','S','D','J','L','I','K','LeftAlt','LeftCtrl','RightShift','E','Enter','Q') if k in state]
if not leg:dry=Take(base,first)
wet=Take(mod,last)
assert (leg or '[take] baseline muted' in dry.log) and '[take] baseline muted' not in wet.log
def cue(prefix):
    return next(t for t,line in wet.lines if line.startswith(prefix))

track=np.zeros((round(length*rate),2),np.float32)
def game(t,take):
    arr=take.audio
    if slow:
        samples=len(arr)*speed
        if leg:
            # Lift quieter passages with a shared stereo gain so the pan is preserved.
            block=rate//2
            levels=np.array([np.std(arr[j:j+block]) for j in range(0,len(arr),block)])
            gains=np.clip(.05/np.maximum(.001,levels),.85,3.0)
            arr*=np.interp(np.arange(len(arr)),(np.arange(len(levels))+.5)*block,gains)[:,None]
        if speed==2:
            arr=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-f','f32le','-ar',str(rate),'-ac','2','-i','-',
                  '-af','atempo=0.5','-f','f32le','-'],input=arr.tobytes()),'<f4').reshape(-1,2)
        arr=np.pad(arr,((0,max(0,samples-len(arr))),(0,0)))[:samples]
        if take is wet:
            for pos,span in reversed(stops):
                i=round(pos*speed*rate)
                ramp=np.linspace(0,1,2400)[:,None]
                arr[i-2400:i]*=ramp[::-1]
                arr[i:i+2400]*=ramp
                arr=np.concatenate((arr[:i],np.zeros((rate*span,2),np.float32),arr[i:]))
    fade=np.linspace(0,1,rate//5)[:,None]
    arr[:len(fade)]*=fade
    arr[-len(fade):]*=fade[::-1]
    start=round(t*rate)
    track[start:start+len(arr)]=arr*min(3 if leg else 2,(.065 if leg else .039)/np.std(arr))
if not leg:game(intro,dry)
game(second,wet)
speech=[] if leg else [
    (.25,'Закройте глаза. Найдите губку, намочите её и помойте лапу дракона. Сначала только звуки игры.'),
    (switch+.25,'Теперь с модом. Поворот к цели слышен в наушниках. Чем ближе цель, тем чаще сигнал.'),
    (second+cue('Взять: Губка. 2'),'Взять: губка. На пять часов. Расстояние десять целых шесть десятых метра. Ниже.'),
    (second+cue('Губка сухая'),'Губка сухая. Смочите в ведре.'),
    (second+cue('Смочить губку. В ведре 50'),'Смочить губку. На два часа. Расстояние шесть целых две десятых метра. Ниже.'),
    (second+cue('Губка намочена'),'Губка намочена. В ведре сорок процентов воды.'),
    (second+18.5,'Игрек. Поиск грязи.'),
    (second+cue('Передняя лапа. Чисто'),'Передняя лапа. Намылена только часть пятна.')]
if slow:
    speech=[
        (.35,'The center shows the game. Eight views around it illustrate different forms of vision loss.'),
        (6.8,'Find the sponge, wet it, and start washing the dragon’s paw.'),
        (intro+.3,'First, listen to the game alone. Can you tell where the sponge is?'),
        (switch+.3,'Now try the same task with Wash Access.'),
        (switch+5.0,'Use headphones to hear which way to turn.'),
        (second+.1,'Press N to select the sponge. It’s behind you, at five o’clock.'),
        (second+5.7,'Hold R. The beacon speeds up as you approach.'),
        (second+10.8,'Press E to pick up the sponge.'),
        (second+15.2,'The sponge is dry. Find the bucket.'),
        (second+21.9,'The bucket is on your right, at two o’clock.'),
        (second+27.1,'Follow the beacon. The bucket is half full.'),
        (second+33.3,'Press E to wet the sponge.'),
        (second+37.6,'Sponge wet. Forty percent of the water remains.'),
        (second+43.2,'Hold Y to locate dirt on the dragon.'),
        (second+51.3,'Hold Enter to scrub. Listen for the sponge.'),
        (second+55.8,'The rising tone means some dirt has come off.'),
        (second+61.45,'Front paw. Only part of the stain is soaped.'),
        (second+66.35,'Keep scrubbing, then rinse off the foam.')]
if leg:
    coverage=[(float(t),7234-int(n)) for t,n in re.findall(r'^\[leg\] t=([\d.]+) missing=(\d+)',wet.log,re.M)]
    coverage.append((finish,7234))
    np.tanh(track*1.42).astype('<f4').tofile(work/'game.f32')
    speech=[
        (.15,'Press N to select the sponge. Hold R and follow the beacon.'),
        (elapsed(pickup)+.12,'Press E to pick up the sponge.'),
        (elapsed(pickup)+3.6,'The sponge is dry. Find the bucket.'),
        (elapsed(dip)+.1,'Press E to wet the sponge. Listen for the splash.'),
        (elapsed(scrub)+.1,'Hold Y to find dirt. Press Enter to scrub.'),
        (elapsed(scrub)+10,'Listen for the dragon breathing above the sound of the sponge.'),
        (elapsed(scrub)+22,'The counter shows how much of the stain is covered in foam.'),
        (elapsed(last-.2)+.15,'The left front leg is fully soaped. It still needs rinsing.')]
    if pickup>10:speech.insert(1,(5.5,'Turn until the signal is centered, then walk forward.'))
    if finish-scrub>44:speech.insert(-1,(elapsed(scrub)+39,'Move around the leg to reach the remaining spots.'))
    if refill:
        speech.extend([(elapsed(refill),'Low on water. Wet the sponge again.'),
                       (elapsed(refill+6),'Move around the leg to reach the remaining spots.'),
                       (elapsed(finish-5),'Only a few spots left. Check the other side.')])
        speech.sort()
if realtime:
    prompts={
        'select':'Press N to find the sponge.',
        'turn':'Sponge selected. Turn toward the beacon.',
        'pick':'Sponge in reach. Press E.',
        'bucket':'Bucket selected. Follow the sound.',
        'dip':'Press E to wet the sponge.',
        'locate':'Follow the signal to the front leg.',
        'scrub':'In reach. Hold Enter to scrub.',
        'dry':'Low on water. Find the bucket.'
    }
    speech=[(t+.1,prompts[g]) for t,g in guide]
    if mod.name=='.movie-KLbcwy':
        prompts['turn']='Sponge at five o’clock. Turn right.'
        prompts['bucket']='Bucket at two o’clock. Six meters away.'
        speech=[(t+.1,prompts[g]) for t,g in guide]
        speech.extend([(9.15,'Walk toward the sound.'),
                       (59.1,'Follow the signal down toward the toes.'),
                       (70,'Most of the stain is soaped. Check the other side.'),
                       (83.1,'A few spots left. Listen for the beacon.'),
                       (94.6,'Sponge low on water.')])
    speech.append((event('speech Губка сухая')+.25,'Dry sponge. Press N to find the bucket.'))
    for t,line in wet.lines:
        if line.startswith('Губка намочена'):
            speech.append((t+1.65,'Hold Y to find dirt.'))
    speech.append((finish+2.6,'The left front leg is fully soaped. It still needs rinsing.'))
    speech.sort()
commentary={}
if narrated:
    assert realtime
    commentary={
        11.9:'The pulses speed up as the player gets closer.',
        23.35:'Each press cycles through a different target.',
        32.4:'The sound moves to the center as the player turns.',
        47.25:'The beacon now points to dirt on the dragon.',
        63.2:'The rubbing sound changes as the sponge moves from dirt to foam.',
        75.1:'From here the leg looks covered, but the signal leads around the far side.',
        87.4:'The counter tracks foam on the stained areas of this leg alone.',
        97.75:'Every sampled spot has foam.'}
    speech=sorted(speech+list(commentary.items()))
captions=[]
for i,(at,line) in enumerate(speech):
    speaker='Daniel' if at in commentary else 'Samantha' if slow else 'Milena'
    wav=work/(hashlib.sha256((speaker+line).encode()).hexdigest()[:12]+'.aiff')
    if not wav.exists():
        subprocess.run(['say','-v',speaker,'-r','158' if at in commentary else '150' if slow else '205','-o',str(wav),line],check=True)
    voice=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',str(wav),'-ar',str(rate),'-ac','1','-f','f32le','-']),'<f4')
    nz=np.flatnonzero(abs(voice)>.002)
    assert len(nz)
    voice=voice[max(0,nz[0]-600):nz[-1]+1200]
    limit=min(length,speech[i+1][0] if i+1<len(speech) else length)-at-.2
    if len(voice)>rate*limit:
        tempo=len(voice)/(rate*limit)*1.015
        assert tempo<1.4, (line,tempo)
        voice=np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-ar',str(rate),'-ac','1','-f','f32le','-i','-','-af',f'atempo={tempo}','-f','f32le','-'],input=voice.tobytes()),'<f4')
    off=round(at*rate)
    v=voice*((.087 if leg else .112)/np.std(voice))
    track[off:off+len(v)]+=v[:,None]
    prefix=('Narrator: ' if at in commentary else 'Guide: ') if narrated else ''
    captions.append((at,at+len(v)/rate,prefix+line))
    print(round(at,2),round(len(v)/rate,2),line)
np.tanh(track*1.42).astype('<f4').tofile(work/'mix.f32')
def timestamp(sec):
    n=round(1000*sec)
    return f'00:{n//60000:02}:{n//1000%60:02},{n%1000:03}'
Path(stem+'.srt').write_text('\n'.join(f'{i+1}\n{timestamp(a)} --> {timestamp(b)}\n{text}\n' for i,(a,b,text) in enumerate(captions)))

labels=['Тяжёлое снижение остроты зрения','Узкое поле зрения','Обширная центральная скотома',
        'Множественные скотомы','Обычное изображение','Очень низкая контрастность',
        'Различимы лишь силуэты','Светоощущение','Полная слепота • только звук']
xy=[(20+632*(i%3),106+380*(i//3)) for i in range(9)]
template=Image.new('RGB',(W,H),navy)
if slow:
    labels=['Severely reduced visual acuity','Tunnel vision','Large central blind spot',
            'Multiple blind spots','Original view','Very low contrast',
            'Silhouettes only','Light perception only','Total blindness • audio only']
d=ImageDraw.Draw(template)
for i,(left,top) in enumerate(xy):
    if i==4:d.rounded_rectangle((left-3,top-3,left+w+2,top+h+2),radius=5,fill=mint)
    d.text((left,top-31),labels[i],font=tag,fill=mint if i==4 else white)
    d.rectangle((left,top,left+w-1,top+h-1),fill='black')
d.text((20,17),'WashAccess',font=heading,fill=white)
d.text((W-20,24),'Automated play   /   Illustrative simulations   /   Individual experiences vary' if slow else 'Автоигра   /   Условные симуляции   /   Восприятие индивидуально',anchor='ra',font=small,fill=muted)
d.line((20,1227,W-20,1227),fill='#384358',width=2)
yy,xx=np.mgrid[:h,:w]
xx=(xx-w/2)/h
yy=(yy-h/2)/h
def spot(x,y,r):
    u=np.clip((1-np.hypot(xx-x,yy-y)/r)/.18,0,1)
    return u*u*(3-2*u)
def mask(v):return Image.fromarray(np.uint8(v*255))
tunnel=mask(spot(0,0,.069))
center=mask(1-spot(0,0,.59))
islands=mask(1-np.maximum.reduce([spot(x,y,r) for x,y,r in [
    (-.68,-.38,.32),(-.61,.18,.36),(-.22,-.18,.29),(-.15,.38,.27),
    (.19,.06,.32),(.42,-.39,.29),(.65,.25,.37),(.83,-.17,.18)]]))
def grid(photo):
    board=template.copy()
    gray=photo.convert('L')
    board.paste(photo.resize((26,15),Image.Resampling.BOX).resize((w,h),Image.Resampling.BILINEAR).filter(ImageFilter.GaussianBlur(9)),xy[0])
    for i,alpha in [(1,tunnel),(2,center),(3,islands),(4,None)]:
        board.paste(photo,xy[i],alpha)
    board.paste(photo.filter(ImageFilter.GaussianBlur(3)).point([int(146+.055*(v-128)) for v in range(256)]*3),xy[5])
    coarse=gray.resize((12,7),Image.Resampling.BOX).resize((w,h),Image.Resampling.BILINEAR)
    board.paste(coarse.point([30 if v<88 else 169 for v in range(256)]).filter(ImageFilter.GaussianBlur(12)),xy[6])
    illumination=gray.resize((1,1),Image.Resampling.BOX).getpixel((0,0))
    board.paste((illumination,)*3,(*xy[7],xy[7][0]+w,xy[7][1]+h))
    return board
cached=None
def render(t):
    global cached
    assisted=t>=switch
    local=t-(second if assisted else intro)
    take=wet if assisted else dry
    color=mint if assisted else amber
    local,paused=playhead(local) if assisted else (local/speed,False)
    index=bisect.bisect_right(take.frames,round(max(0,local)*fps))
    if not cached or cached[:2]!=(assisted,index):
        cached=(assisted,index,grid(take.frame(max(0,local))))
    board=cached[2].copy()
    d=ImageDraw.Draw(board)
    titles=('01   Game audio only','02   With WashAccess') if slow else ('01   Только звуки игры','02   С подсказками мода')
    d.text((259,18),'Left front leg' if leg else titles[assisted],font=heading,fill=color)
    if leg:
        covered=max((x for x in coverage if x[0]<=local),default=(0,0))[1]
        if local>=finish+2.3:
            image=Image.open(wet.files[wet.frames[index-1]]).crop((92,100,868,537))
            board.paste(navy,(0,65,W,1226))
            board.paste(image.resize((1880,1058),Image.Resampling.LANCZOS),(20,99))
            d.text((20,1174),'Left front leg    /    Foam covers all 7,234 sampled points on the stain    /    Rinsing still required',font=body,fill=mint)
        if local>=search:
            d.text((550,22),f'Stain covered in foam: {covered*100//7234}%   ·   {covered:,} / 7,234',font=tag,fill=mint)
        else:d.text((550,22),'Stereo audio   /   Edited narration',font=tag,fill=mint)
    elif slow:d.text((750,23),'PAUSED' if paused else '0.5× SPEED',font=tag,fill=color)
    d.rectangle((20,61,W-20,64),fill='#263446')
    d.rectangle((20,61,20+int(t/length*(W-40)),64),fill=color)
    if local<0:
        text='Use headphones to follow the stereo beacon.' if assisted else 'Find the sponge, wet it in the bucket, then scrub the dragon’s front paw.'
        if slow:
            text=next((line for a,b,line in captions if a<=t<b),text)
        else:
            text='Слушайте в наушниках: маяк указывает направление и расстояние.' if assisted else 'Закройте глаза. Попробуйте услышать, где губка, ведро и лапа дракона.'
        d.text((20,1243),text,font=sub,fill=white)
        takes=('Take 1   /   Audio cues and spoken prompts disabled','Take 2   /   In-game beacons and edited English narration') if slow else ('Первый дубль  /  Подсказки отключены','Второй дубль  /  Маяки и подсказки по журналу игры')
        d.text((20,1284),takes[assisted],font=small,fill=color)
        return board
    points=([5.38,8.27,14.61,17.46,21.6] if assisted else [7.49,10.3,12.96,15.8,19.07])
    action=['Найти губку','Губка в руках','Найти ведро','Губка намочена','Найти грязь','Помыть лапу'][bisect.bisect_right(points,local)]
    if leg:
        action=['1 / 5   Find the sponge','2 / 5   E — Pick up the sponge','3 / 5   Find the bucket','3 / 5   E — Wet the sponge','4 / 5   Y — Locate the dirt','5 / 5   Enter — Scrub the leg','5 / 5   Fully soaped'][bisect.bisect_right([pickup,pickup+2.7,dip,search,scrub,finish],local)]
        if realtime:
            phase=next((g for at,g in reversed(guide) if at<=local),'select')
            action={'select':'1 / 5   Find the sponge','turn':'1 / 5   Follow the beacon',
                    'pick':'2 / 5   Pick up the sponge','bucket':'3 / 5   Find the bucket',
                    'dip':'3 / 5   Wet the sponge','locate':'4 / 5   Locate the dirt',
                    'scrub':'5 / 5   Scrub the leg','dry':'Return to the bucket'}[phase]
            if pickup+.25<local<dip-3.8:action='3 / 5   Find the bucket'
            if local>=finish:action='5 / 5   Fully soaped'
            elif phase=='locate' and local>scrub and 'Enter' in take.keys(local):action='5 / 5   Scrub the leg'
    elif slow:
        action=['1 / 5   Find the sponge','2 / 5   Pick up the sponge','3 / 5   Find the bucket','3 / 5   Wet the sponge','4 / 5   Locate the dirt','5 / 5   Scrub the front paw'][bisect.bisect_right(points,local)]
        if paused:action={5.30:'2 / 5   E — Pick up the sponge',14.50:'3 / 5   E — Wet the sponge',21.54:'5 / 5   Enter — Start scrubbing',24.59:'5 / 5   Only part of the stain is soaped'}[local]
    d.text((20,1239),action,font=body,fill=color)
    message=next((line for a,b,line in captions if a<=t<b),'')
    if not assisted and not message:message='Listen for the game sounds. The mod’s beacons and spoken prompts are off.' if slow else 'Слышны только звуки игры. Озвучка и маяки отключены.'
    if leg and not message:
        message='N — select a target     /     R — follow the beacon     /     E — interact' if local<dip else 'Listen for the splash and the drops falling from the sponge.' if local<search else 'Y — locate dirt     /     Enter — scrub     /     Ctrl — crouch' if local<finish else 'Foam coverage is measured on this leg only.'
        if refill and refill<local<refill+5:message='E — wet the sponge again     /     Listen for the splash and dripping water.'
        if realtime and local<finish:
            message={'select':'N — select a target','turn':'R — listen to the beacon     /     J and L — turn     /     W — walk',
                     'pick':'E — pick up the sponge' if local<pickup+.25 else 'N — select the bucket',
                     'bucket':'R — listen to the beacon     /     W — walk','dip':'E — wet the sponge     /     Listen for the splash',
                     'dry':'Find the bucket to refill the sponge.'}.get(phase,'Y — locate dirt     /     Enter — scrub     /     Ctrl — crouch')
    if paused and not message:message='Playback paused for explanation.'
    if not message:
        message='N — select a target     /     R — follow the beacon     /     E — interact' if local<17.46 else 'Y — find dirt     /     Enter — scrub     /     Q — check the aim point'
        if not slow:message='R — маяк цели   /   E — действие' if local<17.46 else 'Y — поиск грязи   /   Enter — мыть   /   Q — проверить контакт'
    if slow:assert not re.search('[А-Яа-яЁё]',action+message)
    d.text((20,1280),message,font=font(24),fill=white)
    pos=W-20
    for key in reversed([] if paused else take.keys(local)):
        label={'LeftAlt':'Option','LeftCtrl':'Ctrl','RightShift':'Shift'}.get(key,key)
        width=max(47,round(tag.getlength(label))+25)
        d.rounded_rectangle((pos-width,1237,pos,1273),radius=7,fill=color)
        d.text((pos-width/2,1255),label,anchor='mm',font=tag,fill=navy)
        pos-=width+8
    if not paused and pos<W-20:d.text((pos-8,1254),'Keys' if slow else 'Клавиши',anchor='rm',font=small,fill=muted)
    return board

render(length-3 if leg else second+elapsed(21.9)).save(stem+'.jpg',quality=94)
if '--preview' in sys.argv:sys.exit()
cmd=['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(fps),'-i','pipe:0',
     '-f','f32le','-ar',str(rate),'-ac','2','-i',str(work/'mix.f32'),'-i',stem+'.srt',
     '-map','0:v','-map','1:a','-map','2:s','-c:s','mov_text','-metadata:s:s:0','language=eng' if slow else 'language=rus',
     '-metadata:s:a:0','language=eng' if slow else 'language=rus',
     '-c:v','libx264','-crf','17','-preset','veryfast','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k',
     '-movflags','+faststart',stem+'.mp4']
if leg:
    i=cmd.index('-map')
    cmd[i:i]=['-f','f32le','-ar',str(rate),'-ac','2','-i',str(work/'game.f32')]
    cmd[-1:-1]=['-map','3:a','-metadata:s:a:1','language=zxx','-metadata:s:a:1','handler_name=Game and mod only',
                '-metadata:s:a:0','handler_name=English audio guide','-disposition:a:0','default','-disposition:a:1','0']
with subprocess.Popen(cmd,stdin=subprocess.PIPE) as proc:
    for frame in range(round(length*fps)):
        proc.stdin.write(render(frame/fps).tobytes())
    proc.stdin.close()
    if proc.wait():raise SystemExit('Ошибка кодирования')
