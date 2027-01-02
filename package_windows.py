"""Bundle the tested artifacts. Run after build.py and windows/build.cmd."""
import hashlib
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import shutil
import argparse

root = Path(__file__).resolve().parent
dist = root / 'dist'
widget = dist / 'TVLink.wgt'
with ZipFile(widget) as w:
    assets = ['config.xml', 'index.html', 'menu.js', 'icon.png']
    if sorted(w.namelist()) != sorted(assets) or any(
        w.read(name) != (root / 'tv' / name).read_bytes() for name in assets
    ):
        raise SystemExit('Rebuild the unsigned widget first')

# Only bundle the reviewed official Windows x64 runtime and its matching license.
node = Path(shutil.which('node.exe') or 'node.exe')
license_file = dist / 'Node-LICENSE.txt'
def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()

if sha(node) != 'ba4e6d110e8c1592a1ecd390f6b05f3da124b13871a5be62b341a07a853c6c32':
    raise SystemExit('Expected Node.js v24.21.0 win-x64 on PATH')
if sha(license_file) != '5888dbb9a1d2b18f2c3e6c5f6af1b39de658372b402a0577b002777f14c62ace':
    raise SystemExit('Expected the original Node.js v24.21.0 LICENSE in dist/Node-LICENSE.txt')

if sha(widget) not in (root / 'windows/Installer.cs').read_text(encoding='utf-8'):
    raise SystemExit('Installer pin does not match widget')
parser = argparse.ArgumentParser()
parser.add_argument('--staged', action='store_true', help='Use dist/TVLinkTray.exe when the installed tray is running')
tray = (dist if parser.parse_args().staged else root / 'windows') / 'TVLinkTray.exe'
files = [widget, node, license_file, root / 'TV-Link-RU.html', tray,
         root / 'windows/tv-link.cjs', root / 'windows/START.txt',
         root / 'README.md', root / 'README_RU.md']
docs = ['menu.png', 'menu-en.png', 'windows.png', 'windows-ru.png', 'architecture.md']
archive = dist / 'TV-Link-Windows-x64.zip'
with ZipFile(archive, 'w', ZIP_DEFLATED) as z:
    for f in files:
        z.write(f, 'TV-Link/' + f.name)
    for name in docs:
        z.write(root / 'docs' / name, 'TV-Link/docs/' + name)
with ZipFile(archive) as z:
    if z.testzip() or z.read('TV-Link/TVLink.wgt') != widget.read_bytes():
        raise SystemExit('Bundle verification failed')
(dist / 'SHA256SUMS.txt').write_text(''.join(
    f'{sha(f)}  {f.name}\n' for f in [widget, archive]), encoding='ascii')
print('Verified', archive.name)
