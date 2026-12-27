"""Check an extracted handoff without running the preview or touching the OS."""
from pathlib import Path
import csv,hashlib,json,re,sys
root=Path(__file__).resolve().parents[1]
def require(c,msg):
    if not c:raise SystemExit('FAIL '+msg)
manifest=(root/'SHA256SUMS.txt').read_text('utf-8').splitlines()
for row in manifest:
    digest,rel=row.split('  ',1)
    f=(root/rel).resolve()
    require(root in f.parents and f.is_file(),rel)
    require(hashlib.sha256(f.read_bytes()).hexdigest()==digest,rel)
for folder in ['reference','tests','fixtures']:
    for f in (root/folder).rglob('*.json'):json.loads(f.read_text(encoding='utf-8'))
cases=list(csv.DictReader((root/'tests/acceptance.csv').read_text('utf-8-sig').splitlines()))
ids={c['ID'] for c in cases}
require(len(ids)==len(cases)==58,'checklist IDs')
events=json.loads((root/'tests/replay.json').read_text(encoding='utf-8'))['cases']
require(len(events)==12 and all(t['id'] in ids for t in events),'case links')
require(len(list((root/'design/states').glob('*.jpg')))==32,'state count')
for i in range(72):
    raw=(root/'fixtures/TideOne'/('%02d.webp'%i)).read_bytes()
    require(raw[:4]==b'RIFF' and raw[8:12]==b'WEBP',str(i))
for link in re.findall(r'(?:href|src)="([^"#]+)"',(root/'INDEX.html').read_text(encoding='utf-8')):
    require((root/link).is_file(),link)
print('OK',len(manifest),'verified files, 32 views, 72 demo frames, 58 checks, 12 replay cases. No Windows tests run.')
