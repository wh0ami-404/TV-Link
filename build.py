"""Build the unsigned widget from an explicit list of public assets."""
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
from xml.etree import ElementTree

root = Path(__file__).resolve().parent
assets = root / 'tv'
ElementTree.parse(assets / 'config.xml')
out = root / 'dist' / 'TVLink.wgt'
out.parent.mkdir(exist_ok=True)
with ZipFile(out, 'w', ZIP_DEFLATED) as widget:
    for name in ('config.xml', 'index.html', 'menu.js', 'icon.png'):
        entry = ZipInfo(name)
        entry.compress_type = ZIP_DEFLATED
        entry.create_system = 0
        widget.writestr(entry, (assets / name).read_bytes())
print(out)
