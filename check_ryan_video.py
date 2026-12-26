"""Check the recorded visit, the delivered files and the invitation signal after encoding."""
import argparse
import hashlib
import json
import re
import subprocess as sp
from pathlib import Path

import numpy as np
from ryan_video import Lesson, parse, views, titles, RATE, FPS
from ryan_dialogue import dialogue
from ryan_pacing import shifted
from ryan_layout import W,H
from PIL import Image

def verify_visit(folder):
    log=(folder/'game.log').read_text()
    lesson=Lesson(*parse(folder,False))
    assert not re.search(r'\[four\] FAIL|Invalid dragon state|FAILED TO SAVE|FILE SAVE FAILED|id level_2 value True',log)
    states='WaitingToAppear WalkingToWindow WaitingToBeLetIn WaitingOnIntroDialogue WalkingToWash WaitingOnBeingWashed WaitingOnExitButton WalkingToExit Exited'.split()
    assert re.findall(r'^Dragon state changed: (\w+) -> (\w+)$',log,re.M)==list(zip(states,states[1:]))
    assert [x for _,k,x in lesson.ev if k=='invite']==['window','wash','done']
    for value in ['False','True']:
        assert log.count('[talk] available done='+value+' playing=True')==1
    for layer in ['Breath','Chest','Dip','Drips','Brush']:
        assert '[wash-layer] '+layer+' ' in log
    assert '[rinse] foam ' in log and '[sponge] progress ' in log
    assert [key for t,key in lesson.controls[:10]]==['help','status','next','tap','next','tap','floor','next','hold','release']
    assert sorted(int(f.stem) for f in folder.glob('0*.jpg'))==list(range(lesson.rawframes))
    assert len(views)==6 and not any(re.search('blind|total',name,re.I) for name in views)
    profile,=re.findall(r'^\[WA\] installed (.+)$',log,re.M)
    location=Path(profile).resolve()
    assert location.parent==(Path.home()/'Library/Application Support/org.washaccess.test').resolve()
    assert re.fullmatch('[a-f0-9]{32}',location.name)
    save,=location.glob('*/slot1/savegame.dgn')
    rows=json.loads(save.read_text())
    assert [x['levelIndex'] for x in rows if 'levelIndex' in x]==[1]
    assert [x['boolValue'] for x in rows if x.get('id')=='level_1_complete']==[True]
    print('Saved visit',hashlib.sha256(save.read_bytes()).hexdigest())
    print('Chapters',lesson.chapters.events,'frames',lesson.rawframes,'invites',lesson.invites)
    print('Meter at final invitation',lesson.meter.at(lesson.invites['done']))
    return lesson

def alert(samples):
    # Match the mod's two-note SFX (Conversation.cs) on the central mono sum.
    n=np.arange(5760)
    def tone(freq):
        return np.sin(np.pi*n/5760)*np.sin(2*np.pi*freq*n/RATE)
    ref=np.concatenate([tone(520),np.zeros(1920),tone(780)])
    x=samples.mean(axis=1)
    corr=np.fft.irfft(np.fft.rfft(x,65536)*np.conj(np.fft.rfft(ref,65536)))[:len(x)-len(ref)]
    index=abs(corr).argmax()
    strength=abs(corr[index])/np.linalg.norm(ref)/np.linalg.norm(x[index:index+len(ref)])
    return index/RATE-.3,float(strength)

def verify_dialogue(raw,work,timing):
    pacing=json.loads((work/'pacing.json').read_text())
    movie=shifted(raw,pacing['holds'],FPS)
    turns=list(dialogue(movie))
    panels=pacing['panels']
    assert len(turns)==len(panels)==31
    assert all(a['end']+.31<=b['start'] for a,b in zip(timing,timing[1:]))
    assert timing[-1]['end']<movie.duration
    for panel,(at,press,role,text) in zip(panels,turns):
        assert panel['speaker']==role and abs(at-panel['start'])<.001
        local=[x for x in timing if at-.001<=x['start']<panel['stop']-.001]
        if role=='Ryan':
            assert panel['line']==text and press-at>=5.49
            assert [x['text'] for x in local if x['role']=='Ryan']==([text] if text!='...' else [])
            if text=='...':assert local[0]['text']=='Ryan pauses.'
            assert press-local[-1]['end']>=2.29
        else:
            assert panel['options']==text and panel['selected']==1
            assert abs(panel['press']-press)<.001 and panel['stop']-press>=4.49
            assert [x['text'] for x in local if x['role']=='Kobold']==text
            assert [x['text'] for x in local if x['text'].startswith('Reply ')]==[
                f'Reply {j+1} of {len(text)}.' for j in range(len(text))]+['Reply one selected.']
            assert len(panel['reads'])==len(text)
            assert all(b-a>=5.49 for a,b in zip(panel['reads'],panel['reads'][1:]+[press]))
            assert local[-2]['end']+3.6<=press<local[-1]['start']
    print('Verified 24 voiced lines, one pause, six menus, 11 spoken replies and six confirmations')
    return movie

