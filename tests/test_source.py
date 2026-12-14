import json
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = (ROOT / "GungeonLegacy.cs").read_text(encoding="utf-8")
PATTERN = re.compile(r'new Upgrade\("([^"]+)","[^"]+","[^"]+",(\d+),(\d+),([\d.]+),')

class SourceInvariants(unittest.TestCase):
    def test_upgrade_definitions(self):
        upgrades = PATTERN.findall(SOURCE)
        self.assertEqual(len(upgrades), 18)
        self.assertEqual(len({row[0] for row in upgrades}), 18)
        self.assertEqual(sum(int(row[1]) for row in upgrades), 207)
        cost = sum(math.ceil(int(base)*float(growth)**rank/5)*5
                   for _, cap, base, growth in upgrades for rank in range(int(cap)))
        self.assertEqual(cost, 130570)

    def test_plugin_metadata(self):
        manifest = json.loads((ROOT / "packaging/manifest.json").read_text(encoding="utf-8"))
        self.assertIn('[BepInPlugin(Id, "Gungeon Legacy", "' + manifest['version_number'] + '")]', SOURCE)
        self.assertIn('"kieran.gungeon.legacy"', SOURCE)

    def test_clip_stat(self):
        self.assertIn('AdditionalClipCapacityMultiplier', SOURCE)

if __name__ == '__main__':
    unittest.main()
