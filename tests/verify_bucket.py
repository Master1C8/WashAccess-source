import re, sys
from pathlib import Path
log=Path(sys.argv[1]).read_text()
if re.search(r'Exception:|surface unavailable|\[walk\] stuck',log):
    raise SystemExit("Ошибка Unity или остановка движения")
places=set(re.findall(r"^\[bucket\] heard (.+)$",log,re.M))
if len(places)!=5:
    raise SystemExit(f"Найдено мест: {len(places)} из 5")
query = log.partition("[bucket] query while holding R")[2].partition("[WA] Ведро поставлено под краном")[0]
if not re.search(r"^\[bucket\] dispatch R\+Q\n\[WA\] Поставить ведро под краном\. В прицеле\. Нажмите E$", query, re.M):
    raise SystemExit("Missing aim response while scanning")
offset=0
for text in ("[WA] Ведро у головы, со стороны крана. В ведре 50 процентов воды",
             "[WA] Ведро в руках. В ведре 50 процентов воды",
             "[bucket] ready под краном", "[WA] Ведро поставлено под краном",
             "[WA] Ведро наполнено", "[WA] Ведро в руках. В ведре 100 процентов воды",
             "[bucket] ready у головы", "[WA] Ведро поставлено у головы",
             "[WA] Губка намочена. В ведре 90 процентов воды", "[bucket] sponge full"):
    offset=log.find(text,offset)
    if offset<0: raise SystemExit("Не подтверждено: "+text)
    offset+=len(text)
print("Проверено: 5 мест, кран, перенос и смачивание губки")
