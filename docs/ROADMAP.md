# Roadmap

## Before first public release

- Compile v0.1.0 on Windows and import the resulting Thunderstore-shaped package into a clean profile.
- Resolve remaining gameplay/UI edits, especially native-looking HUD/shop positioning and controller interaction.
- Verify all 18 upgrades (including magazine capacity, rarity and rainbow hooks), earnings, quick restart, save/resume, Robot, co-op and shutdown.
- Extract pure progression/cost/save logic into independently testable components, add C# unit tests and a repeatable build configuration. Do not redistribute proprietary references.
- Document actual results, capture in-game screenshots, choose a license and review third-party asset/code rights.
- Produce version-matched DLL and manifest, locally validate package, create GitHub prerelease, then manually publish to Thunderstore after approval.

## Later

- Improve compatibility with other mods and gather user feedback.
- Explore CI compilation using legally available references or an authorized local/self-hosted runner; no public game DLL uploads.
