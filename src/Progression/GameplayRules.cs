using System;
using System.Collections.Generic;

namespace GungeonLegacy
{
    internal enum FloorKind { Ordinary, Rat, Unsupported }

    internal struct GameplayRules
    {
        internal readonly bool Active, Grants, Chests;

        internal GameplayRules(FloorKind floor, bool standardMode, bool seeded, bool rainbow)
        {
            Active = standardMode && !seeded && floor != FloorKind.Unsupported;
            Grants = Active && floor == FloorKind.Ordinary;
            Chests = Grants && !rainbow;
        }
    }

    internal static class ChestRules
    {
        internal static bool OrdinarySource(bool rewardRoom, bool forced, bool manifest)
        {
            return rewardRoom && !forced && !manifest;
        }

        // Native ItemQuality D through S are consecutive values 1 through 5.
        internal static int Upgrade(int quality, int rank, double roll, UpgradeEffects effects = null)
        {
            return quality >= 1 && quality < 5 && roll >= 0 && roll < (effects ?? UpgradeEffects.Default).TreasureChance(rank)
                ? quality + 1 : quality;
        }

        internal static bool CanConvert(int quality, bool special, bool fixedContents, bool questPossible)
        {
            return quality >= 1 && quality <= 5 && !special && !fixedContents && !questPossible;
        }

        internal static bool Rainbow(int rank, double roll, UpgradeEffects effects = null)
        {
            return roll >= 0 && roll < (effects ?? UpgradeEffects.Default).RainbowChance(rank);
        }
    }

    internal sealed class OncePerFloor<T>
    {
        private readonly HashSet<T> seen = new HashSet<T>();
        internal bool First(T target) { return seen.Add(target); }
        internal void Reset() { seen.Clear(); }
    }
}
