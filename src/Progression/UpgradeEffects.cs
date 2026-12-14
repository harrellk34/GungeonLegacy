namespace GungeonLegacy
{
    internal static class UpgradeEffects
    {
        internal static float Damage(int rank) { return 1 + rank * .05f; }
        internal static float FireRate(int rank) { return 1 + rank * .05f; }
        internal static float ReloadTime(int rank) { return 1f / (1 + rank * .05f); }
        internal static float MovementSpeed(int rank) { return 1 + rank * .03f; }
        internal static float Spread(int rank) { return 1 - rank * .04f; }
        internal static float BossDamage(int rank) { return 1 + rank * .05f; }
        // Native loot and shop calculations combine both players' modifiers.
        internal static float EconomyFactor(bool primary, float factor) { return primary ? factor : 1f; }
        internal static float EnemyMoney(int rank) { return 1 + rank * .10f; }
        internal static float MagazineCapacity(int rank) { return 1 + rank * .10f; }
        internal static float ShopPrice(int rank) { return 1 - rank * .03f; }

        // PlayerController.HandleShadowBulletStat divides this stat by 100 before its probability roll.
        internal static float ShadowBulletChance(int rank) { return rank * 10f; }
    }
}
