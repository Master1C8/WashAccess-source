"""Render linked stereo, commentary, captions, chapters and the two local MP4 editions."""
import json
import subprocess as sp
import numpy as np

RATE=48000

def stamp(t):
    n=round(1000*t)
    return f'{n//3600000:02}:{n//60000%60:02}:{n//1000%60:02},{n%1000:03}'

def prepare(folder,work,lesson):
    length=round(RATE*lesson.duration)
    samples=np.memmap(folder/'audio.f32',dtype='<f4',mode='r').reshape(-1,2)
    assert len(samples)<=length
    # Both channels get one gain envelope. Preserve pan, and the relative
    # changes within a splash or a footstep, at each gain transition.
    block=RATE//2
    rms=np.array([np.std(samples[j:j+block]) for j in range(0,len(samples),block)])
    assert np.isfinite(rms).all()
    assert any(np.std(samples[j:j+block,0]-samples[j:j+block,1])>.0001 for j in range(0,len(samples),block))
    gains=np.clip(.048/np.maximum(.0001,rms),.6,12)
    gains=np.convolve(np.pad(gains,(2,2),mode='edge'),np.array([1,2,4,2,1])/10,'valid')
    game=np.memmap(work/'continuous.f32',dtype='<f4',mode='w+',shape=(length,2))
    indices=(np.arange(len(rms))+.5)*block
    for j in range(0,len(samples),RATE*8):
        buf=samples[j:j+RATE*8]
        factor=np.interp(np.arange(j,j+len(buf)),indices,gains).astype('f')
        game[j:j+len(buf)]=.94*np.tanh(buf*factor[:,None]*1.35)
    game[:4800]*=np.linspace(0,1,4800)[:,None]
    game[len(samples)-19200:len(samples)]*=np.linspace(1,0,19200)[:,None]
    game.flush()
    paced=np.memmap(work/'game.f32',dtype='<f4',mode='w+',shape=(length,2))
    # The edit adds whole frames without stretching any source audio. Gently
    # close and reopen both channels at each reading pause.
    pos=dest=0
    for frame,added in lesson.holds+[(lesson.frames,0)]:
        stop=min(frame*(RATE//24),len(samples))
        size=stop-pos
        assert size>=0
        paced[dest:dest+size]=game[pos:stop]
        ramp=min(size//2,4800)
        if ramp:
            paced[dest:dest+ramp]*=np.linspace(0,1,ramp)[:,None]
            paced[dest+size-ramp:dest+size]*=np.linspace(1,0,ramp)[:,None]
        pos=stop
        dest+=size+added*(RATE//24)
    assert pos==len(samples) and abs(dest-lesson.rawframes*RATE//24)<2048
    paced.flush()
    return paced

def render_mix(work,cues,game,edition):
    mix=np.memmap(work/(edition+'.f32'),dtype='<f4',mode='w+',shape=game.shape)
    mix[:]=game
    spoken=[]
    for at,end,role,text,voice,key in cues:
        if role=='Narrator' and edition=='guide': continue
        start=round(at*RATE)
        stop=start+len(voice)
        assert stop<=len(mix)
        v=voice*(.112/voice.std())
        v=.93*np.tanh(v/.93)
        # Duck by the same amount on both sides, with short ramps outside speech.
        pre=min(start,3600)
        post=min(len(mix)-stop,5800)
        mix[start-pre:start]*=np.linspace(1,.62,pre)[:,None]
        mix[stop:stop+post]*=np.linspace(.62,1,post)[:,None]
        mix[start:stop]=np.clip(.62*mix[start:stop]+v[:,None],-.94,.94)
        spoken.append((at,end,role+': '+text))
    mix.flush()
    return spoken

def captions(lesson,spoken):
    result=list(spoken)
    # Place nonverbal labels between lines, or alongside the line if they overlap.
    sounds=[(lesson.states['WalkingToWash'],'Gate opens'),
            (lesson.states['WalkingToExit'],'Exit gate opens')]
    sounds.extend((t,'Sponge splashes in the bucket') for t in lesson.dips)
    for tag in ['wash','done']:
        sounds.append((lesson.invites[tag],'Two rising notes near Ryan'))
    for phrase,label in [('Scrub the dirty areas','Sponge rubbing, rising clean tone'),
                         ('Rinse off the foam','Water sprays, foam decreases')]:
        t=next(t for t,x in lesson.work if x==phrase)
        if phrase.startswith('Rinse'):
            t=next(at for at,clean,foam in lesson.meter.events if at>t and foam<lesson.meter.at(t)[2]-40)
        else:
            t=next(at for at,clean,foam in lesson.meter.events if at>t and clean>0)
        sounds.append((t,label))
    for at,label in sorted(sounds):
        near=[(i,line) for i,line in enumerate(result) if line[0]<at+1.3 and line[1]>at-.25]
        if near:
            i,(a,b,text)=near[0]
            result[i]=(a,b,text+'\n['+label+']')
        else:
            result.append((at,at+1.25,'['+label+']'))
    result.sort()
    # Keep optional closed captions on screen between related short phrases.
    for i,(a,b,text) in enumerate(result):
        limit=result[i+1][0] if i+1<len(result) else lesson.duration
        result[i]=(a,min(limit,max(b+1.2,a+3.6)),text)
    for i,(a,b,_) in enumerate(result):
        assert 0<=a<b<=lesson.duration and (i==0 or result[i-1][1]<=a),result[max(0,i-1):i+1]
    return result

def make_audio(folder,work,lesson,cues,titles):
    game=prepare(folder,work,lesson)
    timings=[]
    for at,end,role,text,voice,key in cues:
        timings.append(dict(start=at,end=end,role=role,text=text,key=key,
                       response=None if key is None else key-end))
    (work/'pacing.json').write_text(json.dumps(dict(holds=lesson.holds,panels=lesson.panels),indent=2))
    (work/'timing.json').write_text(json.dumps(timings,ensure_ascii=False,indent=2))
    meta=[';FFMETADATA1','title=WashAccess — First shift with Ryan',
          'comment=Scripted keyboard input. English dialogue and replies. Reading pauses. Illustrative visual simulations.']
    assert [i for at,i in lesson.chapters.events]==list(range(len(titles)))
    for i,(at,step) in enumerate(lesson.chapters.events):
        end=lesson.chapters.times[i+1] if i+1<len(titles) else lesson.duration
        meta+=['[CHAPTER]','TIMEBASE=1/1000',f'START={round(1000*at)}',f'END={round(1000*end)}','title='+titles[step]]
    (work/'chapters.txt').write_text('\n'.join(meta)+'\n')
    for edition in ['guide','narrated']:
        spoken=render_mix(work,cues,game,edition)
        cap=captions(lesson,spoken)
        (work/(edition+'.srt')).write_text('\n'.join(
            f'{i+1}\n{stamp(a)} --> {stamp(b)}\n{text}\n' for i,(a,b,text) in enumerate(cap)))
    for kind in ['guide','narrated','game']:
        sp.run(['ffmpeg','-v','error','-y','-f','f32le','-ar','48000','-ac','2','-i',str(work/(kind+'.f32')),
                '-c:a','aac','-b:a','192k',str(work/(kind+'.m4a'))],check=True)

def package(work,dest):
    dest.mkdir(parents=True,exist_ok=True)
    for edition,name,voice in [('guide','Без диктора','Dialogue, replies and guide'),('narrated','С диктором','Dialogue, replies, guide and commentary')]:
        target=dest/(name+'.mp4')
        if target.exists():raise FileExistsError(target)
        # FFmpeg 9 can infer a 192 MHz movie clock from the other tracks.
        # At that scale even one long chapter overflows the QuickTime sample duration.
        sp.run(['ffmpeg','-v','error','-n','-i',str(work/'picture.mp4'),'-i',str(work/(edition+'.m4a')),
                '-i',str(work/(edition+'.srt')),'-i',str(work/'game.m4a'),'-i',str(work/'chapters.txt'),
                '-map','0:v','-map','1:a','-map','2:s','-map','3:a','-map_metadata','4','-map_chapters','4',
                '-c','copy','-c:s','mov_text','-metadata:s:s:0','language=eng','-metadata:s:a:0','language=eng',
                '-metadata:s:a:1','language=zxx','-metadata:s:a:0','handler_name='+voice,
                '-metadata:s:a:1','handler_name=Game and mod only','-disposition:a:0','default',
                '-disposition:s:0','0','-disposition:a:1','0','-movie_timescale','24000','-movflags','+faststart',str(target)],check=True)
