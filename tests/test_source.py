import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = (ROOT / "src/Game/Legacy.cs").read_text(encoding="utf-8")
RUN = (ROOT / "src/Game/Legacy.Run.cs").read_text(encoding="utf-8")

class SourceInvariants(unittest.TestCase):
    def test_plugin_metadata(self):
        manifest = json.loads((ROOT / "packaging/manifest.json").read_text(encoding="utf-8"))
        self.assertIn('[BepInPlugin(Id, "Gungeon Legacy", "' + manifest['version_number'] + '")]', SOURCE)
        self.assertIn('"kieran.gungeon.legacy"', SOURCE)

    def test_clip_stat(self):
        self.assertIn('PlayerStats.StatType.AdditionalClipCapacityMultiplier,UpgradeEffects.MagazineCapacity', RUN)

    def test_echo_binding(self):
        self.assertIn('PlayerStats.StatType.ShadowBulletChance,UpgradeEffects.ShadowBulletChance(Rank("projectiles")),true', RUN)

if __name__ == '__main__':
    unittest.main()
