# Roadmap

## Phase 1 foundation

- Keep schema 1, current prices, ranks, and plugin GUID stable. Build the C# 5 plugin against local game references. Run independent C# progression and Python packaging checks in CI.
- Echo Rounds supplies 10 native percentage points per rank. Confirm equipment interactions and shot frequency in the game.
- Package a fresh build of a committed snapshot with its source commit and DLL SHA-256. Keep the existing prototype tag pending an owner decision.

## Gameplay work before release

- **Loot hooks** Scope Treasure Hunter to chest rolls. Its general quality hook also affects a direct gun reward. Establish Prismatic Luck’s eligible sources and evaluate mirrors, forced content, mimics, glitches, and Rainbow mode after their special status is known. Make multi-hook installation and failure reporting consistent.
- **Run and save** Verify real floor and run transitions, especially quick restart, shortcuts, secret floors, Boss Rush, and native resume. Resolve grant markers written before delivery, same-floor retries after a write failure, and mismatches between native snapshots and Legacy markers. Check wounded Vitality restores and Robot armor.
- **Co-op and modes** Check shared-wallet deduplication, player death/ghost states, and native Scavenger and Haggler stacking. Decide whether to keep the co-op multipliers and which effects should apply in seeded and Rainbow runs.
- **Weapon and character coverage** Test one-shot clips, low-rank clip rounding, special ammo and refill notifications, cap bypass on secondary effects, Robot healing, and starter grants on supported character types.
- **Interface and teardown** Complete controller shop navigation and input restoration. Check vanilla HUD overlap, vendor placement, character switching, and shutdown on a clean profile. Keep visual changes separate from gameplay fixes.

## Release and later work

- Complete [manual QA](QA.md) on a new profile with the exact candidate ZIP. Document observed results and collect actual in-game screenshots. Test combinations with other progression mods after the baseline passes.
- Choose a distribution license, review third-party rights, agree on release tagging, and prepare a reviewed GitHub prerelease. Publish to Thunderstore manually after owner approval.
- Explore repeatable game-assembly builds on an authorized local runner. Keep proprietary references out of Git and hosted CI artifacts.
