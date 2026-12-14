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
                new Upgrade("damage","Ballistics","Combat",40,45,1.115,"Increase damage dealt."),
                new Upgrade("fire","Rapid fire","Combat",20,60,1.16,"Increase firing speed."),
                new Upgrade("reload","Quick hands","Combat",20,55,1.15,"Reduce the time needed to reload."),
                new Upgrade("health","Vitality","Combat",5,250,1.8,"Gain maximum hearts. Robot receives starting armor instead."),
                new Upgrade("speed","Footwork","Combat",20,65,1.14,"Move faster."),
                new Upgrade("accuracy","Precision","Combat",10,55,1.25,"Reduce weapon spread."),
                new Upgrade("bossdamage","Boss hunter","Combat",10,130,1.25,"Increase damage against bosses."),
                new Upgrade("projectiles","Echo rounds","Combat",5,500,1.65,"Add to the native extra-shot chance."),
                new Upgrade("boss","Limit breaker","Combat",1,5000,1,"Player projectiles ignore damage caps (not scripted invulnerability)"),
                new Upgrade("money","Scavenger","Utility",20,55,1.14,"Increase enemy money drops once for the team."),
                new Upgrade("ammo","Deep pockets","Utility",20,45,1.13,"Increase magazine capacity."),
                new Upgrade("infinite","Bottomless reserves","Utility",1,4500,1,"Automatically refill ordinary guns reserve ammo; still reload"),
                new Upgrade("regen","Field medic","Utility",5,350,1.7,"Heal half a heart or repair 1 Robot armor at each interval."),
                new Upgrade("keys","Locksmith","Utility",2,650,2.5,"Receive shared keys on each eligible floor."),
                new Upgrade("discount","Haggler","Utility",10,100,1.28,"Reduce ordinary shop prices once for the team."),
                new Upgrade("loot","Treasure hunter","Fortune",10,180,1.27,"Raise an eligible reward-room chest by one tier."),
                new Upgrade("rainbow","Prismatic luck","Fortune",5,900,1.7,"Convert eligible reward-room chests into rainbow chests."),
                new Upgrade("starting","Prepared for war","Fortune",3,900,2.1,"Start with AK-47, then Ammo Belt, then Utility Belt (cumulative)")
            });
    }
}
