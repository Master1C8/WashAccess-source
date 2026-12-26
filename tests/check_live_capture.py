"""Boundary checks for live captures. These fixtures do not exercise Unity."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from live_ryan import leg_passes, replies, speech, verify_chapters

def rejects(fn,events,why):
    try:fn(events)
    except ValueError as error:
        assert why in str(error),error
    else:raise AssertionError('Expected '+why)

events=[(0,'leg','start'),(1,'legs','.l 0 100 0 100 0'),
        (4,'legs','.l 100 100 0 100 0'),(5,'leg','covered'),
        (8,'leg','automatic'),(10,'legs','.l 100 100 40 100 1'),
        (12,'legs','.l 100 100 98 100 1')]
assert leg_passes(events)==(0,5,10,12,'Left','Right')
def changed(index,line):
    rows=events[:]
    rows[index]=(*rows[index][:2],line)
    return rows
rejects(leg_passes,changed(2,'.l 100 100 0 100 1'),'Assistance running during manual')
rejects(leg_passes,changed(2,'.l 78 100 0 100 0'),'Manual leg incomplete')
rejects(leg_passes,changed(2,'.l 100 100 98 100 0'),'Opposite leg washed before F4')
rejects(leg_passes,changed(6,'.l 100 100 52 100 1'),'Automatic leg incomplete')
rejects(leg_passes,changed(6,'.r 100 100 98 100 1'),'Leg mapping changed')
menu=[(1,'spoken','5 400 200 Reply 1 of 2. First'),(4,'spoken','5 400 200 Reply 2 of 2. Second'),
      (7,'spoken','5 400 200 Reply 1 of 2. First'),(10,'keys','Enter')]
assert replies(menu)[4]==(2,('First','Second'))
rejects(replies,menu[:-1],'Unconfirmed menu')
rejects(replies,menu[:1]+menu[2:],'First')
rejects(speech,[(0,'spoken','0 400 200 Радар')],'Non-English speech')
print('PASS manual and assisted leg evidence, reply order, English speech')

# A high movie timescale can collapse the first chapters to zero in MP4.
# Keep counts and labels intact to exercise the timing check itself.
metadata=''.join(f'[CHAPTER]\nTIMEBASE=1/1000\nSTART={i*60000}\nEND={(i+1)*60000}\ntitle=Part {i}\n' for i in range(15))
chapters=[dict(start_time=str(i*60),end_time=str((i+1)*60),tags={'title':f'Part {i}'}) for i in range(15)]
def check_times(rows):
    verify_chapters({'chapters':rows},metadata)
check_times(chapters)
rejects(check_times,[dict(chapters[0],end_time='0'),*chapters[1:]],'Chapter boundary Part 0')
rejects(check_times,[chapters[0],dict(chapters[1],start_time='0'),*chapters[2:]],'Chapter boundary Part 1')
print('PASS MP4 chapter boundaries')

from tutorial_modes import check_controls, mode_of
assisted=[(0,'mode','assisted'),(1,'guide','tap'),(3,'guide','hold')]
assisted.extend((i,'keys',key) for i,key in enumerate(['F1','F2','F3','F4','Tab','Period','Enter']))
assisted.extend((i,'assist','Use Interactable'+key) for i,key in enumerate(['DragonWindow','DismissButton','DragonTalk','WetSponge','ToolEquip']))
assisted.extend([(10,'assist','Scrub surface'),(12,'assist','Rinse surface')])
check_controls(assisted)
rejects(check_controls,assisted+[(15,'keys','Y,Enter')],'Unexpected assisted keys')
rejects(check_controls,assisted[:-1],'Missing assisted interaction')
guided=[(0,'mode','guided'),(1,'keys','F2'),(2,'keys','F3'),(3,'spoken','0 60 30 Press F4 for assistance.')]
guided.extend((i,'keys',key) for i,key in enumerate(['N','R,W,L','E','Y,O']))
for task in 'Window Gate Sponge Dip Scrub Talk Sprayer Rinse Goodbye Exit'.split():
    guided.append((len(guided),'task',task))
    if task in ('Scrub','Rinse'):guided.append((len(guided),'keys','Y,I,Enter'))
check_controls(guided)
for key in ('F1','F4','LeftShift,F7','F12'):
    rejects(check_controls,guided+[(90,'keys',key)],'Only F2 and F3')
rejects(check_controls,guided+[(90,'assist','Rinse surface')],'Assistance started')
rejects(check_controls,guided[:-3]+guided[-2:],'Missing manual tool use')
rejects(mode_of,guided+assisted,'Invalid tutorial mode')
print('PASS separate assisted and guided control policies')

from tutorial_modes import check_radar
radar=[(0,'task','Scrub'),(1,'keys','Y'),(4,'keys','Y,O'),(8,'keys','Y,Enter')]
check_radar(radar)
rejects(check_radar,radar[:2]+[(1.1,'keys','')]+radar[2:],'Radar released')
print('PASS radar hold through the direction request')

from live_ryan import check_pacing
reaction=[(0,'task','Rinse'),(1,'spoken','0 200 100 The dragon reacts to the cold water'),(2,'keys','Y,I,Enter')]
def pace(ev):
    check_pacing(ev,240)
pace(reaction)
rejects(pace,reaction+[(2.5,'keys','E')],'Non-rinse input')
rejects(pace,reaction+[(2.5,'spoken','0 30 100 Tail')],'Truncated speech')
rejects(pace,[reaction[0],(1,'spoken','0 200 100 The dragon wants to talk.'),reaction[2]],'Early input')
rejects(pace,[reaction[0],(1,'spoken','1 200 100 Eep!'),reaction[2]],'Early input')
print('PASS finished speech, reaction feedback and conversation pauses')

from live_ryan import check_bucket
def dip(t,value):
    return (t,t+1,0,f'Sponge wet. Bucket water {value} percent')
def beacon(t,value):
    return (t,t+1,0,f'Wet the sponge. Bucket water {value} percent. 7 o’clock.')
for old,new in [(50,30),(20,11)]:
    start=[beacon(0,old),dip(2,new)]
    rejects(check_bucket,start+[beacon(4,old)],f'expected {new}, heard {old}')
    check_bucket(start+[beacon(4,new),(6,7,0,'Bucket filled'),beacon(8,100)])
print('Bucket reports distinguish stale readings from refills.')
