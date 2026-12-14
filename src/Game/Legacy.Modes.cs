using Dungeonator;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private GameplayRules Rules(GameManager g, bool generating) {
        if (shuttingDown || saveBlocked || g == null || !GameStatsManager.HasInstance)
            return new GameplayRules();
        if ((g.IsFoyer && !g.IsLoadingLevel) || (!generating && (g.IsLoadingLevel || g.Dungeon == null)))
            return new GameplayRules();

        var state = generating ? g.GeneratingLevelOverrideState : g.CurrentLevelOverrideState;
        var dungeon = generating ? g.BestGenerationDungeonPrefab : g.Dungeon;
        if (dungeon == null || dungeon.tileIndices == null) return new GameplayRules();
        var tile = dungeon.tileIndices.tilesetId;
        var kind = FloorKind.Unsupported;
        if (state == GameManager.LevelOverrideState.RESOURCEFUL_RAT ||
            (state == GameManager.LevelOverrideState.NONE && tile == GlobalDungeonData.ValidTilesets.RATGEON))
            kind = FloorKind.Rat;
        else if (state == GameManager.LevelOverrideState.NONE && !dungeon.IsEndTimes)
            kind = FloorKind.Ordinary;
        var mode = g.CurrentGameMode;
        return new GameplayRules(kind, mode == GameManager.GameMode.NORMAL ||
            mode == GameManager.GameMode.SHORTCUT, g.IsSeeded, GameStatsManager.Instance.IsRainbowRun);
    }
}
}
