"""Package an explicitly supplied, locally compiled plugin; does not build or publish."""
import argparse
import json
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--dll', type=Path, required=True)
args = parser.parse_args()
manifest = json.loads((root / 'packaging/manifest.json').read_text(encoding='utf-8'))
version = manifest['version_number']
source = (root / 'GungeonLegacy.cs').read_text(encoding='utf-8')
if '[BepInPlugin(Id, "Gungeon Legacy", "' + version + '")]' not in source:
    parser.error('Manifest/source version mismatch')
if args.dll.name != 'GungeonLegacy.dll' or not args.dll.is_file():
    parser.error('Supply the compiled GungeonLegacy.dll')
blob = args.dll.read_bytes()
# Sanity check only; not an assembly metadata parser or proof of a matching build.
if not blob.startswith(b'MZ') or version.encode('ascii') not in blob:
    parser.error('DLL does not appear to match package version; rebuild first')
output = root / 'dist' / f'GungeonLegacy-v{version}.zip'
output.parent.mkdir(exist_ok=True)
with zipfile.ZipFile(output, 'w', zipfile.ZIP_DEFLATED) as archive:
    for name in ('manifest.json', 'README.md', 'icon.png'):
        archive.write(root / 'packaging' / name, name)
    archive.write(root / 'CHANGELOG.md', 'CHANGELOG.md')
    archive.writestr('plugins/GungeonLegacy.dll', blob)
print(output)
