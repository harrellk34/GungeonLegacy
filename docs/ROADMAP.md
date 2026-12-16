# Roadmap

## Phase 1 foundation

- Keep schema 1, current prices, ranks, and plugin GUID stable. Build the C# 5 plugin against local game references. Run independent C# progression and Python packaging checks in CI.
- Echo Rounds supplies 10 native percentage points per rank. Confirm equipment interactions and shot frequency in the game.
- Package a fresh build of a committed snapshot with its source commit and DLL SHA-256. Keep the existing prototype tag pending an owner decision.

## Phase 2 gameplay reliability

- [Phase 2 implementation and limits](PHASE2.md) records chest sources, native decisions, co-op stacking, run ownership and grant recovery.
- Verify actual generation, mode transitions, native continuation, wounded Vitality, economy rounding and ghost/revival behavior using the [candidate checklist](QA.md).
- Revisit broader chest coverage or snapshot-specific recovery only with evidence from gameplay.
- **Weapon and character coverage** Test one-shot clips, low-rank clip rounding, special ammo and refill notifications, cap bypass on secondary effects, Robot healing, and starter grants on supported character types.
- **Interface and teardown** Complete controller shop navigation and input restoration. Check vanilla HUD overlap, vendor placement, character switching, and shutdown on a clean profile. Keep visual changes separate from gameplay fixes.

## Phase 3 configuration

- [Configuration and scaling](SETTINGS.md) includes the optional Gunfiguration menu and BepInEx fallback. Keep the 1x defaults as the balance baseline.
- Verify physical controller navigation, full gameplay at the bounds, two-player totals and a native Continue across settings changes before release.
- Recheck Unity startup with and without Gunfig whenever the adapter changes. FullInspector scans generated field types.

## Phase 4 Archivist

- The east rug, checked fallback sites, runtime art, native animation and nonblocking props are covered in [Phase 4 QA](QA.md#phase-4-archivist).
- Recheck placement alongside other Breach mods and verify simultaneous approaches in local co-op before release.

## Phase 6 balance

Review the [18 upgrade curves and proposed trials](PHASE6.md) alongside [candidate verification](QA.md#phase-6-candidate). Phase 7 applies the approved Prismatic Luck price reduction only. Ballistics remains unchanged.

## Release and later work

- Complete [manual QA](QA.md) on a new profile with the exact candidate ZIP. Document observed results and collect actual in-game screenshots. Test combinations with other progression mods after the baseline passes.
- Choose a distribution license, review third-party rights, agree on release tagging, and prepare a reviewed GitHub prerelease. Publish to Thunderstore manually after owner approval.
- Explore repeatable game-assembly builds on an authorized local runner. Keep proprietary references out of Git and hosted CI artifacts.
