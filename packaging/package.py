"""Build and package the current Git commit locally on Windows."""
import argparse
import hashlib
import io
import json
import subprocess
import tempfile
import zipfile
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


def git(root, *args):
    return subprocess.check_output(['git', '-C', str(root), *args])


def extract_commit(root, commit, destination):
    archive = git(root, 'archive', '--format=zip', commit)
    with zipfile.ZipFile(io.BytesIO(archive)) as snapshot:
        snapshot.extractall(destination)


def compile_snapshot(snapshot, game_folder, profile_folder):
    subprocess.run([
        'powershell.exe', '-NoLogo', '-NoProfile', '-NonInteractive',
        '-ExecutionPolicy', 'Bypass', '-File', str(snapshot / 'Install.ps1'),
        '-GameFolder', str(game_folder), '-ProfileFolder', str(profile_folder), '-BuildOnly',
    ], cwd=snapshot, check=True)


def build_package(root, game_folder, profile_folder):
    if git(root, 'status', '--porcelain'):
        raise ValueError('Commit the source and packaging changes before building a release package.')
    commit = git(root, 'rev-parse', '--verify', 'HEAD').decode('ascii').strip()

    with tempfile.TemporaryDirectory(prefix='GungeonLegacy-package-') as temporary:
        snapshot = Path(temporary)
        extract_commit(root, commit, snapshot)
        assets = snapshot / 'packaging'
        manifest = json.loads((assets / 'manifest.json').read_text(encoding='utf-8'))
        version = manifest['version_number']
        source = (snapshot / 'src/Game/Legacy.cs').read_text(encoding='utf-8')
        if f'[BepInPlugin(Id, "Gungeon Legacy", "{version}")]' not in source:
            raise ValueError('Manifest and plugin source versions differ.')

        compile_snapshot(snapshot, game_folder.resolve(), profile_folder.resolve())
        dll = (snapshot / 'build/GungeonLegacy.dll').read_bytes()
        response = snapshot / 'build/compile.rsp'
        menu = response.exists() and '/define:GUNFIG' in response.read_text(encoding='utf-8-sig').splitlines()
        build_info = {
            'gunfiguration_menu': menu,
            'source_commit': commit,
            'dll_sha256': hashlib.sha256(dll).hexdigest(),
        }

        output = root / 'dist' / f'GungeonLegacy-v{version}.zip'
        output.parent.mkdir(exist_ok=True)
        # Keep the previous successful ZIP intact if writing its replacement fails.
        with tempfile.NamedTemporaryFile(dir=output.parent, delete=False) as pending:
            pending_path = Path(pending.name)
        try:
            with zipfile.ZipFile(pending_path, 'w', zipfile.ZIP_DEFLATED) as archive:
                for name in ('manifest.json', 'README.md', 'icon.png'):
                    archive.write(assets / name, name)
                for name in ('CHANGELOG.md', 'LICENSE'):
                    archive.write(snapshot / name, name)
                archive.writestr('BUILDINFO.json', json.dumps(build_info, indent=2) + '\n')
                archive.writestr('plugins/GungeonLegacy.dll', dll)
            pending_path.replace(output)
        finally:
            pending_path.unlink(missing_ok=True)
        return output


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--game-folder', type=Path, required=True)
    parser.add_argument('--profile-folder', type=Path, required=True)
    args = parser.parse_args()
    try:
        print(build_package(ROOT, args.game_folder, args.profile_folder))
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        parser.exit(1, f'{error}\n')


if __name__ == '__main__':
    main()