def verify_audio(movie,track,ref_path,lesson,timing):
    ref=np.memmap(ref_path,dtype='<f4',mode='r').reshape(-1,2)
    size=0
    energy=err=peak=0.
    hits={}
    # Compare each speaker interval to the isolated speech contribution.
    # Equal guide and effects in a commentary-only interval prove exclusion.
    effects=np.memmap(ref_path.parent/'game.f32',dtype='<f4',mode='r').reshape(-1,2)
    segments=[]
    if not track:
        for item in timing:
            begin=round(item['start']*RATE)
            end=round(item['end']*RATE)
            included=item['role']!='Narrator' or ref_path.stem=='narrated'
            if included:segments.append((begin,end,item['role']))
            else:assert np.array_equal(ref[begin:end],effects[begin:end])
    scores=[]
    with sp.Popen(['ffmpeg','-v','error','-xerror','-i',str(movie),'-map',f'0:a:{track}',
                   '-f','f32le','-'],stdout=sp.PIPE) as process:
        # Preserve short overlapping windows without buffering a full decoded movie.
        tail=np.empty((0,2),dtype='f')
        while True:
            buf=process.stdout.read(RATE*8*5)
            if not buf:break
            x=np.frombuffer(buf,'<f4').reshape(-1,2)
            expected=ref[size:size+len(x)]
            assert np.isfinite(x).all()
            for begin,end,role in segments:
                if not size<=begin<size+len(x) and not begin<size<end:continue
                lo=max(size,begin)
                hi=min(size+len(x),end)
                signal=(ref[lo:hi]-.62*effects[lo:hi]).mean(axis=1)
                got=(x[lo-size:hi-size]-.62*effects[lo:hi]).mean(axis=1)
                if lo==begin:totals=np.zeros(3)
                totals+=np.array([signal@got,signal@signal,got@got])
                if hi==end:
                    score=totals[0]/np.sqrt(totals[1]*totals[2])
                    assert score>.92 and totals[1]>2,(begin,role,score)
                    scores.append(score)
            energy+=float(np.sum(expected**2))
            err+=float(np.sum((x[:len(expected)]-expected)**2))
            peak=max(peak,float(np.max(abs(x))))
            offset=size-len(tail)
            span=np.concatenate([tail,x])
            for key in ('wash','done'):
                at=round(lesson.invites[key]*RATE)-offset
                if at>=14400 and at+38400<=len(span):
                    lag,match=alert(span[at-14400:at+38400])
                    hits[key]=(round(lag,4),round(match,3))
                    assert abs(lag)<.08 and match>.09,(key,lag,match)
            dip=round(lesson.dips[0]*RATE)-offset
            if 0<=dip<=len(span)-33600:
                window=span[dip:dip+33600]
                assert np.std(window)>.001 and np.std(window[:,0]-window[:,1])>.0001
                hits['dip']=True
            size+=len(x)
            tail=span[-RATE*2:]
        assert process.wait()==0
    assert len(scores)==len(segments)
    if scores:print('Decoded vocal intervals',len(scores),'minimum correlation',round(float(min(scores)),4))
    error=(err/energy)**.5
    print(ref_path.name,'samples',size,'relative AAC error',round(error,4),'peak',round(peak,3),hits,flush=True)
    assert abs(size-len(ref))<=1024 and error<.25 and len(hits)==3

