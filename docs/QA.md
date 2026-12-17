# Release testing for 1.0.0

Run the [automated checks and clean build](BUILD.md) first. Test the exact ZIP intended for distribution. Record the commit, DLL hash, game version, profile dependencies, character, mode and results. Treat earlier observations as background only.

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

Redact personal identifiers from logs before sharing.

## Archivist and interface

Test with BepInEx alone and again with Mod the Gungeon API and Reskin Switcher with a pending sprite replacement. Check the animated Archivist, book stand, outline and greeting against the [screenshots](../README.md). Look for fallback art and sprite collection errors. Walk through the props, switch characters, reload the Breach and check alternate placement with the east rug blocked.

Use an isolated Dev wallet and backed-up native slots. Check the DLL against BUILDINFO before launch. Never block a write to real progression.

1. At 1280×720 and 1920×1080, compare the shop frame, book, shard, tabs, rank bars and longest descriptions. Scroll through all nine Combat entries, six Utility entries and three Fortune entries. Check click, wheel, arrows, WASD, controller directions, confirm and cancel.
2. With 100 test shards, 0.5x price and 2x effect, Ballistics should cost 22 for +10% damage. Block the disposable temporary save path and confirm the wallet and rank roll back. Restore writes and check that rapid confirmation spends once. Test capped Locksmith, insufficient funds and a disabled patch group.
3. Check motion and interaction locks, single Escape, repeated openings, character replacement, second-player ownership, level changes, return and shutdown. Force missing UI assets only in an isolated fixture and confirm the fallback shop works.
4. In combat inspect the shard row under keys. Compare Always, Rewards before and after a clear, and Hidden. Check pause, map, Ammonomicon, hidden core UI, cutscenes, death, loading and recovery. Record controller and co-op results separately.

## Gameplay and recovery

Use a disposable non-Default profile and a backed-up native save slot. Never overwrite a live profile for fault tests. Record commit, DLL SHA-256, game build, mode, tileset, ranks, player count and before/after values. Compare with [the mode and chest rules](GAMEPLAY.md).

1. **Load and teardown.** Verify BUILDINFO.json against the Git commit and the DLL extracted from the ZIP. Import the ZIP locally. With Diagnostics off, check for errors and no verbose messages. Enable Diagnostics and restart. Check both patch groups installed. In a disposable negative build, deliberately mismatch one hook per group and confirm rollback, clear error and UNAVAILABLE for dependent purchases. Return to the unmodified candidate. Quit from combat and from the open shop. Check for Steam reinitialization, input or cleanup errors.
2. **Fresh starts.** Compare zero and full utility ranks. Start from the Breach, then Quick Restart twice, including after death. Repeat from an elevator shortcut and main-menu quick start. Expect one Fresh per run, starter IDs 15/240/115 in rank order for new runs and one shared key increment. Wait 15 seconds, pause and switch rooms. Check no repeat. Return, switch characters and verify no previous modifiers or shop input lock. Check random-gun characters separately.
3. **Floors and modes.** Travel Keep to Oubliette, Gungeon to Abbey and through a shortcut. Confirm one key increment per eligible destination, no starter replay. Rat fights keep stats and earnings without key or chest overrides. Check tutorial, past, end times, Boss Rush and Super Boss Rush have no Legacy effects. Test a seeded run with every rank purchased, including ammo, projectiles, healing and earnings. In Rainbow mode verify ordinary progression with no Legacy chest rolls. Return to normal and verify reattachment.
4. **Native continuation.** Record health, armor, keys, gear and balance immediately before Save and Quit at an elevator. Continue from the menu. Confirm Resume after native restore, departure keys plus one destination grant, unchanged starting equipment and no armor replay. Repeat at half a heart, above vanilla maximum but wounded, with Robot missing armor, and with a dead partner. Revisit an older departure snapshot with later Legacy floor markers. Expect the current Legacy wallet and destination keys once.
5. **Fault recovery.** After loading the disposable profile, temporarily block writes to its progress temporary file. Start a floor and observe one delivery, a save error and no duplicates after two retries. Restore access, wait for a successful save and inspect receipts. With a test double or debugger, fail the second pickup once, then allow it. Verify only the failed part retries, pendingStarter clears and starter matches run. Check a malformed optional mask locks the file without replacing it.
6. **Co-op.** Compare solo and two-player totals with identical ranks and no items. At maximum, expect a single 3x enemy money factor and 0.70 shop factor before native rounding. Test an exempt shop and a vanilla discount. Check both players' combat stats. Split rooms, kill one enemy, clear one room and defeat a single-actor boss. Expect one reward per target at default scale (+1, +3, +35 plus 10 per floor with a minimum floor of one). Repeat with either player ghosted, then revived, while checking ammo and healing. Verify joins and exits do not duplicate subscriptions or consumables.
7. **Chests.** In ordinary reward rooms compare zero, first and max ranks. Record one line per eligible placer, base, requested and final tier. Verify D through A advance by at most one, S stays S, and prefab, loot tier and lock agree. Test D limits, Clover and synergy. Open converted chests and verify native rainbow presentation and multi-drop loot. Check the Keep and a completed Rat-note profile separately. Test incomplete Rat notes outside the Keep, mirrors, mimics, glitches, truth, forced contents, lock overrides and scripted chests. Check direct guns, clear rewards and shrines have no Legacy rolls. Sample enough eligible cases to distinguish chance from a missing hook. Never force a seeded run for probability sampling.

