"""Verify a visit using Unity events and the game's own isolated save."""
import json
import re
import sys
from pathlib import Path

log = Path(sys.argv[1]).read_text()
base = Path.home() / "Library/Application Support/org.washaccess.test"
profiles = re.findall(r"^\[WA\] installed (.+)$", log, re.M)
if len(profiles) != 1:
    sys.exit("Expected one test profile in the log")
profile = Path(profiles[0]).resolve()
if profile.parent != base.resolve() or not re.fullmatch("[0-9a-f]{32}", profile.name):
    sys.exit("Unexpected test profile")
failure = re.search(r"^.*(?:Exception:|surface unavailable|radar retry scheduled|\[clock\] stalled|\[watchdog\]|\[walk\] stuck|Invalid dragon state transition:|\[campaign\] unexpected).*$", log, re.M)
if failure:
    sys.exit("Unexpected failure in Unity log: " + failure[0])
campaign = "--campaign" in sys.argv
ending = "--ending" in sys.argv
mount = "--mount" in sys.argv[2:]
picnic = "--picnic" in sys.argv[2:]
index = int(sys.argv[sys.argv.index("--index")+1]) if "--index" in sys.argv else 0
items = {1:(6,"Палка снята"),4:(5,"Повязка наложена"),5:(2,"Ботинок снят")}
def check_food(visit_log):
    for food,node in (("яйцо","egg"),("арбуз","melon"),("виноград","grapes"),("мясо","ham")):
        if not re.search(rf"\[WA\] Дракон глотает {food}\n(?:(?!\[WA\] Дракон глотает).)*Running node Ryan_{node}_dialog",visit_log,re.S):
            sys.exit("Missing food confirmation: "+food)
picnic_checks = (
    "WalkingToWash -> WaitingOnBeingWashed",
    "id PicnicPlaced value True",
    "WaitingOnBeingWashed -> WaitingOnExitButton",
    "[picnic] finished",
    "WaitingOnExitButton -> WalkingToExit",
    "WalkingToExit -> Exited",
    "id PicnicCompleted value True",
)
mount_checks = (
    "id BuiltMount value True",
    "id HasMountFrame value True",
    "id PlacedMount value True",
    "WalkingToWash -> WaitingOnBeingWashed",
    "id PlacedMountForUse value True",
    "[WA] Дракон использует станок",
    "id DragonOnaholeSexCompleted value True",
    "[WA] Использование станка завершено",
    "[mount] finished",
    "[WA] Следующее задание",
    "id DragonFinishedFromHandJob value True",
    "WaitingOnBeingWashed -> WaitingOnExitButton",
    "WaitingOnExitButton -> WalkingToExit",
    "WalkingToExit -> Exited",
    "Exited -> WaitingToAppear",
)

def visit(i):
    if i == 7:
        checks, tag = mount_checks, "mount"
    elif i == 9:
        checks, tag = picnic_checks, "picnic"
    else:
        tag = "shift"
        item_checks = ()
        if i in items:
            count, message = items[i]
            item_checks = (f"[WA] {message}",)*count + (f"[item] finished {count} ",)
        checks = (
            "WaitingToBeLetIn -> WaitingOnIntroDialogue",
            "WaitingOnIntroDialogue -> WalkingToWash",
            "WalkingToWash -> WaitingOnBeingWashed",
            *item_checks,
            "[WA] Губка намочена",
            "[shift] rinsing",
            "[WA] Распылитель",
            "[shift] game DONE",
            "WaitingOnBeingWashed -> WaitingOnExitButton",
            "WaitingOnExitButton -> WalkingToExit",
            "WalkingToExit -> Exited",
            *(() if i >= 10 else ("Exited -> WaitingToAppear",)),
        )
    yield from checks
    yield f"[campaign] exited index={i}\n" if campaign else f"[{tag}] visitor exited"
    if campaign:
        yield f"[campaign] saved levelIndex={i+1}\n"
    if i == 14:
        yield "[scene] EndScene"
        yield "[campaign] credits"