def verify_panels(movie,work,lesson):
    # Compare the reading area in every decoded frame to the authored state.
    # The metric excludes moving game tiles and measures only panel luminance.
    frames={int(n) for n in re.findall(r'file panel-(\d+).png',(work/'panels.txt').read_text())}
    assert 0 in frames
    command=['ffmpeg','-v','error','-xerror','-threads','4','-i',str(movie),'-map','0:v:0',
             '-vf','crop=1920:536:0:904,scale=480:134:flags=area:out_range=full,format=gray',
             '-f','rawvideo','-']
    maximum=(0.,0)
    n=0
    with sp.Popen(command,stdout=sp.PIPE) as process:
        while True:
            block=process.stdout.read(480*134)
            if not block:break
            if n in frames or n==lesson.rawframes:
                name='end.png' if n==lesson.rawframes else f'panel-{n:06}.png'
                with Image.open(work/name) as image:
                    top=904 if name=='end.png' else 2
                    area=image.crop((0,top,1920,top+536)).convert('L').resize((480,134),Image.Resampling.BOX)
                    target=np.asarray(area,dtype=np.int16).ravel()
            decoded=np.frombuffer(block,dtype=np.uint8)
            difference=np.abs(decoded-target)
            maximum=max(maximum,(float(np.mean(difference>45)),n))
            n+=1
        assert process.wait()==0 and n==lesson.frames
    print('Decoded panel frames',n,'states',len(frames),'largest changed fraction and frame',maximum)
    assert maximum[0]<.005,maximum

def verify_edition(movie,work,edition,lesson):
    info=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-show_chapters','-of','json',str(movie)]))
    video,=[item for item in info['streams'] if item['codec_type']=='video']
    assert (video['width'],video['height'],video['codec_name'],video['r_frame_rate'])==(W,H,'h264',f'{FPS}/1')
    assert int(video['nb_frames'])==lesson.frames
    assert abs(float(video['duration'])-lesson.duration)<.001
    assert [c['tags']['title'] for c in info['chapters']]==list(titles)
    chapter_track,=[s for s in info['streams'] if s['codec_type']=='data']
    assert int(chapter_track['nb_frames'])==len(titles) and abs(float(chapter_track['duration'])-lesson.duration)<.001
    for c,t in zip(info['chapters'],lesson.chapters.times):
        assert abs(float(c['start_time'])-t)<.002
    audio=[item for item in info['streams'] if item['codec_type']=='audio']
    assert [s['disposition']['default'] for s in audio]==[1,0]
    assert all(a['channels']==2 and int(a['sample_rate'])==RATE for a in audio)
    assert audio[1]['tags']['handler_name']=='Game and mod only'
    caps=sp.check_output(['ffmpeg','-v','error','-i',str(movie),'-map','0:s:0','-f','srt','-']).decode()
    assert ('Narrator:' in caps)==(edition=='narrated')
    for line in (work/(edition+'.srt')).read_text().splitlines():
        if line.startswith(('Guide:','Narrator:','Ryan:','Kobold:','[')):assert line in caps,line
    assert caps.count('[Two rising notes near Ryan]')==2
    assert caps.count('Ryan: ')==24 and caps.count('Kobold: ')==11
    assert caps.count('Reply one selected.')==6
    timing=json.loads((work/'timing.json').read_text())
    if edition=='guide':verify_panels(movie,work,lesson)
    else:sp.run(['ffmpeg','-v','error','-xerror','-threads','4','-i',str(movie),'-map','0:v','-f','null','-'],check=True)
    for i,kind in enumerate([edition,'game']):verify_audio(movie,i,work/(kind+'.f32'),lesson,timing)
    with movie.open('rb') as f:
        digest=hashlib.sha256()
        for block in iter(lambda:f.read(2**20),b''):digest.update(block)
    print(movie,digest.hexdigest(),flush=True)
    return sp.check_output(['ffmpeg','-v','error','-i',str(movie),'-map','0:v','-map','0:a:1','-c','copy','-f','streamhash','-'])

def main():
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder',type=Path)
    cli.add_argument('--output',type=Path,default=Path('Видео/Первая смена с Райаном'))
    cli.add_argument('--capture-only',action='store_true')
    args=cli.parse_args()
    lesson=verify_visit(args.folder)
    if args.capture_only:return
    work=args.folder/'dialogue'
    timing=json.loads((work/'timing.json').read_text())
    intervals=[item['response'] for item in timing if item['response'] is not None]
    lesson=verify_dialogue(lesson,work,timing)
    assert min(intervals)>=2.29
    print('Spoken lines',len(timing),'instructions with a response interval',len(intervals),'minimum',min(intervals))
    common=verify_edition(args.output/'Без диктора.mp4',work,'guide',lesson)
    assert verify_edition(args.output/'С диктором.mp4',work,'narrated',lesson)==common
    print('Matched video and secondary audio',common.decode())

if __name__=='__main__':main()