## Configuration

1. Back up the native save separately. Confirm the non-Default profile, the source commit and DLL hash from BUILDINFO.json and gunfiguration_menu=true. Use one copy of Legacy. Start modded through the manager. Check BepInEx/LogOutput.log for both Installed messages with Diagnostics enabled before startup, the Gunfiguration registration line and no Legacy or FullInspector errors.
2. Open Options > Mod Config > Gungeon Legacy. Try mouse, keyboard and physical controller. Set income to 1.25 and cancel, then repeat and confirm. Reopen after restarting and check both the menu and RewardMultiplier. Test the page-specific Restore defaults button with Cancel and Confirm. Verify no ranks or wallet changes.
3. At 1x compare an unowned Ballistics purchase (45 shards, +5% next rank) with 0.5x cost (22 shards) and 2x effectiveness (+10%). Buy one rank and verify the quote equals the debit. Change cost and verify the previous purchase stays intact.
4. Start a normal run. At 1.25x from zero carry, expect one shard for an eligible normal kill and four for the following room. Compare Rewards, Always and Hidden. Time new notices at one and ten seconds. Toggle diagnostics and check subsequent log lines.
5. Change effectiveness midrun. Check health, armor, keys, ammo, healing and chest chance stay on the original scale across floors and Save and Quit / Continue. Quick Restart and verify the new scale once. Repeat at 0.25x and 5x with Robot and a co-op partner. Use the [effect table](SETTINGS.md) and repeat the gameplay mode exclusions.
6. In a disposable BepInEx-only profile load the same DLL. Verify the fallback log line, absence of ReflectionTypeLoadException, CFG-only operation and unchanged progression. Test malformed numeric entries in this profile only.

## 1.0.0 candidate observations

The pre-publication DLL passed local ZIP import in r2modman on Windows with Steam EtG 2.1.9. A disposable profile used copied native saves and a separate fixture for positioning, transitions and a room clear. The Marine opened the animated Archivist on the east rug, navigated all tabs and bought Ballistics for 45 of 100 shards. A normal run logged 1.05× damage. The HUD showed 58 shards after the clear. The next process retained that balance and rank, and a player kill awarded one shard.

The same plugin ran with file settings alone and with Gunfiguration 1.2.0, Mod the Gungeon API 1.9.3 and Gungeon Relics 0.1.0. Both vendors appeared. Shutdown errors in Alexandria and Miku also occurred without Legacy. A fixture query during loading failed and was repeated after generation. These checks predate the final packaging and license changes. The table above tracks independent verification of the final artifact.

## Earlier development checks

On Windows with Steam EtG 2.1.9, Unity 2017.4.27, BepInExPack_EtG 5.4.2101, MtG API 1.9.3 and Gunfiguration 1.2.0, earlier builds passed startup, menu persistence and fallback startup without optional plugins. Solo checks covered Archivist animation, movement through props, Escape and foyer teardown.

A disposable solo fixture at `59c1cf0` verified cumulative starter grants across two Quick Restarts, fractional income across relaunch, duplicate kill suppression and a native Continue with preserved health and one destination key grant. It invoked the save directly. Repeat using the elevator. Natural kill and boss attribution, probability sampling, Robot, random guns, physical controllers, co-op and failed deliveries still need live coverage.
