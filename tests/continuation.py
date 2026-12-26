"""Identify an existing campaign slot. The test build copies it to a fresh profile."""
from pathlib import Path
import hashlib
import json
import re
import sys

log = Path(sys.argv[1]).read_text()
profiles = re.findall(r"^\[WA\] installed (.+)$", log, re.M)
if len(profiles) != 1:
    sys.exit("Expected one previous test profile")
base = (Path.home() / "Library/Application Support/org.washaccess.test").resolve()
profile = Path(profiles[0])
if profile.resolve() != profile or profile.parent != base or not re.fullmatch("[0-9a-f]{32}",profile.name):
    sys.exit("Only an isolated test slot can be copied")
save = profile / "defaultUser/slot1/savegame.dgn"
if save.resolve() != save:
    sys.exit("Unexpected slot link")
data = save.read_bytes()
indices = [x["levelIndex"] for x in json.loads(data) if "levelIndex" in x]
records = re.findall(r"^\[campaign\] saved levelIndex=(\d+)$", log, re.M)
if len(indices)!=1 or not 0 < indices[0] < 15 or not records or str(indices[0])!=records[-1]:
    sys.exit("Save does not match the latest recorded transition")
(Path(sys.argv[2])/"source.sha256").write_text(f"{hashlib.sha256(data).hexdigest()}  {save}\n")
print(profile.name, indices[0])
