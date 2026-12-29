"""Bundle the local Eclipse art and turntable in a single offline HTML file."""
import base64
import json
from pathlib import Path
import re
import sys
from zipfile import ZipFile

here = Path(__file__).resolve().parent
root = here.parents[1]
source = Path(sys.argv[1]) if len(sys.argv)>1 else Path.home() / 'Downloads/Breakwater_Codex_11.0.3.zip'
with ZipFile(source) as pack:
    def preview(path):
        return pack.read('Breakwater_Codex/previews/' + path).decode()
    original = preview('Eclipse/design/Breakwater_V11.html')
    comparison = preview('Breakwater_Dock_Comparison.html')

def images(html):
    return re.findall(r'data:image/(?:png|webp);base64,[A-Za-z0-9+/=]+', html)

pics = images(original)
assert len(pics)==85 and all('image/webp' in src for src in pics[13:])
assets = dict(day=pics[1],night=pics[2],volt=pics[3],town=pics[4],
              icons=pics[5:13]+[pics[0],images(comparison)[-1]],frames=pics[13:],
              animations=json.loads((root/'design/legacy/assets/Atlas.json').read_text())['animations'])
# Reuse the owner's procedural Northern Sound wallpaper and record covers.
wall = original[original.index('function wallpaper(){'):original.index('function lens(){')]
# Keep the eclipse clear of the expanded panel at common desktop widths.
wall = wall.replace('X>Y?.74:.654', 'X>Y?Math.min(.90,Math.max(.74,.5+(390/w))):.654')
art = original[original.index('const tones='):original.index('const artworks=tones.map((a,i)=>art(i))')]
html = (here/'preview.html.in').read_text(encoding='utf-8')
html = html.replace('/*ART*/',wall+'\n'+art).replace('/*ASSETS*/',json.dumps(assets,separators=(',',':')))
out = root/'dist'/'Breakwater-Eclipse-Preview.html'
out.parent.mkdir(exist_ok=True)
out.write_text(html,encoding='utf-8')
print(out, out.stat().st_size)
