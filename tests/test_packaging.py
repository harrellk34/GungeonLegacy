import hashlib
import importlib.util
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch


ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / 'packaging/package.py'
SPEC = importlib.util.spec_from_file_location('release_package', SCRIPT)
PACKAGE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(PACKAGE)
ORIGINAL_PROTOTYPE = 'refs/tags/v0.1.0'
ARTIFACT = Path('build/GungeonLegacy.dll')
ZIP_DLL = 'plugins/GungeonLegacy.dll'


class PackagingTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.repo = Path(temporary.name)
        PACKAGE.git(self.repo, 'init', '-q')
        files = {
            '.gitignore': '/build/\n/dist/\n',
            'Install.ps1': '# tracked test build script',
            'src/Game/Legacy.cs': '[BepInPlugin(Id, "Gungeon Legacy", "1.0.0")]',
            'LICENSE': 'test license',
            'CHANGELOG.md': '# tracked changelog',
            'packaging/manifest.json': '{"version_number":"1.0.0"}',
            'packaging/README.md': '# tracked readme',
            'packaging/icon.png': 'test fixture',
        }
        for name, content in files.items():
            path = self.repo / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding='utf-8')
        PACKAGE.git(self.repo, 'add', '.')
        PACKAGE.git(self.repo, '-c', 'user.name=Packaging Test', '-c', 'user.email=test@example.invalid',
                    '-c', 'commit.gpgsign=false', 'commit', '-qm', 'Packaging fixture')

    def test_rebuild_from_commit_ignores_existing_same_version_dll(self):
        # Simulate a stale, same-version binary left by an earlier build.
        old = b'MZ prototype 1.0.0'
        candidate = b'MZ candidate 1.0.0'
        stale_path = self.repo / ARTIFACT
        stale_path.parent.mkdir()
        stale_path.write_bytes(old)

        def compile_snapshot(snapshot, game, profile):
            self.assertNotEqual(snapshot, self.repo)
            self.assertFalse((snapshot / ARTIFACT).exists())
            self.assertEqual('# tracked test build script', (snapshot / 'Install.ps1').read_text(encoding='utf-8'))
            output = snapshot / ARTIFACT
            output.parent.mkdir()
            output.write_bytes(candidate)
            (output.parent / 'compile.rsp').write_text('/define:GUNFIG', encoding='utf-8-sig')

        with patch.object(PACKAGE, 'compile_snapshot', side_effect=compile_snapshot) as build:
            output = PACKAGE.build_package(self.repo, self.repo, self.repo)
        build.assert_called_once()
        self.assertEqual('GungeonLegacy-v1.0.0.zip', output.name)
        self.assertEqual(old, stale_path.read_bytes())
        with zipfile.ZipFile(output) as archive:
            self.assertIsNone(archive.testzip())
            self.assertEqual(b'test license', archive.read('LICENSE'))
            self.assertEqual(candidate, archive.read(ZIP_DLL))
            provenance = json.loads(archive.read('BUILDINFO.json'))
            self.assertTrue(provenance['gunfiguration_menu'])
            commit = PACKAGE.git(self.repo, 'rev-parse', 'HEAD').decode('ascii').strip()
            self.assertEqual(commit, provenance['source_commit'])
            self.assertEqual(hashlib.sha256(candidate).hexdigest(), provenance['dll_sha256'])

    def test_no_fallback_to_existing_dll_when_compile_fails(self):
        stale_path = self.repo / ARTIFACT
        stale_path.parent.mkdir()
        stale_path.write_bytes(b'MZ prototype 1.0.0')
        with patch.object(PACKAGE, 'compile_snapshot', side_effect=subprocess.CalledProcessError(1, 'compiler')):
            with self.assertRaises(subprocess.CalledProcessError):
                PACKAGE.build_package(self.repo, self.repo, self.repo)
        self.assertFalse((self.repo / 'dist').exists())

    def test_dirty_sources_cannot_be_packaged(self):
        (self.repo / 'src/Game/Legacy.cs').write_text('local edits', encoding='utf-8')
        with patch.object(PACKAGE, 'compile_snapshot') as build:
            with self.assertRaisesRegex(ValueError, 'Commit the source'):
                PACKAGE.build_package(self.repo, self.repo, self.repo)
            build.assert_not_called()

    def test_old_arbitrary_dll_argument_is_rejected(self):
        result = subprocess.run([
            sys.executable, str(SCRIPT), '--game-folder', '.', '--profile-folder', '.',
            '--dll', str(self.repo / ARTIFACT),
        ], capture_output=True, text=True)
        self.assertEqual(2, result.returncode)
        self.assertIn('unrecognized arguments: --dll', result.stderr)


@unittest.skipUnless(
    os.name == 'nt' and os.environ.get('GUNGEON_LEGACY_GAME_FOLDER') and os.environ.get('GUNGEON_LEGACY_PROFILE_FOLDER'),
    'requires Windows and local game and BepInEx reference paths',
)
class LocalPackagingIntegration(unittest.TestCase):
    def test_real_prototype_dll_is_ignored_and_head_is_rebuilt(self):
        game = Path(os.environ['GUNGEON_LEGACY_GAME_FOLDER']).resolve()
        profile = Path(os.environ['GUNGEON_LEGACY_PROFILE_FOLDER']).resolve()
        with tempfile.TemporaryDirectory(prefix='GungeonLegacy-package-test-') as temporary:
            work = Path(temporary)
            prototype = work / 'prototype'
            PACKAGE.extract_commit(ROOT, ORIGINAL_PROTOTYPE, prototype)
            PACKAGE.compile_snapshot(prototype, game, profile)
            prototype_dll = (prototype / ARTIFACT).read_bytes()

            candidate = work / 'candidate'
            subprocess.run(['git', 'clone', '-q', '--no-hardlinks', '--no-tags', str(ROOT), str(candidate)], check=True)
            stale_path = candidate / ARTIFACT
            stale_path.parent.mkdir()
            shutil.copyfile(prototype / ARTIFACT, stale_path)
            output = PACKAGE.build_package(candidate, game, profile)
            with zipfile.ZipFile(output) as archive:
                self.assertIsNone(archive.testzip())
                packaged_dll = archive.read(ZIP_DLL)
                checked = work / 'GungeonLegacy.dll'
                checked.write_bytes(packaged_dll)
                subprocess.run(['powershell.exe', '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
                                '-File', str(ROOT / 'tests/CheckOptionalReferences.ps1'),
                                '-ProfileFolder', str(profile), '-Plugin', str(checked)], check=True)
                self.assertTrue(prototype_dll.startswith(b'MZ') and packaged_dll.startswith(b'MZ'))
                self.assertIn(b'0.1.0', prototype_dll)
                self.assertIn(json.loads(archive.read('manifest.json'))['version_number'].encode('ascii'), packaged_dll)
                self.assertNotEqual(prototype_dll, packaged_dll)
                self.assertEqual(prototype_dll, stale_path.read_bytes())
                provenance = json.loads(archive.read('BUILDINFO.json'))
                commit = PACKAGE.git(ROOT, 'rev-parse', 'HEAD').decode('ascii').strip()
                self.assertEqual(commit, provenance['source_commit'])
                self.assertEqual(hashlib.sha256(packaged_dll).hexdigest(), provenance['dll_sha256'])
