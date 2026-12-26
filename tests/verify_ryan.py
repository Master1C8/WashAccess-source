"""Require one new Ryan visit, the original game's save and a stop before the next visit."""
import hashlib
import json
from pathlib import Path
import re
import sys

log = Path(sys.argv[1]).read_text()
def require(ok, message):
    if not ok:
        raise SystemExit(message)

failure = re.search(r"^.*(?:Exception:|\[four\] FAIL|\[watchdog\]|\[WA\] assistance|\[replay\]|Invalid dragon state|FAILED TO SAVE|FILE SAVE FAILED|Exited ->|id level_2 value True|\[campaign\]).*$", log, re.M)
profiles = re.findall(r"^\[WA\] installed (.+)$", log, re.M)
require(len(profiles)==1, "Expected one profile")
profile = Path(profiles[0]).resolve()
base = Path.home() / "Library/Application Support/org.washaccess.test"
require(profile.parent==base.resolve() and re.fullmatch("[a-f0-9]{32}", profile.name), "Unexpected profile")
states = re.findall(r"^Dragon state changed: (\w+) -> (\w+)$",log,re.M)
sequence = "WaitingToAppear WalkingToWindow WaitingToBeLetIn WaitingOnIntroDialogue WalkingToWash WaitingOnBeingWashed WaitingOnExitButton WalkingToExit Exited".split()
require(states==list(zip(sequence,sequence[1:])), "Expected exactly one visit through Exited")
prefix = "[WA] Эф два — узнать, что сейчас происходит. Эф три — узнать, что делать дальше. Эф четыре — выполнить предложенное действие автоматически."
offset = 0
for checkpoint in (
    "[WA] Добро пожаловать в WashAccess.", prefix, "[four] menu protected",
    "focus Menu_SlotsLoad Слот 1. НОВЫЙ", "focus Menu_Main Новая игра",
    "[WA] Дракон у окна хочет поговорить", prefix, "Райан.", "Эф четыре — выполнить.",
    "[four] manual takeover", "[WA] Помогаю. Окно", "Running node Ryan_1_intro",
    prefix, prefix, "[four] choice protected", "[WA] Помогаю. Кнопка ворот",
    "WalkingToWash -> WaitingOnBeingWashed", "[four] hold released", "[WA] Помогаю. Взять: Губка",
    "[WA] Помогаю. Смочить губку", "[WA] Губка намочена", "[WA] Помогаю. Мою участок",
    "[four] washed", "[four] rinsing", "[WA] Помогаю. Взять: Распылитель", "[WA] Помогаю. Смываю пену",
    "[four] game DONE", "Running node Ryan_1_Outro", "WaitingOnBeingWashed -> WaitingOnExitButton",
    "[WA] Помогаю. Кнопка ворот", "WalkingToExit -> Exited", "id level_1_complete value True",
    "[four] saved and stopped levelIndex=1",
):
    offset = log.find(checkpoint,offset)
    require(offset>=0, "Missing ordered checkpoint "+checkpoint)
    offset += len(checkpoint)
require(log.count("[WA] Дракон хочет поговорить.")==2, "Expected one invitation during washing and one at completion")
require(log.count("[WA] Дракон у окна хочет поговорить.")==1,"Expected one window invitation")
require(log.count("[talk] available done=False playing=True")==1 and
        log.count("[talk] available done=True playing=True")==1,"Missing or repeated spatial cue")
require(re.findall(r"^\[four\] voice start (\w+)$",log,re.M)==["window","wash","done"],"Unexpected narrator sequence")
idle = re.findall(r"^\[four\] voice idle (\w+) elapsed=([\d.]+)$",log,re.M)
require([key for key,_ in idle]==["window","wash","done"] and all(float(t)>1 for _,t in idle),"Incomplete narrator playback")
done = re.search(r"^\[four\] game DONE clean=([\d.]+) foam=([\d.]+)$",log,re.M)
require(done and float(done[1])>=.8 and float(done[2])<=.2,"Unexpected wash result")
save, = profile.glob("*/slot1/savegame.dgn")
rows = json.loads(save.read_text())
require([row["levelIndex"] for row in rows if "levelIndex" in row]==[1],"Wrong save index")
require([row["boolValue"] for row in rows if row.get("id")=="level_1_complete"]==[True],"First completion flag missing")
print(done[0])
print("Ryan only, verified slot SHA-256",hashlib.sha256(save.read_bytes()).hexdigest())
require(not failure, failure[0] if failure else "")
print("PASS including diagnostic guard")
