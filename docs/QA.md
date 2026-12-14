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

## Phase 2 candidate matrix

All cases below are **pending**. Use a disposable non-Default profile and a backed-up native save slot. Never overwrite a live profile for fault tests. Record commit, DLL SHA-256, game build, mode, tileset, ranks, player count and before/after values. Compare with [the mode and chest rules](PHASE2.md).

1. **Load and teardown.** Verify BUILDINFO.json against the Git commit and the DLL extracted from the ZIP. Import the ZIP locally. With Diagnostics off, check for errors and no verbose messages. Enable Diagnostics and restart. Check both patch groups installed. In a disposable negative build, deliberately mismatch one hook per group and confirm rollback, clear error and UNAVAILABLE for dependent purchases. Return to the unmodified candidate. Quit from combat and from the open shop. Check for Steam reinitialization, input or cleanup errors.
2. **Fresh starts.** Compare zero and full utility ranks. Start from the Breach, then Quick Restart twice, including after death. Repeat from an elevator shortcut and main-menu quick start. Expect one Fresh per run, starter IDs 15/134/131 in rank order and one shared key increment. Wait 15 seconds, pause and switch rooms. Check no repeat. Return, switch characters and verify no previous modifiers or shop input lock. Check random-gun characters separately.
3. **Floors and modes.** Travel Keep to Oubliette, Gungeon to Abbey and through a shortcut. Confirm one key increment per eligible destination, no starter replay. Rat fights keep stats and earnings without key or chest overrides. Check tutorial, past, end times, Boss Rush and Super Boss Rush have no Legacy effects. Test a seeded run with every rank purchased, including ammo, projectiles, healing and earnings. In Rainbow mode verify ordinary progression with no Legacy chest rolls. Return to normal and verify reattachment.
4. **Native continuation.** Record health, armor, keys, gear and balance immediately before Save and Quit at an elevator. Continue from the menu. Confirm Resume after native restore, departure keys plus one destination grant, unchanged starting equipment and no armor replay. Repeat at half a heart, above vanilla maximum but wounded, with Robot missing armor, and with a dead partner. Revisit an older departure snapshot with later Legacy floor markers. Expect the current Legacy wallet and destination keys once.
5. **Fault recovery.** After loading the disposable profile, temporarily block writes to its progress temporary file. Start a floor and observe one delivery, a save error and no duplicates after two retries. Restore access, wait for a successful save and inspect receipts. With a test double or debugger, fail the second pickup once, then allow it. Verify only the failed part retries, pendingStarter clears and starter matches run. Check a malformed optional mask locks the file without replacing it.
6. **Co-op.** Compare solo and two-player totals with identical ranks and no items. At maximum, expect a single 3x enemy money factor and 0.70 shop factor before native rounding. Test an exempt shop and a vanilla discount. Check both players' combat stats. Split rooms, kill one enemy, clear one room and defeat a single-actor boss. Expect one reward per target at default scale (+1, +3, +35 plus 10 per floor with a minimum floor of one). Repeat with either player ghosted, then revived, while checking ammo and healing. Verify joins and exits do not duplicate subscriptions or consumables.
7. **Chests.** In ordinary reward rooms compare zero, first and max ranks. Record one line per eligible placer, base, requested and final tier. Verify D through A advance by at most one, S stays S, and prefab, loot tier and lock agree. Test D limits, Clover and synergy. Open converted chests and verify native rainbow presentation and multi-drop loot. Check the Keep and a completed Rat-note profile separately. Test incomplete Rat notes outside the Keep, mirrors, mimics, glitches, truth, forced contents, lock overrides and scripted chests. Check direct guns, clear rewards and shrines have no Legacy rolls. Sample enough eligible cases to distinguish chance from a missing hook. Never force a seeded run for probability sampling.
