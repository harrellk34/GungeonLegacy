using System;
using System.Globalization;

namespace GungeonLegacy
{
    internal sealed class UpgradeEffects
    {
        internal static readonly UpgradeEffects Default = new UpgradeEffects(1);
        internal readonly float Scale;
        internal UpgradeEffects(float value) { Scale = Scaling.Effect(value); }

        internal float Damage(int rank) { return 1 + rank * .05f * Scale; }
        internal float FireRate(int rank) { return 1 + rank * .05f * Scale; }
        internal float ReloadTime(int rank) { return 1f / (1 + rank * .05f * Scale); }
        internal float MovementSpeed(int rank) { return 1 + rank * .03f * Scale; }
        internal float Spread(int rank) { return Math.Max(.1f,1 - rank * .04f * Scale); }
        internal float BossDamage(int rank) { return 1 + rank * .05f * Scale; }
        internal float EnemyMoney(int rank) { return 1 + rank * .10f * Scale; }
        internal float MagazineCapacity(int rank) { return 1 + rank * .10f * Scale; }
        internal float ShopPrice(int rank) { return Math.Max(.1f,1 - rank * .03f * Scale); }
        internal static float EconomyFactor(bool primary, float factor) { return primary ? factor : 1f; }

        // PlayerController.HandleShadowBulletStat divides the contribution by 100.
        internal float ShadowBulletChance(int rank) { return Math.Min(100,rank * 10f * Scale); }
        internal float TreasureChance(int rank) { return Math.Min(100,Math.Min(rank,10) * 4f * Scale); }
        internal float RainbowChance(int rank) { return Math.Min(rank,5) * Scale; }

        private int Units(int amount)
        {
            return amount == 0 ? 0 : Math.Max(1,(int)Math.Round(amount * Scale,MidpointRounding.AwayFromZero));
        }

        internal int Hearts(int rank) { return Units(rank); }
        internal int Armor(int rank) { return Units(2 * rank); }
        internal int Keys(int rank) { return Units(rank); }
        internal int HealingInterval(int rank) { return Math.Max(2,14 - Units(2 * rank)); }

        private static string Percent(float amount)
        {
            return (100 * amount).ToString("0.##",CultureInfo.InvariantCulture) + "%";
        }

        internal string Bonus(Upgrade upgrade, int rank)
        {
            if (rank == 0) return "Locked";
            switch (upgrade.Id)
            {
                case "damage": return "+" + Percent(Damage(rank)-1) + " damage";
                case "fire": return "+" + Percent(FireRate(rank)-1) + " fire rate";
                case "reload": return Percent(1-ReloadTime(rank)) + " shorter reload time";
                case "health": return "+" + Hearts(rank) + " hearts / +" + Armor(rank) + " Robot armor";
                case "speed": return "+" + Percent(MovementSpeed(rank)-1) + " movement speed";
                case "accuracy": return Percent(1-Spread(rank)) + " less spread";
                case "bossdamage": return "+" + Percent(BossDamage(rank)-1) + " boss damage";
                case "projectiles": return "+" + ShadowBulletChance(rank).ToString("0.##",CultureInfo.InvariantCulture) + " pts echo chance";
                case "money": return "+" + Percent(EnemyMoney(rank)-1) + " enemy money";
                case "ammo": return "+" + Percent(MagazineCapacity(rank)-1) + " magazine capacity";
                case "regen": return "Every " + HealingInterval(rank) + " combat rooms";
                case "keys": return "+" + Keys(rank) + " keys per floor";
                case "discount": return Percent(1-ShopPrice(rank)) + " off ordinary shop prices";
                case "loot": return Percent(TreasureChance(rank)/100) + " chance";
                case "rainbow": return Percent(RainbowChance(rank)/100) + " rainbow chance";
                case "starting": return new[] {"None","AK-47","AK-47 + Crutch","AK-47 + Crutch + Ballot"}[rank];
                default: return "Unlocked";
            }
        }
    }
}
