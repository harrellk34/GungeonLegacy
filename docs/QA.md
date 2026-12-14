# Manual QA (not yet completed for v0.1.0)

Use a clean separate profile with BepInExPack_EtG and the candidate plugin. Back up progression before testing. Set Diagnostics = true under [Testing]. Avoid other progression mods until baseline checks pass.

| Area | Acceptance check | Status |
|---|---|---|
| Build/load | Build succeeds; plugin version correct; no Legacy patch errors | Pending |
| Vendor/HUD | NPC visible and interactable; all tabs usable; Escape releases controls; HUD avoids vanilla overlay | Pending |
| Currency | +1 eligible kill, +3 room, boss reward scales; persists after exit; no duplicates in co-op | Pending |
| Stats | Compare zero/max ranks for damage, firing rate, reload, health, movement, spread, boss damage, shadow shots, enemy money and shop prices | Pending |
| Ammo | Deep Pockets affects clip capacity; reserve refill preserves normal reload | Pending |
| Utility | Healing interval, keys per floor, starter gear, cap bypass | Pending |
| Loot | Verify chest rarity/rainbow conversion with diagnostics; rainbow restrictions respected | Pending |
| Save | Purchases survive quit; quick restart and midrun resume grant rewards correctly; Robot armor correct | Pending |
| Shutdown | Quit/restart without Archivist cleanup exception | Pending |
| Package | Local manager import works with no source/installer needed | Pending |

Save version, character, seed/ordinary mode, installed mods and observed results. Redact personal identifiers from logs before sharing.
