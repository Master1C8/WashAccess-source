"""Check the recorded visit, the delivered files and the invitation signal after encoding."""
import argparse
import hashlib
import json
import re
import subprocess as sp
from pathlib import Path

import numpy as np
from ryan_video import Lesson, parse, views, titles, RATE, FPS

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

def verify_audio(movie,track,ref_path,lesson):
    ref=np.memmap(ref_path,dtype='<f4',mode='r').reshape(-1,2)
    size=0
    energy=err=peak=0.
    hits={}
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
    error=(err/energy)**.5
    print(ref_path.name,'samples',size,'relative AAC error',round(error,4),'peak',round(peak,3),hits,flush=True)
    assert abs(size-len(ref))<=1024 and error<.25 and len(hits)==3

def verify_edition(movie,work,edition,lesson):
    info=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-show_chapters','-of','json',str(movie)]))
    video,=[item for item in info['streams'] if item['codec_type']=='video']
    assert (video['width'],video['height'],video['codec_name'],video['r_frame_rate'])==(1920,1080,'h264',f'{FPS}/1')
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
        if line.startswith(('Guide:','Narrator:','[')):assert line in caps,line
    assert caps.count('[Two rising notes near Ryan]')==2
    sp.run(['ffmpeg','-v','error','-xerror','-threads','3','-i',str(movie),'-map','0:v','-f','null','-'],check=True)
    for i,kind in enumerate([edition,'game']):verify_audio(movie,i,work/(kind+'.f32'),lesson)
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
    work=args.folder/'edit'
    timing=json.loads((work/'timing.json').read_text())
    intervals=[item['response'] for item in timing if item['response'] is not None]
    assert min(intervals)>=.82
    print('Spoken lines',len(timing),'instructions with a response interval',len(intervals),'minimum',min(intervals))
    common=verify_edition(args.output/'Без диктора.mp4',work,'guide',lesson)
    assert verify_edition(args.output/'С диктором.mp4',work,'narrated',lesson)==common
    print('Matched video and secondary audio',common.decode())

if __name__=='__main__':main()
