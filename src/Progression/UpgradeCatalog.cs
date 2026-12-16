using System;
using System.Collections.ObjectModel;

namespace GungeonLegacy
{
    internal sealed class Upgrade
    {
        internal readonly string Id, Name, Group, Desc;
        internal readonly int Cap, Base;
        internal readonly double Growth;

        internal Upgrade(string id, string name, string group, int cap, int cost, double growth, string description)
        {
            Id = id;
            Name = name;
            Group = group;
            Cap = cap;
            Base = cost;
            Growth = growth;
            Desc = description;
        }

        internal bool IsValidRank(long rank)
        {
            return rank >= 0 && rank <= Cap;
        }

        internal long Cost(int rank)
        {
            return (long)(Math.Ceiling(Base * Math.Pow(Growth, rank) / 5.0) * 5);
        }
    }

    internal static class UpgradeCatalog
    {
        internal static readonly ReadOnlyCollection<Upgrade> All =
            Array.AsReadOnly(new Upgrade[]
            {
                new Upgrade("damage","Ballistics","Combat",40,45,1.115,"Multiplies damage on eligible attacks."),
                new Upgrade("fire","Rapid fire","Combat",20,60,1.16,"Multiplies fire rate. Ammo drains faster."),
                new Upgrade("reload","Quick hands","Combat",20,55,1.15,"Multiplies reload time. Later ranks save less time."),
                new Upgrade("health","Vitality","Combat",5,250,1.8,"Adds max hearts or starting Robot armor."),
                new Upgrade("speed","Footwork","Combat",20,65,1.14,"Multiplies movement speed."),
                new Upgrade("accuracy","Precision","Combat",10,55,1.25,"Multiplies spread. No gain at zero spread."),
                new Upgrade("bossdamage","Boss hunter","Combat",10,130,1.25,"Boosts boss damage without removing caps."),
                new Upgrade("projectiles","Echo rounds","Combat",5,500,1.65,"Adds percentage points to native echo rolls."),
                new Upgrade("boss","Limit breaker","Combat",1,5000,1,"Fixed: bypass damage caps on processed shots."),
                new Upgrade("money","Scavenger","Utility",20,55,1.14,"Multiplies enemy cash once per team. Drops round."),
                new Upgrade("ammo","Deep pockets","Utility",20,45,1.13,"Larger magazines. Native clip limits apply."),
                new Upgrade("infinite","Bottomless reserves","Utility",1,4500,1,"Fixed: refills eligible reserves. Still reload."),
                new Upgrade("regen","Field medic","Utility",5,350,1.7,"Heal half a heart or repair one Robot armor."),
                new Upgrade("keys","Locksmith","Utility",2,650,2.5,"Adds team keys per regular floor. No Rat lair."),
                new Upgrade("discount","Haggler","Utility",10,100,1.28,"Multiplies team prices. Some shops are exempt."),
                new Upgrade("loot","Treasure hunter","Fortune",10,180,1.27,"Roll +1 tier on D-A reward chests. No Rainbow Mode."),
                new Upgrade("rainbow","Prismatic luck","Fortune",5,900,1.55,"Keep or Rat quest complete. No Rainbow Mode."),
                new Upgrade("starting","Prepared for war","Fortune",3,900,2.1,"Fixed starting gear for player one. Random guns vary.")
            });
    }
}
