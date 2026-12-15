# Manual QA for v0.1.0

## Phase 5 native interface

Use an isolated Dev wallet and backed-up native slots. Check the DLL against BUILDINFO before launch. Never block a write to real progression.

1. At 1280×720 and 1920×1080, compare the shop frame, book, shard, tabs, rank bars and longest descriptions. Scroll through all nine Combat entries, six Utility entries and three Fortune entries. Check click, wheel, arrows, WASD, controller directions, confirm and cancel.
2. With 100 test shards, 0.5x price and 2x effect, Ballistics should cost 22 for +10% damage. Block the disposable temporary save path and confirm the wallet and rank roll back. Restore writes and check that rapid confirmation spends once. Test capped Locksmith, insufficient funds and a disabled patch group.
3. Check motion and interaction locks, single Escape, repeated openings, character replacement, second-player ownership, level changes, return and shutdown. Force missing UI assets only in an isolated fixture and confirm the fallback shop works.
4. In combat inspect the shard row under keys. Compare Always, Rewards before and after a clear, and Hidden. Check pause, map, Ammonomicon, hidden core UI, cutscenes, death, loading and recovery. Record controller and co-op results separately.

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

Full gameplay cases remain pending. See the startup smoke results below. Use a disposable non-Default profile and a backed-up native save slot. Never overwrite a live profile for fault tests. Record commit, DLL SHA-256, game build, mode, tileset, ranks, player count and before/after values. Compare with [the mode and chest rules](PHASE2.md).

1. **Load and teardown.** Verify BUILDINFO.json against the Git commit and the DLL extracted from the ZIP. Import the ZIP locally. With Diagnostics off, check for errors and no verbose messages. Enable Diagnostics and restart. Check both patch groups installed. In a disposable negative build, deliberately mismatch one hook per group and confirm rollback, clear error and UNAVAILABLE for dependent purchases. Return to the unmodified candidate. Quit from combat and from the open shop. Check for Steam reinitialization, input or cleanup errors.
2. **Fresh starts.** Compare zero and full utility ranks. Start from the Breach, then Quick Restart twice, including after death. Repeat from an elevator shortcut and main-menu quick start. Expect one Fresh per run, starter IDs 15/134/131 in rank order and one shared key increment. Wait 15 seconds, pause and switch rooms. Check no repeat. Return, switch characters and verify no previous modifiers or shop input lock. Check random-gun characters separately.
3. **Floors and modes.** Travel Keep to Oubliette, Gungeon to Abbey and through a shortcut. Confirm one key increment per eligible destination, no starter replay. Rat fights keep stats and earnings without key or chest overrides. Check tutorial, past, end times, Boss Rush and Super Boss Rush have no Legacy effects. Test a seeded run with every rank purchased, including ammo, projectiles, healing and earnings. In Rainbow mode verify ordinary progression with no Legacy chest rolls. Return to normal and verify reattachment.
4. **Native continuation.** Record health, armor, keys, gear and balance immediately before Save and Quit at an elevator. Continue from the menu. Confirm Resume after native restore, departure keys plus one destination grant, unchanged starting equipment and no armor replay. Repeat at half a heart, above vanilla maximum but wounded, with Robot missing armor, and with a dead partner. Revisit an older departure snapshot with later Legacy floor markers. Expect the current Legacy wallet and destination keys once.
5. **Fault recovery.** After loading the disposable profile, temporarily block writes to its progress temporary file. Start a floor and observe one delivery, a save error and no duplicates after two retries. Restore access, wait for a successful save and inspect receipts. With a test double or debugger, fail the second pickup once, then allow it. Verify only the failed part retries, pendingStarter clears and starter matches run. Check a malformed optional mask locks the file without replacing it.
6. **Co-op.** Compare solo and two-player totals with identical ranks and no items. At maximum, expect a single 3x enemy money factor and 0.70 shop factor before native rounding. Test an exempt shop and a vanilla discount. Check both players' combat stats. Split rooms, kill one enemy, clear one room and defeat a single-actor boss. Expect one reward per target at default scale (+1, +3, +35 plus 10 per floor with a minimum floor of one). Repeat with either player ghosted, then revived, while checking ammo and healing. Verify joins and exits do not duplicate subscriptions or consumables.
7. **Chests.** In ordinary reward rooms compare zero, first and max ranks. Record one line per eligible placer, base, requested and final tier. Verify D through A advance by at most one, S stays S, and prefab, loot tier and lock agree. Test D limits, Clover and synergy. Open converted chests and verify native rainbow presentation and multi-drop loot. Check the Keep and a completed Rat-note profile separately. Test incomplete Rat notes outside the Keep, mirrors, mimics, glitches, truth, forced contents, lock overrides and scripted chests. Check direct guns, clear rewards and shrines have no Legacy rolls. Sample enough eligible cases to distinguish chance from a missing hook. Never force a seeded run for probability sampling.

