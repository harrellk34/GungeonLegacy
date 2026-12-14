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
                new Upgrade("damage","Ballistics","Combat",40,45,1.115,"+5% damage per rank (max +200%)"),
                new Upgrade("fire","Rapid fire","Combat",20,60,1.16,"+5% fire rate per rank (max +100%)"),
                new Upgrade("reload","Quick hands","Combat",20,55,1.15,"Faster reloads, up to 50% shorter reload time"),
                new Upgrade("health","Vitality","Combat",5,250,1.8,"+1 heart per rank; Robot gets +2 starting armor instead"),
                new Upgrade("speed","Footwork","Combat",20,65,1.14,"+3% movement speed per rank (max +60%)"),
                new Upgrade("accuracy","Precision","Combat",10,55,1.25,"Up to 40% less shot spread"),
                new Upgrade("bossdamage","Boss hunter","Combat",10,130,1.25,"+5% boss damage per rank (max +50%)"),
                new Upgrade("projectiles","Echo rounds","Combat",5,500,1.65,"+10 percentage points of native extra-shot chance per rank"),
                new Upgrade("boss","Limit breaker","Combat",1,5000,1,"Player projectiles ignore damage caps (not scripted invulnerability)"),
                new Upgrade("money","Scavenger","Utility",20,55,1.14,"+10% enemy money multiplier per rank (max +200%)"),
                new Upgrade("ammo","Deep pockets","Utility",20,45,1.13,"+10% magazine capacity per rank (max +200%)"),
                new Upgrade("infinite","Bottomless reserves","Utility",1,4500,1,"Automatically refill ordinary guns reserve ammo; still reload"),
                new Upgrade("regen","Field medic","Utility",5,350,1.7,"Heal half a heart every 12/10/8/6/4 combat rooms; Robot repairs 1 armor"),
                new Upgrade("keys","Locksmith","Utility",2,650,2.5,"+1 key per floor per rank (max +2)"),
                new Upgrade("discount","Haggler","Utility",10,100,1.28,"-3% ordinary shop prices per rank (max -30%)"),
                new Upgrade("loot","Treasure hunter","Fortune",10,180,1.27,"4% chance per rank to upgrade an ordinary chest by one tier"),
                new Upgrade("rainbow","Prismatic luck","Fortune",5,900,1.7,"+1 percentage point rainbow chance per rank on eligible chest generation"),
                new Upgrade("starting","Prepared for war","Fortune",3,900,2.1,"Start with AK-47, then Ammo Belt, then Utility Belt (cumulative)")
            });
    }
}
