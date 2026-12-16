using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GungeonLegacy
{
    internal static class ProgressSave
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        internal static ProgressState Load(string path)
        {
            if (File.Exists(path)) return Deserialize(File.ReadAllLines(path));
            if (File.Exists(path + ".bak")) return Deserialize(File.ReadAllLines(path + ".bak"));
            return new ProgressState();
        }

        internal static ProgressState Deserialize(IEnumerable<string> lines)
        {
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in lines)
            {
                int separator = line.IndexOf('=');
                if (separator <= 0) throw new InvalidDataException("Malformed progress line");

                string key = line.Substring(0, separator);
                if (fields.ContainsKey(key)) throw new InvalidDataException("Duplicate progress field: " + key);
                fields.Add(key, line.Substring(separator + 1));
            }

            if (ReadField(fields, "version") != "1") throw new InvalidDataException("Unknown progress version");
            var progress = new ProgressState
            {
                Balance = ReadNumber(fields, "balance"),
                Earned = ReadNumber(fields, "earned"),
                Kills = ReadNumber(fields, "kills"),
                Rooms = ReadNumber(fields, "rooms"),
                Bosses = ReadNumber(fields, "bosses"),
                RunKey = ReadField(fields, "run"),
                StarterGrant = ReadField(fields, "starter"),
                RegenRooms = (int)Math.Min(12, ReadNumber(fields, "regenRooms"))
            };
            if (fields.ContainsKey("shardRemainder"))
            {
                long units = ReadNumber(fields,"shardRemainder");
                if (units >= ProgressState.UnitsPerShard) throw new InvalidDataException("Invalid shard remainder");
                progress.ShardRemainder = (int)units;
            }
            string effect;
            if (fields.TryGetValue("runEffect",out effect))
                progress.RunEffect = Scaling.Effect(Scaling.Number(effect,1));
            if (progress.Balance > progress.Earned) throw new InvalidDataException("Balance exceeds earned");

            foreach (string key in ReadField(fields, "floors").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                progress.FloorGrants.Add(key);

            foreach (var upgrade in UpgradeCatalog.All)
            {
                long rank = ReadNumber(fields, "rank." + upgrade.Id);
                if (!upgrade.IsValidRank(rank)) throw new InvalidDataException("Invalid rank: " + upgrade.Id);
                progress.RestoreRank(upgrade, (int)rank);
            }
            // Older schema-1 files have no unfinished deliveries. Never infer a
            // missing purchase from an empty prototype starter marker.
            if (fields.ContainsKey("pendingStarter") || fields.ContainsKey("starterCatalog"))
            {
                long mask = ReadNumber(fields, "pendingStarter");
                int allowed = Grants.StarterMask(progress.Rank("starting"), progress.Rank("health") > 0);
                if ((mask & ~allowed) != 0 || (mask != 0 &&
                    (progress.RunKey.Length == 0 || progress.StarterGrant.Length != 0)))
                    throw new InvalidDataException("Invalid pending starter grants");
                progress.PendingStarter = (int)mask;
                string catalog;
                if (fields.TryGetValue("starterCatalog",out catalog))
                {
                    if (catalog != "2") throw new InvalidDataException("Unknown starter catalog");
                }
                else progress.LegacyStarter = mask != 0;
            }
            return progress;
        }

        internal static string[] Serialize(ProgressState progress)
        {
            var lines = new List<string>
            {
                "version=1",
                "balance=" + progress.Balance.ToString(Invariant),
                "earned=" + progress.Earned.ToString(Invariant),
                "kills=" + progress.Kills.ToString(Invariant),
                "rooms=" + progress.Rooms.ToString(Invariant),
                "bosses=" + progress.Bosses.ToString(Invariant),
                "run=" + progress.RunKey,
                "starter=" + progress.StarterGrant,
                "regenRooms=" + progress.RegenRooms.ToString(Invariant),
                "floors=" + string.Join(",", new List<string>(progress.FloorGrants).ToArray())
            };
            foreach (var upgrade in UpgradeCatalog.All)
                lines.Add("rank." + upgrade.Id + "=" + progress.Rank(upgrade.Id).ToString(Invariant));
            if (progress.ShardRemainder != 0)
                lines.Add("shardRemainder=" + progress.ShardRemainder.ToString(Invariant));
            if (progress.RunEffect != 1)
                lines.Add("runEffect=" + progress.RunEffect.ToString("R",Invariant));
            if (progress.PendingStarter != 0)
            {
                lines.Add("pendingStarter=" + progress.PendingStarter.ToString(Invariant));
                if (!progress.LegacyStarter) lines.Add("starterCatalog=2");
            }
            return lines.ToArray();
        }

        internal static void Write(string path, ProgressState progress)
        {
            string temporary = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(temporary, Serialize(progress));
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
        }

        private static string ReadField(Dictionary<string, string> fields, string key)
        {
            string value;
            if (!fields.TryGetValue(key, out value)) throw new InvalidDataException("Missing progress field: " + key);
            return value;
        }

        private static long ReadNumber(Dictionary<string, string> fields, string key)
        {
            long number;
            if (!long.TryParse(ReadField(fields, key), NumberStyles.None, Invariant, out number) || number < 0)
                throw new InvalidDataException("Invalid progress number: " + key);
            return number;
        }
    }
}
