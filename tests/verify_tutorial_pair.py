"""Verify two independent recordings and their delivered MP4s as one lesson."""
from pathlib import Path
import argparse
import json
import re
import subprocess as sp
import sys

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from live_ryan import parse, check, require, verify_chapters, replies, FPS
from tutorial_modes import NAMES, OUTPUTS, mode_of

def inspect_take(take,expected,path):
    ev,n=parse(take,False)
    require(mode_of(ev)==expected,'Wrong mode for '+expected)
    check(take,ev,n)
    log=(take/'game.log').read_text()
    profile,=re.findall(r'^\[WA\] installed (.+)$',log,re.M)
    require(not re.search(r'\[replay\]|\[campaign\]|Unmapped English prompt',log),'Unexpected source or unmapped speech')
    game={Path(file).name:digest for digest,file in (line.split(maxsplit=1) for line in (take/'build.txt').read_text().splitlines())}
    choices=[(index,tuple(labels)) for index,labels in replies(ev).values()]
    # The cold-water reaction is random and the number of reminders
    # depends on travel time. Compare every line of the three story nodes.
    lines=[]
    for block in log.split('Running node ')[1:]:
        node=block.splitlines()[0].strip()
        if node in ('Ryan_1_intro','Ryan_1_required','Ryan_1_Outro'):
            text=re.findall(r'^\[take\] \d+ line (.+)$',block,re.M)
            require(text,'No dialogue in '+node)
            lines.append((node,text))
    require([name for name,text in lines]==['Ryan_1_intro','Ryan_1_required','Ryan_1_Outro'],'Story branch')
    info=json.loads(sp.check_output(['ffprobe','-v','error','-of','json','-show_format','-show_streams','-show_chapters',str(path)]))
    require(info['format']['tags']['title'].endswith(NAMES[expected]),'Wrong MP4 title')
    verify_chapters(info,(take/'live/chapters.txt').read_text())
    require(abs(float(info['format']['duration'])-n/FPS)<.05,'Wrong MP4 duration')
    print(expected,path,n/FPS,'seconds',len(info['chapters']),'chapters',game['WashAccess.dll'])
    return profile,[game[name] for name in ('Assembly-CSharp.dll','YarnSpinner.Unity.dll')],choices,lines

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    for mode in NAMES:
        ap.add_argument(mode,type=Path)
        ap.add_argument('--'+mode+'-mp4',type=Path,default=OUTPUTS[mode])
    args=ap.parse_args()
    a,b=[inspect_take(getattr(args,m),m,getattr(args,m+'_mp4')) for m in NAMES]
    require(a[0]!=b[0],'Shared save profile')
    require(a[1]==b[1],'Different base games')
    require(a[2]==b[2],'Different reply paths')
    require(a[3]==b[3],'Different Ryan lines')
    print('PASS independent profiles, matching game, replies and Ryan story dialogue')
if __name__=='__main__':main()