## Phase 3 verification

Local Windows smoke tests used Steam, EtG 2.1.9, BepInExPack_EtG 5.4.2101, MtG API 1.9.3 and Gunfiguration 1.2.0 in a separate GungeonLegacy-Dev profile.

- **Passed startup** for Phase 2 commit 14e3ce8. Verified the original packaged DLL hash, both Harmony owner logs, title menu input and quit. No Legacy registration errors. A native XInputInterface32 warning also occurs in the pre-existing profile logs. Controller QA remains open.
- **Passed menu smoke** during Phase 3 development. Opened the page, inspected the controls, confirmed 1.25x income, checked both stored values and the reopened page, staged defaults and confirmed a return to 1x while keeping test diagnostics enabled.
- **Passed fallback startup** after removing a closure field that caused FullInspector type-load errors. The menu-enabled DLL reached the title screen with both optional plugins absent. A file-only build was also compiled.
- Launch through Steam with the selected profile. Direct executable testing triggered a Steam relaunch with truncated arguments, an InControl initialization error and a UnityPlayer failure in the relaunched process. These did not reproduce on the normal Steam launch.

### Repeating the checks

1. Back up the native save separately. Confirm the non-Default profile, the source commit and DLL hash from BUILDINFO.json and gunfiguration_menu=true. Use one copy of Legacy. Start modded through the manager. Check BepInEx/LogOutput.log for both Installed messages with Diagnostics enabled before startup, the Gunfiguration registration line and no Legacy or FullInspector errors.
2. Open Options > Mod Config > Gungeon Legacy. Try mouse, keyboard and physical controller. Set income to 1.25 and cancel, then repeat and confirm. Reopen after restarting and check both the menu and RewardMultiplier. Test the page-specific Restore defaults button with Cancel and Confirm. Verify no ranks or wallet changes.
3. At 1x compare an unowned Ballistics purchase (45 shards, +5% next rank) with 0.5x cost (22 shards) and 2x effectiveness (+10%). Buy one rank and verify the quote equals the debit. Change cost and verify the previous purchase stays intact.
4. Start a normal run. At 1.25x income expect one shard for an eligible normal kill and four for a room. Compare Rewards, Always and Hidden. Time new notices at one and ten seconds. Toggle diagnostics and check subsequent log lines.
5. Change effectiveness midrun. Check health, armor, keys, ammo, healing and chest chance stay on the original scale across floors and Save and Quit / Continue. Quick Restart and verify the new scale once. Repeat at 0.25x and 5x with Robot and a co-op partner. Use the [effect table](SETTINGS.md) and repeat the Phase 2 mode exclusions.
6. In a disposable BepInEx-only profile load the same DLL. Verify the fallback log line, absence of ReflectionTypeLoadException, CFG-only operation and unchanged progression. Test malformed numeric entries in this profile only.

## Phase 4 Archivist

Windows, Steam EtG 2.1.9, BepInExPack_EtG 5.4.2101, MtG API 1.9.3 and Gunfiguration 1.2.0. Solo, 1280×720, unranked Dev wallet. A local test plugin redirected native saves to a copy, positioned the player, invoked native movement and foyer reload, traced sprites and captured Unity frames. It is excluded from the package.

| Check | Observed during development |
|---|---|
| Location | The main foyer origin was (11, 11). The east rug site (40, 9) placed the vendor at (51.5, 20.5) across launches, Marine to Hunter selection and a foyer reload. The room-relative 5×3 footprint and two alternatives have automated tests. |
| Rendering | Compared with Frifle and the Grey Mauser. The hood sits between their heights. The lit NPC layer gives the teal and parchment a cool blue and lavender cast on the rug. Point sampling at 16 pixels per unit kept the book and quill distinct. Checked foreground and rear overlap. |
| Animation and approach | Observed all eight idle frames at 6 fps and five talk frames at 8 fps, then idle. Separated books from sleeves, padded the atlas and changed to four native outline offsets after spotting an uneven edge. Leaving range returned the hierarchy to 11 sprites including the Archivist. |
| Movement | The Marine crossed both stacks from x=48.8 to 55.1 at y=20.5 with native movement. The stand had zero SpeculativeRigidbody components. |
| Shop and teardown | E opened the shop. Escape initially triggered pause too. Retested after holding the pause guard through the input frame. Input returned with the game unpaused. Reloaded the foyer from the open shop and separately quit with the shop open. No Legacy exception observed. |

Repeat with a second player, physical controller, other mods occupying each site and a funded disposable wallet before release. Compare logs against the control. The native XInput architecture warning, select_idle, unregistered interactable and _StencilVal messages also appeared in the control before these changes.
