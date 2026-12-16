using System;

namespace GungeonLegacy
{
    internal enum Arrival { Waiting, Fresh, Resume, NextFloor, SameFloor }

    internal sealed class RunLifecycle
    {
        internal UpgradeEffects Effects { get; private set; }
        internal RunLifecycle() { Effects = UpgradeEffects.Default; }
        private object current, restoring;
        private Arrival pending = Arrival.Fresh;

        internal bool Owns(object dungeon)
        {
            return dungeon != null && ReferenceEquals(current, dungeon) && pending == Arrival.NextFloor;
        }

        internal void LeaveRun()
        {
            current = restoring = null;
            pending = Arrival.Fresh;
        }

        internal void Generating(object dungeon, bool resume, float configured = 1, float saved = 1)
        {
            if (resume)
            {
                Effects = new UpgradeEffects(saved);
                restoring = dungeon;
                pending = Arrival.Waiting;
            }
            else if (restoring != null && !ReferenceEquals(restoring, dungeon))
                LeaveRun(); // abandoned load
            if (pending == Arrival.Fresh) Effects = new UpgradeEffects(configured);
        }

        internal bool Restored(object dungeon)
        {
            if (pending != Arrival.Waiting || !ReferenceEquals(restoring, dungeon)) return false;
            pending = Arrival.Resume;
            return true;
        }

        internal Arrival Enter(object dungeon)
        {
            if (dungeon == null || pending == Arrival.Waiting ||
                (restoring != null && !ReferenceEquals(restoring, dungeon))) return Arrival.Waiting;
            if (Owns(dungeon)) return Arrival.SameFloor;
            var result = pending;
            current = dungeon;
            restoring = null;
            pending = Arrival.NextFloor;
            return result;
        }
    }

    internal static class Grants
    {
        internal const int Armor = 8;

        // Receipt bits describe slots. Only pre-change in-flight deliveries use the old IDs.
        internal static int Pickup(int part, bool legacy)
        {
            switch (part)
            {
                case 1: return 15;
                case 2: return legacy ? 134 : 240;
                case 4: return legacy ? 131 : 115;
                default: throw new System.ArgumentOutOfRangeException("part");
            }
        }

        internal static int StarterMask(int rank, bool robotArmor)
        {
            return ((1 << rank) - 1) | (robotArmor ? Armor : 0);
        }

        // A receipt is an acknowledgement of delivery, never a reservation.
        // Saving is separate: a failed write leaves this in-memory receipt intact.
        internal static bool Starter(ProgressState state, int part, Func<bool> deliver)
        {
            if ((state.PendingStarter & part) == 0 || !deliver()) return false;
            state.PendingStarter &= ~part;
            if (state.PendingStarter == 0) state.StarterGrant = state.RunKey;
            return true;
        }

        internal static bool Floor(ProgressState state, string key, Func<bool> deliver)
        {
            if (state.FloorGrants.Contains(key) || !deliver()) return false;
            return state.FloorGrants.Add(key);
        }

        internal static float RestoredHealth(float saved, float maximum)
        {
            return Math.Min(saved, maximum);
        }
    }
}
