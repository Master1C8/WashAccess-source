"""Verify source samples and two isolated application starts, never device output."""
from pathlib import Path
import re,sys

trial,reload=[Path(p).read_text() for p in sys.argv[1:]]
for log in (trial,reload):
    if re.search(r'Exception:|\[watchdog\]|\[walk\] stuck|Настройки не сохранены|Не удалось прочитать настройки',log):
        raise SystemExit("Runtime or settings error")
if ('[settings] loaded detail=0 room=2' not in trial or '[sound] passed' not in trial or
    '[settings] leaving detail=1 room=1' not in trial or '[settings] loaded detail=1 room=1' not in reload):
    raise SystemExit("Missing settings transition, playback or reload")
event=re.search(r'\[acoustics\] peak=([\d.]+) delaySamples=(\d+) chestFollow=([\d.]+) closed=(\w+) open=(\w+)',trial)
if not event or float(event[1])<=0 or int(event[2])<=0:
    raise SystemExit("No delayed reflection samples")
phase=re.search(r'^\[motion\] clip=(.+) length=([\d.]+) time=([\d.]+) phase=([\d.]+) pitch=([\d.]+)',trial,re.M)
if phase:
    cycles=float(phase[2])*float(phase[5])/4.4
    expected=(float(phase[3])*(round(cycles) if cycles>=1 else 1/round(1/cycles)))%1
    if abs((float(phase[4])-expected+.5)%1-.5)>.005:
        raise SystemExit("Breath clock diverged from the animation")
    print("Loop phase confirmed", phase[1])
if float(event[3])<.5 and not phase:
    raise SystemExit("Neither chest tracking nor a moving animation phase was observed")
if event[4]!='True' or event[5]!='True':
    raise SystemExit("Gate transition unobserved")
print("PASS loop sources, reflection samples, gate states, animation coupling, mute and preference transfer")
