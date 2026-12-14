# Manual QA (not yet completed for v0.1.0)

Use a clean separate profile with BepInExPack_EtG and the candidate plugin. Back up progression before testing. Set Diagnostics = true under [Testing]. Avoid other progression mods until baseline checks pass.

| Area | Acceptance check | Status |
|---|---|---|
| Build/load | Build succeeds; plugin version correct; no Legacy patch errors | Pending |
| Vendor/HUD | NPC visible and interactable; all tabs usable; Escape releases controls; HUD avoids vanilla overlay | Pending |
| Currency | +1 eligible kill, +3 room, boss reward scales; persists after exit; no duplicates in co-op | Pending |
| Stats | Compare zero/max ranks for damage, firing rate, reload, health, movement, spread, boss damage, enemy money and shop prices. For Echo Rounds, check the native stat at ranks 0, 1 and 5, then sample extra shots with an ordinary weapon | Pending |
| Ammo | Deep Pockets affects clip capacity; reserve refill preserves normal reload | Pending |
| Utility | Healing interval, keys per floor, starter gear, cap bypass | Pending |
| Loot | Verify chest rarity/rainbow conversion with diagnostics; rainbow restrictions respected | Pending |
| Save | Purchases survive quit. Check quick restart, shortcuts, failed floor-grant writes, and a native snapshot older than the Legacy save. Verify damaged Vitality resumes and Robot armor | Pending |
| Shutdown | Quit/restart without Archivist cleanup exception | Pending |
| Package | Check `BUILDINFO.json` against the tested commit and DLL. Import the ZIP into a clean manager profile and launch with BepInExPack_EtG | Pending |

Save version, character, seed/ordinary mode, installed mods and observed results. Redact personal identifiers from logs before sharing.
