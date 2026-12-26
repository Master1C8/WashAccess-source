"""Compare timed lower-panel transitions with luma decoded from the delivery."""
from pathlib import Path
import subprocess as sp
import sys

import numpy as np
from PIL import Image

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from live_ryan import OUTPUTS, SECTION, cards, parse, mode_of

take=Path(sys.argv[1])
events,n=parse(take,False)
path=Path(sys.argv[2]) if len(sys.argv)>2 else OUTPUTS[mode_of(events)]
reference={}
for frame,img in cards(events,n,False):
    reference[frame]=np.asarray(img.convert('L').resize((480,134),Image.Resampling.BOX),dtype=np.float32)
w,h=480,134
checks=set(reference)
checks.update(i-1 for i in reference if i>0)
checks.update(range(0,n,SECTION))
checks.add(n-1)
cmd=['ffmpeg','-v','error','-xerror','-nostdin','-threads','4','-i',str(path),'-map','0:v:0','-an',
     '-vf','crop=1920:538:0:902,scale=480:134:in_range=tv:out_range=full:flags=area,format=gray',
     '-pix_fmt','gray','-f','rawvideo','-']
loss=[]
with sp.Popen(cmd,stdout=sp.PIPE) as proc:
    frame=0
    while True:
        raw=proc.stdout.read(w*h)
        if not raw:break
        if frame in checks:
            measured=np.frombuffer(raw,dtype=np.uint8).reshape(h,w)
            want=max(i for i in reference if i<=frame)
            loss.append((float(np.abs(measured-reference[want]).mean()),frame))
        frame+=1
assert proc.returncode==0 and n==frame and len(loss)==len(checks)
print(f'{len(reference)} panels. {len(loss)} frames. Largest mean absolute luma errors',sorted(loss,reverse=True)[:4])
assert max(loss)[0]<4
