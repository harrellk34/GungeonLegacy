# Changelog

## 0.1.0 — initial release candidate

- Reduced Prismatic Luck price growth from 1.70 to 1.55. At default prices, all five ranks now cost 13,010 shards together, down from 16,980. The first rank still costs 900 and the maximum chance stays at 5% with default settings. Existing purchases carry over without refunds.
- Fixed the Archivist reverting to backup art when sprite replacements are pending with mods such as Reskin Switcher.
- Added first-run and installation guides with a picture of the Archivist in the Breach.
- Made Prepared for war grant AK-47, Crutch and Ballot cumulatively. Unfinished older deliveries retain their original items.
- Preserved fractional shard income across saves and clarified upgrade previews and restrictions.
- Built the Archivist shop with Daikon Forge controls, native menu input, rank previews and single-press purchases. Moved shard feedback below keys on the game HUD.
- Added optional Gunfiguration 1.2.0 settings for shard income, future costs, upgrade strength, HUD, notice duration, diagnostics and a confirmed reset.
- Preserved current-run effectiveness across floors and Continue. Shop quotes and bonus previews use the same scaling as gameplay.
- Scoped chest bonuses to ordinary reward-room placements and protected native special decisions.
- Added native continuation tracking, per-part starter retries and post-delivery receipts in schema 1.
- Shared economy factors and room rewards across co-op players. Disabled gameplay bonuses and income in seeded runs and Boss Rush.
- Added signature and patch ownership checks, diagnostics and gameplay regression tests.
- Legacy Shards, persistent upgrade shop, 18 upgrades and 207 ranks.
- Moved the Archivist to a dedicated Breach reading stand with books, candles, native idle and talk animations, greetings and an interaction outline.
- Fixed Escape opening the pause menu when leaving the shop. Restyled shop and temporary reward HUD.
- Deep Pockets increases magazine capacity instead of reserve ammo.
- Shutdown cleanup guard and optional diagnostics.
- Existing save format and upgrade ranks retained.
- Echo Rounds now supplies 10 percentage points of native shadow-shot chance per rank, up to 50 at rank 5.
- Separated progression and save code from game integration and added C# behavioral tests.
- Release packaging builds the current Git commit and includes the commit and plugin hash in the ZIP.
- Consolidates the earlier internal 0.1.0 and 0.2.0 prototypes. Candidate gameplay and manager import QA remain pending.
