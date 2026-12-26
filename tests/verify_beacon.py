"""Check fresh R/O announcements from the isolated first-shift bucket walk."""
from pathlib import Path
import re
import sys

def check(log):
    if re.search(r'Exception:|\[watchdog\]|\[beacon\] FAIL|\[walk\] stuck|id level_2 value True',log):
        raise ValueError("Unsuccessful first-shift walk")
    profiles=re.findall(r'^\[WA\] installed (.+)$',log,re.M)
    root=(Path.home()/'Library/Application Support/org.washaccess.test').resolve()
    if len(profiles)!=1 or Path(profiles[0]).resolve().parent!=root or not re.fullmatch('[0-9a-f]{32}',Path(profiles[0]).name):
        raise ValueError("Expected one isolated test profile")
    if '[bucket] sponge full' not in log:
        raise ValueError("Incomplete bucket walk")
    chunks=re.split(r'^\[beacon\] (.+)$',log,flags=re.M)
    pairs=list(zip(chunks[1::2],chunks[2::2]))
    expected=['after real dip 90','before Смочить губку. В ведре 50 процентов воды','R 30','O 30',
              'before Смочить губку. В ведре 20 процентов воды','R 11','O 11','R 0','O 0','R 100','O 100']
    if [label for label,_ in pairs[:len(expected)]]!=expected:
        raise ValueError("Missing state transition or input")
    for label,chunk in pairs[:len(expected)]:
        if label.startswith('before'):continue
        amount=int(label.split()[-1])
        name=(f'Смочить губку. В ведре {amount} процентов воды' if amount
              else 'Ведро пустое. Верните губку и наполните ведро под краном')
        prefix=r'Курс \d+\. Наклон -?\d+\. ' if label.startswith('O ') else ''
        # A nearby target reading or action confirmation has no direction.
        readings=re.findall(r'^\[WA\] '+prefix+r'((?:Смочить губку|Ведро пустое).+)\. На \d+\. Расстояние ',chunk,re.M)
        if readings!=[name]:raise ValueError(f'{label}: expected {name}, got {readings}')
    for probe in ('light fixture on/off/disabled/on','removed component cannot become a head target'):
        if '[beacon] '+probe not in log:raise ValueError('Missing '+probe)
    groups=re.findall(r'^\[beacon\] (Interactable\w+) active=(\d+)/(\d+)$',log,re.M)
    required={'Interactable'+x for x in ('ToolEquip','WetSponge','DragonWindow','Jukebox','Phone',
                                         'Crate','DragonTalk','WaterSource','DismissButton')}
    if not required.issubset({name for name,_,_ in groups}) or '[beacon] head' not in log:
        raise ValueError("Incomplete scene inventory or head target")
    print('PASS real dip, retained R and O at 30%, 11%, empty and full, light fixture, head,',
          sum(int(n) for _,_,n in groups),'components in',len(groups),'classes')

if __name__=='__main__':
    check(Path(sys.argv[1]).read_text())
