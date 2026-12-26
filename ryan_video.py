"""Assemble the two English editions of the first-shift keyboard lesson."""
from pathlib import Path
from functools import lru_cache
from bisect import bisect_right
import argparse
import hashlib
import re
import subprocess as sp

import numpy as np
from PIL import Image, ImageFont

FPS, RATE = 24, 48000
w,h=616,346
WHITE='#ffffff'
views = ('Severely reduced visual acuity', 'Original view', 'Tunnel vision',
         'Silhouettes only', 'Very low contrast', 'Light perception only')
titles = ('Wake up', 'Meet Ryan', 'Open the gate', 'Prepare the sponge',
          'Wash Ryan', 'Rinse the foam', 'Say goodbye', 'Finish the shift')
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

yy,xx=np.mgrid[:h,:w]
u=np.clip((1-np.hypot(xx-w/2,yy-h/2)/(.069*h))/.18,0,1)
tunnel=Image.fromarray(np.uint8(255*u*u*(3-2*u)))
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
            else:guide(t+.1,'Resume with F four.',after(t,'F4'))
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
    speaker,speed={'Ryan':('Daniel',148),'Kobold':('Moira',145),
                   'Guide':('Samantha',145),'Narrator':('Karen',145)}[role]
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

def main():
    from ryan_mix import make_audio, package
    from ryan_pacing import arrange
    from ryan_layout import make_files, recap, encode
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder',type=Path)
    cli.add_argument('--output',type=Path,default=Path('Видео/Первая смена с Райаном'))
    mode=cli.add_mutually_exclusive_group()
    mode.add_argument('--draft',action='store_true',help='Print the edited cue timings')
    mode.add_argument('--preview',type=float,help='Render one frame at this edited time in seconds')
    mode.add_argument('--audio-only',action='store_true')
    args=cli.parse_args()
    work=args.folder/'dialogue'
    work.mkdir(exist_ok=True)
    raw=Lesson(*parse(args.folder,False))
    movie,cues=arrange(raw,work,script,speak,FPS,RATE)
    print('Edited seconds',movie.duration,'frames',movie.frames,'pauses',len(movie.holds),flush=True)
    print('Chapters',movie.chapters.events,'alerts',movie.invites,flush=True)
    if args.draft:
        for a,b,r,text,_,k in cues:
            print(f'{a:8.3f} {b:8.3f}',r,text,'' if k is None else round(k-b,3))
        return
    if args.preview is None:
        make_audio(args.folder,work,movie,cues,titles)
        if args.audio_only:return
    recap(work,draw)
    paths=make_files(work,movie,cues,titles,draw,font,views,tunnel)
    encode(args.folder,work,movie,paths,args.preview)
    if args.preview is None:package(work,args.output)

if __name__=='__main__':main()
