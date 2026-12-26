"""Check the stereo export against the captured Unity mix and the dip event."""
import json
import re
import subprocess
import sys
from pathlib import Path

import numpy as np

folder = Path(sys.argv[1])
movie = 'WashAccess - Front Leg Stereo.mp4'
log = (folder / 'game.log').read_text()
real='guide select' in log
if real:movie='WashAccess - Real Time.mp4'
assert '[leg] complete 7234/7234' in log and 'Exception:' not in log
for layer in ['Breath', 'Chest', 'Dip', 'Drips', 'Brush']:
    assert '[wash-layer] ' + layer + ' ' in log, layer
streams = json.loads(subprocess.check_output([
    'ffprobe', '-v', 'error', '-select_streams', 'a', '-show_streams', '-of', 'json', movie
]))['streams']
assert len(streams) == 2 and all(s['channels'] == 2 for s in streams)
assert streams[0]['disposition']['default'] == 1
rate = 48000
dip = int(re.search(r'\[take\] (\d+) speech Губка намочена', log)[1])/500 + 7
scrub = int(re.search(r'\[take\] (\d+) keys .*Enter', log)[1])/500 + 11
if real:
    dip=(dip-7)/2
    scrub=(scrub-11)/2
    cues=open('WashAccess - Real Time.srt').read()
    events=[(int(t)/1000,k.split(',')) for t,k in re.findall(r'^\[take\] (\d+) keys (.*)$',log,re.M)]
    for label,key in [('Press N','N'),('Turn right','L'),('Walk toward','W'),('Press E.','E'),
                      ('Press E to wet','E'),('Hold Y','Y'),('Hold Enter','Enter')]:
        block=next(b for b in cues.split('\n\n') if label in b)
        _,m,s,ms=map(int,re.split('[:,]',block.splitlines()[1].split(' --> ')[1]))
        end=60*m+s+ms/1000
        action=next(t for t,keys in events if t>end and key in keys)
        print(label, 'reaction',round(action-end,2))
        assert .45<action-end<3.5
def rms(x):
    return np.sqrt(np.mean(x*x))

for i, name in enumerate(['mix', 'game']):
    audio = np.frombuffer(subprocess.check_output([
        'ffmpeg','-v','error','-i',movie,'-map',f'0:a:{i}','-f','f32le','-'
    ]), '<f4').reshape(-1, 2)
    ref = np.memmap(folder/'english'/(name+'.f32'), dtype='<f4', mode='r').reshape(-1,2)
    assert abs(len(audio)-len(ref)) < 2048
    n = min(len(audio),len(ref))
    error = rms(audio[:n]-ref[:n])/rms(ref[:n])
    print(name, 'relative AAC error', round(float(error),3), 'peak', abs(audio).max())
    assert error < .25
    for label, t, span in [('dip',dip,.7),('drops',dip+(.85 if real else 1.7),.65),('scrubbing',scrub+1,2)]:
        window = audio[int(t*rate):int((t+span)*rate)]
        change = rms(window[:,0]-window[:,1])
        print(label, round(t,2), 'RMS', rms(window), 'stereo difference', change)
        assert rms(window) > .001 and change > .0001
        if i == 0:
            raw = np.memmap(folder/'english/game.f32',dtype='<f4',mode='r').reshape(-1,2)
            assert np.array_equal(ref[int(t*rate):int((t+span)*rate)],raw[int(t*rate):int((t+span)*rate)])
