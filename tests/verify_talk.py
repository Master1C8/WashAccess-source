"""Check the first-visit WASH_TALK trial. Verify the save separately."""
from pathlib import Path
import re, sys

def verify(log, during_wash_only=False):
    failure = re.search(r"Exception:|speech retry|No voice for|\[watchdog\]|\[walk\] stuck", log)
    if failure:
        raise ValueError("Runtime failure " + failure[0])
    offset = 0
    def event(text):
        nonlocal offset
        start = log.find(text, offset)
        if start == -1:
            raise ValueError("Missing or out of order " + text)
        offset = start + len(text)
    def finished(label):
        event("[talk-audio] stop " + label + " after=")
        if float(log[offset:].splitlines()[0]) < 1:
            raise ValueError("Short playback interval for " + label)
    prompt = "[WA] Дракон хочет поговорить."
    event("WalkingToWindow -> WaitingToBeLetIn")
    event("[WA] Дракон у окна хочет поговорить.")
    event("[talk-audio] start window")
    finished("window")
    event("WaitingToBeLetIn -> WaitingOnIntroDialogue")
    event("WalkingToWash -> WaitingOnBeingWashed")
    event(prompt)
    event("[talk] available done=False playing=True")
    event("[talk-audio] start wash")
    event("[talk-audio] interrupted=True")
    event("[talk-audio] stop wash")
    event(prompt)
    event("[talk] available done=False playing=True")
    event("[talk-audio] start wash")
    event("[talk-audio] resumed busy")
    finished("wash")
    event("[talk-audio] idle after=")
    event(" available=True")
    if log.count("[talk-audio] start window")!=1 or log.count("[talk-audio] start wash")!=2:
        raise ValueError("Unexpected repeat count at window or during first wash")
    if during_wash_only:
        print("PARTIAL window and wash interruption passed, completion and save unchecked")
        return
    event("[shift] game DONE")
    event(prompt)
    event("[talk] available done=True playing=True")
    event("[talk-audio] start done")
    finished("done")
    event("WaitingOnBeingWashed -> WaitingOnExitButton")
    print("PASS window, interrupted wash invitation, resumed narration and end-of-wash offer")

if __name__ == "__main__":
    if len(sys.argv)<2 or sys.argv[2:] not in ([],["--during-wash-only"]):
        sys.exit("Usage: verify_talk.py LOG [--during-wash-only]")
    try:
        verify(Path(sys.argv[1]).read_text(),len(sys.argv)==3)
    except ValueError as error:
        sys.exit(str(error))
