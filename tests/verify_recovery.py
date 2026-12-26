"""Validate the injected faults and real follow-up observations in a test log."""
from pathlib import Path
import re
import sys

log = Path(sys.argv[1]).read_text()
if re.search(r'Exception:|No voice for|speech failed',log):
    raise SystemExit("Unexpected runtime error")
for events in (
    ("[WA] radar retry scheduled injected readback error",
     "[recovery] pixels=False target=False reading=False mapped=False",
     "[WA] radar recovered", "[WA] mask initial="),
    ("[WA] speech retry scheduled injected voice failure",
     "[WA] speech recovered",
     *[f"[cast] role={r} busy={busy}" for r in (1,2,3) for busy in ("True","False")],
     "[cast] dialogue closed"),
):
    offset = 0
    for event in events:
        offset = log.find(event, offset)
        if offset < 0:
            raise SystemExit("Missing or out of order " + event)
        offset += len(event)
if log.count("retry scheduled") != 2:
    raise SystemExit("Unexpected extra failures")
print("PASS mask invalidation, renewed readback, voice retry, cast, dialogue exit")