index = 9 if picnic else 7 if mount else index
resume = "--resume" in sys.argv
first = 0
if resume:
    if not campaign or ending:
        sys.exit("A continuation requires campaign mode")
    match = re.search(r"^\[replay\] visit index=(\d+)$",log,re.M)
    source = re.search(r"^\[replay\] source ([0-9a-f]{32})$",log,re.M)
    if not match or not source or source[1]==profile.name:
        sys.exit("Expected a separate test save")
    first = int(match[1])
    initial = json.loads((base/source[1]/"defaultUser/slot1/savegame.dgn").read_text())
    if not 0 < first < 15 or [x["levelIndex"] for x in initial if "levelIndex" in x]!=[first]:
        sys.exit("Source save index mismatch")
elif campaign and "[replay]" in log:
    sys.exit("A copied profile cannot establish an uninterrupted campaign")
one_visit = "--one-visit" in sys.argv
if one_visit and (not resume or first>=14):
    sys.exit("A single resumed visit needs a nonfinal copied slot")
indices = [first] if one_visit else range(first,15) if campaign else [] if ending else [index]
offset = 0
for i in indices:
    start = offset
    end = log.find("[campaign] exited index=", start) if campaign else -1
    for checkpoint in visit(i):
        if checkpoint.startswith("[campaign] exited"):
            end = -1
        offset = log.find(checkpoint, offset, end if end >= 0 else len(log))
        if offset < 0:
            sys.exit(f"Shift {i+1}: missing checkpoint: {checkpoint.strip()}")
        offset += len(checkpoint)
    if campaign and i not in (7,9):
        wash = log[start:offset].partition("[shift] rinsing")[0]
        if f"[shift] start index={i} water=1.000 " not in wash:
            sys.exit(f"Shift {i+1}: missing full sponge at wash start")
    if i == 9:
        check_food(log[start:offset])
    if i == 7:
        before = log[start:offset].split("id DragonFinishedFromHandJob value True")[0]
        if "Мастурбация. Прогресс 100 процентов" in before:
            sys.exit("Premature completion reported")
if ending:
    source = re.search(r"^\[replay\] source ([0-9a-f]{32})$",log,re.M)
    if not source or source[1] == profile.name:
        sys.exit("Missing separate replay source")
    original, = (base/source[1]).glob("*/slot1/savegame.dgn")
    original_data = json.loads(original.read_text())
    if not any(row.get("levelIndex")==15 for row in original_data) or any(
            row.get("id")=="finished_watching_alexander_sex_scene" and row.get("boolValue") for row in original_data):
        sys.exit("Expected a save after the last wash and before the ending")
    for checkpoint in ("[scene] PlayGame", "[scene] SexScene2", "[WA] Сюжетная сцена. Александр.",
                       "Running node Alexander_SexScene", "Ответ 2 из 2.", "id finished_watching_alexander_sex_scene value True",
                       "[scene] EndScene", "[WA] Титры.", "[campaign] credits"):
        offset = log.find(checkpoint,offset)
        if offset < 0:
            sys.exit("Ending: missing checkpoint: "+checkpoint)
        offset += len(checkpoint)
save, = profile.glob("*/slot1/savegame.dgn")
data = json.loads(save.read_text())
level = first+1 if one_visit else 15 if campaign or ending else index+1
if not any(entry.get("levelIndex") == level for entry in data):
    sys.exit("Shift not saved")
if one_visit:
    if [e.get("levelIndex") for e in data if "levelIndex" in e]!=[first+1]:
        sys.exit("Unexpected destination slot")
    print(f"OK: one copied visit {first+1}, exit and save. No continuous campaign result.")
    sys.exit(0)
if campaign or ending:
    if not any(row.get("id")=="finished_watching_alexander_sex_scene" and row.get("boolValue") for row in data):
        sys.exit("Ending not saved")
    if campaign:
        print(f"OK: copied save, visits {first+1} to 15 and credits" if resume else "OK: 15 ordered visits, final save and credits in one profile")
        sys.exit(0)
    print("OK: copied save, final dialogue and credits, levelIndex=15")
    sys.exit(0)
if not campaign and index not in (7,9):
    print(re.search(r"^\[shift\] game DONE.*$", log, re.M)[0])
print(f"OK: visitor left, levelIndex={level}")
