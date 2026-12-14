using System;
using System.Collections.Generic;

namespace GungeonLegacy
{
    internal sealed class ProgressState
    {
        private readonly Dictionary<string, int> ranks = new Dictionary<string, int>();

        internal long Balance { get; set; }
        internal long Earned { get; set; }
        internal long Kills { get; set; }
        internal long Rooms { get; set; }
        internal long Bosses { get; set; }
        internal string RunKey = "";
        internal string StarterGrant = "";
        internal int RegenRooms, PendingStarter;
        internal readonly HashSet<string> FloorGrants = new HashSet<string>();

        internal int Rank(string id)
        {
            int rank;
            return ranks.TryGetValue(id, out rank) ? rank : 0;
        }

        internal void RestoreRank(Upgrade upgrade, int rank)
        {
            if (!upgrade.IsValidRank(rank)) throw new ArgumentOutOfRangeException("rank");
            ranks[upgrade.Id] = rank;
        }

        internal void StartRun(string key)
        {
            RunKey = key;
            StarterGrant = "";
            RegenRooms = PendingStarter = 0;
            FloorGrants.Clear();
        }

        internal bool Arrive(Arrival arrival, bool grants, bool robot)
        {
            if (arrival == Arrival.Waiting || arrival == Arrival.SameFloor) return false;
            if (arrival == Arrival.Fresh || RunKey.Length == 0)
            {
                StartRun(Guid.NewGuid().ToString("N"));
                if (arrival == Arrival.Fresh && grants)
                    PendingStarter = Grants.StarterMask(Rank("starting"), robot && Rank("health") > 0);
                return true;
            }
            if (arrival != Arrival.Resume) return false;
            // The native inventory is a departure snapshot. Receipts from a
            // later timeline cannot describe the destination or following floors.
            FloorGrants.Clear();
            return true;
        }

        internal void RecordKill(bool boss)
        {
            Kills++;
            if (boss) Bosses++;
        }

        internal void RecordRoom()
        {
            Rooms++;
        }

        internal static int ScaleReward(int amount, float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier)) multiplier = 1f;
            float scale = Math.Max(.1f, Math.Min(10f, multiplier));
            return Math.Max(1, (int)Math.Round(amount * scale));
        }

        internal void Credit(int amount)
        {
            Balance += amount;
            Earned += amount;
        }

        internal bool TryPurchase(Upgrade upgrade, Func<bool> save)
        {
            int rank = Rank(upgrade.Id);
            if (rank >= upgrade.Cap) return false;

            long cost = upgrade.Cost(rank);
            if (Balance < cost) return false;

            Balance -= cost;
            ranks[upgrade.Id] = rank + 1;
            bool saved = false;
            try
            {
                saved = save();
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    Balance += cost;
                    ranks[upgrade.Id] = rank;
                }
            }
        }
    }
}
