using System;
using System.Collections.Generic;

namespace GungeonLegacy
{
    internal sealed class ProgressState
    {
        private readonly Dictionary<string, int> ranks = new Dictionary<string, int>();

        internal long Balance { get; set; }
        // Seven decimal places cover the precision of supported Single settings.
        internal const int UnitsPerShard = 10000000;
        internal int ShardRemainder;
        internal long Earned { get; set; }
        internal long Kills { get; set; }
        internal long Rooms { get; set; }
        internal long Bosses { get; set; }
        internal string RunKey = "";
        internal string StarterGrant = "";
        internal int RegenRooms, PendingStarter;
        internal bool LegacyStarter;
        internal float RunEffect = 1;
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
            RunEffect = 1;
            StarterGrant = "";
            RegenRooms = PendingStarter = 0;
            LegacyStarter = false;
            FloorGrants.Clear();
        }

        internal bool Arrive(Arrival arrival, bool grants, bool robot, float effect = 1)
        {
            if (arrival == Arrival.Waiting || arrival == Arrival.SameFloor) return false;
            if (arrival == Arrival.Fresh || RunKey.Length == 0)
            {
                StartRun(Guid.NewGuid().ToString("N"));
                RunEffect = Scaling.Effect(effect);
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

        internal int Earn(int amount, float multiplier)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException("amount");
            long units = (long)Math.Round((decimal)Scaling.Income(multiplier) * UnitsPerShard);
            long total = ShardRemainder + amount * units;
            int whole = checked((int)(total / UnitsPerShard));
            ShardRemainder = (int)(total % UnitsPerShard);
            Credit(whole);
            return whole;
        }

        internal void Credit(int amount)
        {
            Balance += amount;
            Earned += amount;
        }

        internal bool TryPurchase(Upgrade upgrade, Func<bool> save, float priceScale = 1)
        {
            int rank = Rank(upgrade.Id);
            if (rank >= upgrade.Cap) return false;

            long cost = Scaling.Price(upgrade,rank,priceScale);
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
