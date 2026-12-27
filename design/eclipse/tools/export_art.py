"""Export the original companion reference art bundled in the approved HTML, without executing it."""
import base64,json,re
from pathlib import Path
root=Path(__file__).resolve().parents[1]
page=(root/'design/Breakwater_Eclipse.html').read_text(encoding='utf-8')
src=next(i for i in page.splitlines() if i.startswith('const data='))
data,unused=json.JSONDecoder().raw_decode(src.split('=',1)[1].replace("boat:'",'"boat":"',1).replace("',\"day\"",'",\"day\"',1).replace(',icons:[',',"icons":[',1).rstrip(';'))
dest=root/'exported-reference'
dest.mkdir(exist_ok=False)
for name in ['day','night','volt','town','boat']:
    prefix,enc=data[name].split(',',1)
    if prefix!='data:image/png;base64':raise ValueError(name)
    raw=base64.b64decode(enc,validate=True)
    if raw[:8]!=bytes.fromhex('89504e470d0a1a0a'):raise ValueError(name)
    (dest/(name+'.png')).write_bytes(raw)
(dest/'volt-atlas.json').write_text(json.dumps(data['atlas'],ensure_ascii=False,indent=2),encoding='utf-8')
print('Wrote five reference PNGs and sprite atlas to',dest)
