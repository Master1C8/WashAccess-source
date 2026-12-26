"""Control policies shared by the Ryan compositor and capture checks."""
from pathlib import Path
import re

NAMES={'assisted':'01 • F1–F4 • Assisted', 'guided':'02 • F2 + F3 • Manual'}
FOLDER=Path('Видео/Первая смена с Райаном')
OUTPUT=FOLDER/'WashAccess — Live English.mp4'
OUTPUTS={'assisted':FOLDER/'01 — Assisted — F1 to F4.mp4',
         'guided':FOLDER/'02 — Manual — F2 and F3.mp4', 'mixed':OUTPUT}
TASKS={'Window':'Find the window','Gate':'Let Ryan in','Sponge':'Pick up the sponge',
       'Dip':'Wet the sponge','Scrub':'Scrub with the radar','Return':'Return the sponge',
       'Bucket':'Pick up the bucket','Place':'Place it under the tap','Tap':'Fill the bucket',
       'Sprayer':'Pick up the sprayer','Rinse':'Rinse the foam','Exit':'Open the exit gate',
       'Talk':'Talk to Ryan','Goodbye':'Say goodbye'}

def mode_of(events):
    modes=[x for _,k,x in events if k=='mode']
    if not modes:return 'mixed'  # pre-pair captures have their own leg evidence
    if len(modes)!=1 or modes[0] not in OUTPUTS:raise ValueError('Invalid tutorial mode')
    return modes[0]

def check_radar(events):
    scan=False
    for _,k,x in events:
        if k=='task':scan=x in ('Scrub','Rinse')
        if not scan or k!='keys':continue
        keys=set(x.split(','))
        if 'Y' in keys:
            # Validate continuity once scanning begins until the requested
            # direction or first stroke. Release after that is allowed.
            if 'O' in keys or 'Enter' in keys:scan=False
            else:scan='held'
        elif scan=='held':raise ValueError('Radar released before direction or stroke')

def check_controls(events):
    mode=mode_of(events)
    if mode=='mixed':return
    keys=[(t,set(x.split(','))) for t,k,x in events if k=='keys' and x]
    used={key for _,state in keys for key in state}
    function={key for key in used if re.fullmatch('F[0-9]+',key)}
    assists=[x for _,k,x in events if k=='assist']
    tasks=[x for _,k,x in events if k=='task']
    if mode=='assisted':
        if function!={'F1','F2','F3','F4'} or used-function-{'Period','Tab','Enter'} or tasks:
            raise ValueError('Unexpected assisted keys or manual task')
        if not {'Scrub surface','Rinse surface','Use InteractableDragonWindow',
                'Use InteractableDismissButton','Use InteractableDragonTalk',
                'Use InteractableWetSponge','Use InteractableToolEquip'}<=set(assists):
            raise ValueError('Missing assisted interaction')
        guides={x for _,k,x in events if k=='guide'}
        if not {'hold','tap'}<=guides:raise ValueError('Missing F4 tap or hold')
    else:
        check_radar(events)
        if function!={'F2','F3'}:raise ValueError('Only F2 and F3 are allowed')
        if assists:raise ValueError('Assistance started in manual mode')
        if not {'N','R','E','Y','O','Enter','W'}<=used or not used&set('IJKL'):
            raise ValueError('Missing manual navigation')
        if not {'Window','Gate','Sponge','Dip','Scrub','Sprayer','Rinse','Talk','Goodbye','Exit'}<=set(tasks):
            raise ValueError('Missing manual task')
        task=''
        strokes=set()
        for _,kind,value in events:
            if kind=='task':task=value
            if kind=='keys' and {'Y','Enter'}<=set(value.split(',')):strokes.add(task)
        if not {'Scrub','Rinse'}<=strokes:raise ValueError('Missing manual tool use')
    print(mode,'function keys',sorted(function),'assisted steps',len(assists),'manual steps',len(tasks))

def task_chapters(events):
    mode=mode_of(events)
    chapters={}
    for t,k,x in events:
        if mode=='assisted' and k=='assist':
            label={'Scrub surface':'Automatic scrub','Rinse surface':'Rinse the foam',
                   'Use InteractableWetSponge':'Wet the sponge',
                   'Use InteractableWaterSource':'Fill the bucket'}.get(x)
            if label:chapters.setdefault(label,t)
        if mode=='guided' and k=='task' and x in ('Scrub','Bucket','Sprayer','Rinse','Dip'):
            chapters.setdefault(TASKS[x],t)
    return [(t,label) for label,t in chapters.items()]
