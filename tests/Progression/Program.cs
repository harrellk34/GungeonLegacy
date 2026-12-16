using System;
using System.Globalization;
using System.IO;
using System.Linq;
using GungeonLegacy;

internal static class Program
{
    private static int Main()
    {
        Action[] tests =
        {
            ShopNavigation, ShopQuotes, PurchaseDebounce,
            ArchivistPlacement, CatalogAndPriceCurves, StatScaling, EchoRoundsUsesNativePercentagePoints,
            CreditsAndRewardScaling, FractionalPersistence, FractionalRates, PurchasePersistsBeforeReportingSuccess,
            InsufficientCurrencySkipsWrite, MaximumRankSkipsWrite,
            FailedSaveRollsBackPurchase, WriteExceptionRollsBackPurchase,
            PrototypeSaveRoundTrip, MissingAndBackupSaves, MalformedAndCorruptSaves,
            RankValidation, FreshRunPreservesProgression,
            SettingBounds, ScaledStats, DiscreteBenefits, BonusOdds, PriceAndRewardRules, RunScalePersistence, ShopPreviews,
            SnapshotReceipts,
            RunTransitions, StarterCatalog, StarterMigration, GrantRetries, PendingGrantCompatibility, CoopEconomy, WoundedResume,
            ChestProbabilities, ChestEligibility, ModeEligibility, DuplicateEvents
        };

        int failures = 0;
        foreach (Action test in tests)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + test.Method.Name);
            }
            catch (Exception failure)
            {
                failures++;
                Console.Error.WriteLine("FAIL " + test.Method.Name + ": " + failure);
            }
        }
        Console.WriteLine("{0}/{1} progression tests passed", tests.Length - failures, tests.Length);
        return failures == 0 ? 0 : 1;
    }

    private static void ShopNavigation()
    {
        var menu = new ShopSelection();
        int seen=0;
        for(int group=0;group<3;group++) {
            menu.Switch(group);
            Equal(0,menu.First,"reset scroll");
            Equal(0,menu.Index,"reset selection");
            for(int i=0;i<menu.Count;i++) {
                menu.Select(i);
                Equal(UpgradeCatalog.All[seen++],menu.Selected,"catalog order");
                Equal(true,i>=menu.First && i<menu.First+ShopSelection.Rows,"visible selection");
                Equal(menu.Selected,menu.At(i-menu.First),"mouse selection");
            }
            menu.Select(100);
            Equal(menu.Count-1,menu.Index,"last entry");
            menu.Select(-1);
            Equal(0,menu.First,"scroll back");
        }
        Equal(18,seen,"all entries reachable");
        menu.Switch(-1);
        Equal(2,menu.Group,"wrap left");
        menu.Switch(3);
        Equal(0,menu.Group,"wrap right");
    }

    private static void ShopQuotes()
    {
        var state=new ProgressState { Balance=22, Earned=22 };
        var damage=UpgradeCatalog.All[0];
        var quote=new ShopQuote(state,damage,.5f,2,true);
        Equal(22L,quote.Price,"rounded quote");
        Equal("+10% damage",quote.Next,"scaled preview");
        Equal(PurchaseState.Ready,quote.State,"exact funds");
        Equal(false,state.TryPurchase(damage,()=>false,.5f),"write failure");
        Equal(quote.Next,new ShopQuote(state,damage,.5f,2,true).Next,"rollback preview");
        Equal(true,state.TryPurchase(damage,()=>true,.5f),"purchase quote");
        var after=new ShopQuote(state,damage,.5f,2,true);
        Equal(quote.Next,after.Current,"preview matches purchase");
        Equal(PurchaseState.Short,after.State,"balance exhausted");
        Equal(PurchaseState.Unavailable,new ShopQuote(state,damage,1,1,false).State,"missing patch");
        foreach(var item in UpgradeCatalog.All) {
            state.RestoreRank(item,item.Cap);
            var full=new ShopQuote(state,item,10,5,true);
            Equal(PurchaseState.Maxed,full.State,"cap has no next rank");
            Equal(0L,full.Price,"no quote above cap");
        }
    }

    private static void PurchaseDebounce()
    {
        var gate=new PurchaseGate();
        gate.Reset(1);
        Equal(false,gate.Accept(1,true,true),"open action");
        Equal(false,gate.Accept(1.5f,true,true),"held through open");
        gate.Accept(1.6f,false,false);
        Equal(true,gate.Accept(2,true,true),"one press");
        gate.Accept(2.01f,false,false);
        Equal(false,gate.Accept(2.09f,false,true),"rapid second click");
        gate.Accept(2.2f,false,false);
        Equal(true,gate.Accept(2.5f,false,true),"deliberate next click");
    }

    private static void ArchivistPlacement()
    {
        int x,y;
        Func<int,int,bool> open = (a,b) => true;
        Equal(true,ArchivistSite.Choose(open,open,out x,out y),"preferred site");
        Equal(40,x,"rug x"); Equal(9,y,"rug y");
        for (int visit=0;visit<3;visit++) {
            Equal(true,ArchivistSite.Choose((a,b) => a!=42 || b!=10,open,out x,out y),"blocked prop corner");
            Equal(35,x,"stable second choice"); Equal(8,y,"second row");
        }
        Equal(true,ArchivistSite.Choose(open,(a,b) => b<8,out x,out y),"occupied by merchants");
        Equal(6,y,"third choice");
        Equal(false,ArchivistSite.Choose(open,(a,b) => false,out x,out y),"no forced overlap");
        Equal(false,ArchivistSite.Choose((a,b) => false,open,out x,out y),"no floor");
    }

    private static void CatalogAndPriceCurves()
    {
        // Baseline from the original v0.1.0 catalog. Use decimal arithmetic to check every price.
        string[] expectations =
        {
            "damage 40 45 1.115", "fire 20 60 1.16", "reload 20 55 1.15",
            "health 5 250 1.8", "speed 20 65 1.14", "accuracy 10 55 1.25",
            "bossdamage 10 130 1.25", "projectiles 5 500 1.65", "boss 1 5000 1",
            "money 20 55 1.14", "ammo 20 45 1.13", "infinite 1 4500 1",
            "regen 5 350 1.7", "keys 2 650 2.5", "discount 10 100 1.28",
            "loot 10 180 1.27", "rainbow 5 900 1.55", "starting 3 900 2.1"
        };

        Equal(18, UpgradeCatalog.All.Count, "catalog count");
        Equal(18, UpgradeCatalog.All.Select(upgrade => upgrade.Id).Distinct().Count(), "unique IDs");
        int rankCount = 0;
        long total = 0;
        for (int index = 0; index < expectations.Length; index++)
        {
            string[] fields = expectations[index].Split(' ');
            Upgrade upgrade = UpgradeCatalog.All[index];
            Equal(fields[0], upgrade.Id, "stable ID and catalog order");
            Equal(int.Parse(fields[1]), upgrade.Cap, upgrade.Id + " cap");
            decimal price = decimal.Parse(fields[2], CultureInfo.InvariantCulture);
            decimal growth = decimal.Parse(fields[3], CultureInfo.InvariantCulture);
            Equal((int)price, upgrade.Base, upgrade.Id + " base cost");
            Equal((double)growth, upgrade.Growth, upgrade.Id + " growth");
            for (int rank = 0; rank < upgrade.Cap; rank++)
            {
                long actual = upgrade.Cost(rank);
                Equal((long)(decimal.Ceiling(price / 5) * 5), actual, upgrade.Id + " price at rank " + rank);
                total += actual;
                price *= growth;
            }
            rankCount += upgrade.Cap;
        }
        Equal(207, rankCount, "total ranks");
        Equal(126600L, total, "total price");
    }

    private static void StatScaling()
    {
        CheckScaling(UpgradeEffects.Default.Damage, 20, 2f, 40, 3f);
        CheckScaling(UpgradeEffects.Default.FireRate, 10, 1.5f, 20, 2f);
        CheckScaling(UpgradeEffects.Default.ReloadTime, 5, .8f, 20, .5f);
        CheckScaling(UpgradeEffects.Default.MovementSpeed, 10, 1.3f, 20, 1.6f);
        CheckScaling(UpgradeEffects.Default.Spread, 5, .8f, 10, .6f);
        CheckScaling(UpgradeEffects.Default.BossDamage, 5, 1.25f, 10, 1.5f);
        CheckScaling(UpgradeEffects.Default.EnemyMoney, 10, 2f, 20, 3f);
        CheckScaling(UpgradeEffects.Default.MagazineCapacity, 10, 2f, 20, 3f);
        CheckScaling(UpgradeEffects.Default.ShopPrice, 5, .85f, 10, .7f);
    }

    private static void CheckScaling(Func<int, float> effect, int sampleRank, float sample, int cap, float max)
    {
        Near(1f, effect(0), effect.Method.Name + " at rank zero");
        Near(sample, effect(sampleRank), effect.Method.Name + " at intermediate rank");
        Near(max, effect(cap), effect.Method.Name + " at cap");
    }

    private static void EchoRoundsUsesNativePercentagePoints()
    {
        float[] expectedChance = { 0f, .10f, .20f, .30f, .40f, .50f };
        for (int rank = 0; rank < expectedChance.Length; rank++)
        {
            float modifier = UpgradeEffects.Default.ShadowBulletChance(rank);
            Equal(rank * 10f, modifier, "native stat units at rank " + rank);
            Near(expectedChance[rank], modifier / 100f, "probability after native conversion at rank " + rank);
        }
    }

    private static void CreditsAndRewardScaling()
    {
        var progress = new ProgressState();
        Equal(1,progress.Earn(3,.5f),"room");
        Equal(90,progress.Earn(45,2),"boss");
        Equal(91L,progress.Balance,"whole shards");
        Equal(91L,progress.Earned,"lifetime earnings");
        Equal(0,progress.Earn(3,0),"lower bound");
        Equal(5,progress.Earn(45,0),"carry across reward types");
        Equal(30,progress.Earn(3,100),"upper bound");
        Equal(3,progress.Earn(3,float.NaN),"NaN");
        Equal(3,progress.Earn(3,float.PositiveInfinity),"infinity");
    }

    private static void FractionalRates()
    {
        float[] rates = { .25f,.5f,1,1.5f,10,.1f,.333f };
        foreach (float rate in rates)
        {
            var state = new ProgressState();
            for (int i=1;i<=10000;i++)
            {
                state.Earn(1,rate);
                Equal((long)(i*(decimal)rate),state.Balance,"kill sequence " + rate);
            }
            Equal(0,state.ShardRemainder,"no cumulative drift");
        }
    }

    private static void FractionalPersistence()
    {
        var state = ProgressSave.Deserialize(Prototype());
        Equal(0,state.ShardRemainder,"older schema 1");
        Equal(0,state.Earn(1,.25f),"no whole credit");
        state.Arrive(Arrival.Fresh,true,false);
        state.Arrive(Arrival.NextFloor,true,false);
        var copy = ProgressSave.Deserialize(ProgressSave.Serialize(state));
        copy.Arrive(Arrival.Resume,true,false);
        Equal(1370L,copy.Balance,"balance unchanged");
        Equal(0,copy.Earn(1,.5f),"changed multiplier");
        Equal(1,copy.Earn(1,.25f),"previous fraction preserved");
        Equal(9501L,copy.Earned,"lifetime whole only");
        foreach (string value in new[] { "-1","10000000","bad","0.3" })
            Throws<InvalidDataException>(() => ProgressSave.Deserialize(Prototype().Concat(
                new[] {"shardRemainder="+value})),"invalid remainder");
    }

    private static void PurchasePersistsBeforeReportingSuccess()
    {
        InTemporaryDirectory(directory =>
        {
            string path = Path.Combine(directory, "progress.txt");
            var progress = new ProgressState();
            progress.Credit(45);
            int writes = 0;
            bool bought = progress.TryPurchase(Ballistics(), delegate
            {
                writes++;
                Equal(0L, progress.Balance, "staged wallet");
                Equal(1, progress.Rank("damage"), "staged rank");
                ProgressSave.Write(path, progress);
                return true;
            });
            Equal(true, bought, "purchase result");
            Equal(1, writes, "purchase writes exactly once");
            var restored = ProgressSave.Load(path);
            Equal(0L, restored.Balance, "persisted wallet");
            Equal(45L, restored.Earned, "spending preserves lifetime earnings");
            Equal(1, restored.Rank("damage"), "persisted purchase rank");
        });
    }

    private static void InsufficientCurrencySkipsWrite()
    {
        var progress = new ProgressState();
        progress.Credit(44);
        Equal(false, progress.TryPurchase(Ballistics(), UnexpectedSave), "unaffordable purchase");
        Equal(44L, progress.Balance, "unaffordable purchase balance");
        Equal(0, progress.Rank("damage"), "unaffordable purchase rank");
    }

    private static void MaximumRankSkipsWrite()
    {
        var progress = new ProgressState();
        progress.Credit(1000000);
        progress.RestoreRank(Ballistics(), 40);
        Equal(false, progress.TryPurchase(Ballistics(), UnexpectedSave), "capped purchase");
        Equal(40, progress.Rank("damage"), "capped rank");
        Equal(1000000L, progress.Balance, "capped balance");
    }

    private static void FailedSaveRollsBackPurchase()
    {
        var progress = new ProgressState();
        progress.Credit(100);
        progress.RestoreRank(Ballistics(), 1);
        int attempts = 0;
        bool bought = progress.TryPurchase(Ballistics(), delegate
        {
            attempts++;
            Equal(45L, progress.Balance, "wallet during failed write");
            Equal(2, progress.Rank("damage"), "rank during failed write");
            return false;
        });
        Equal(false, bought, "write failure result");
        Equal(1, attempts, "failed write call count");
        Equal(100L, progress.Balance, "wallet rollback");
        Equal(1, progress.Rank("damage"), "rank rollback");
        Equal(100L, progress.Earned, "lifetime earnings survive rollback");
    }

    private static void WriteExceptionRollsBackPurchase()
    {
        InTemporaryDirectory(directory =>
        {
            string path = Path.Combine(directory, "progress.txt");
            var progress = new ProgressState();
            progress.Credit(100);
            ProgressSave.Write(path, progress);
            Directory.CreateDirectory(path + ".tmp");
            Throws<UnauthorizedAccessException>(() => progress.TryPurchase(Ballistics(), delegate
            {
                ProgressSave.Write(path, progress);
                return true;
            }), "failed temp-file write");
            Equal(100L, progress.Balance, "wallet after filesystem error");
            Equal(0, progress.Rank("damage"), "rank after filesystem error");
            Equal(100L, ProgressSave.Load(path).Balance, "original save survived failed write");
        });
    }

    private static void PrototypeSaveRoundTrip()
    {
        // Synthetic data using the wire format shared by both prototypes.
        string[] fixture = Prototype();
        ProgressState progress = ProgressSave.Deserialize(fixture);
        Equal(1370L, progress.Balance, "prototype wallet");
        Equal(9500L, progress.Earned, "prototype earned");
        Equal(172L, progress.Kills, "prototype kills");
        Equal(48L, progress.Rooms, "prototype rooms");
        Equal(7L, progress.Bosses, "prototype bosses");
        Equal(5, progress.Rank("ammo"), "prototype Deep Pockets rank");
        Equal(3, progress.Rank("projectiles"), "prototype Echo Rounds rank");
        Equal(30f, UpgradeEffects.Default.ShadowBulletChance(progress.Rank("projectiles")), "saved Echo rank uses corrected effect");
        Equal(7, progress.RegenRooms, "prototype healing counter");
        Equal(2, progress.FloorGrants.Count, "prototype floor grants");
        Equal("4c3d1e053d274d7e836a4d66a23e4202", progress.RunKey, "prototype run key");
        Equal(progress.RunKey, progress.StarterGrant, "prototype starter grant");
        string[] serialized = ProgressSave.Serialize(progress);
        Equal(fixture.Length, serialized.Length, "schema field count");
        foreach (string line in fixture.Where(line => !line.StartsWith("floors=", StringComparison.Ordinal)))
            Equal(true, serialized.Contains(line), "preserved field " + line);

        ProgressState restored = ProgressSave.Deserialize(serialized);
        Equal(true, progress.FloorGrants.SetEquals(restored.FloorGrants), "serialized floor grants");
    }

    private static void MissingAndBackupSaves()
    {
        InTemporaryDirectory(directory =>
        {
            string path = Path.Combine(directory, "progress.txt");
            ProgressState progress = ProgressSave.Load(path);
            Equal(0L, progress.Balance, "missing save balance");
            Equal(0, progress.Rank("damage"), "missing save rank");
            Equal(false, File.Exists(path), "loading a missing save creates no file");

            progress.Credit(100);
            ProgressSave.Write(path, progress);
            progress.Credit(25);
            ProgressSave.Write(path, progress);
            Equal(125L, ProgressSave.Load(path).Balance, "primary save preferred");
            Equal(100L, ProgressSave.Load(path + ".bak").Balance, "backup contains previous good save");
            File.Delete(path);
            Equal(100L, ProgressSave.Load(path).Balance, "backup loaded when primary is missing");

            File.WriteAllText(path, "corrupt");
            Throws<InvalidDataException>(() => ProgressSave.Load(path), "corrupt primary locks progress even with valid backup");
            Equal("corrupt", File.ReadAllText(path), "failed load does not overwrite corrupt save");
            Equal(100L, ProgressSave.Load(path + ".bak").Balance, "failed load does not change the backup");
        });
    }

    private static void MalformedAndCorruptSaves()
    {
        var fixture = Prototype();
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(new string[0]), "empty save");
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(fixture.Concat(new[] { "no separator" })), "malformed field");
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(fixture.Concat(new[] { "balance=200" })), "duplicate field");
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(fixture.Take(fixture.Length - 1)), "missing rank field");
        RejectField("version", "2");
        RejectField("balance", "-1");
        RejectField("balance", "9501");
        RejectField("kills", "NaN");
        RejectField("rooms", "9223372036854775808");
        RejectField("rank.ammo", "21");
        RejectField("rank.damage", "4294967296");
        Equal(12, ProgressSave.Deserialize(WithField("regenRooms", "99")).RegenRooms, "legacy healing counter clamp");
    }

    private static void RankValidation()
    {
        var progress = new ProgressState();
        Throws<ArgumentOutOfRangeException>(() => progress.RestoreRank(Ballistics(), -1), "negative rank");
        Throws<ArgumentOutOfRangeException>(() => progress.RestoreRank(Ballistics(), 41), "above-cap rank");
        Equal(0, progress.Rank("damage"), "invalid ranks leave state intact");
        progress.RestoreRank(Ballistics(), 40);
        Equal(40, progress.Rank("damage"), "cap is a valid stored rank");
    }

    private static void FreshRunPreservesProgression()
    {
        ProgressState progress = ProgressSave.Deserialize(Prototype());
        progress.StartRun("new-run");
        Equal("new-run", progress.RunKey, "new run key");
        Equal("", progress.StarterGrant, "starter grant reset");
        Equal(0, progress.FloorGrants.Count, "floor grants reset");
        Equal(0, progress.RegenRooms, "healing counter reset");
        Equal(1370L, progress.Balance, "new run preserves balance");
        Equal(3, progress.Rank("projectiles"), "new run preserves ranks");
        Equal(172L, progress.Kills, "new run preserves lifetime kills");
    }


    private static void ChestProbabilities()
    {
        for (int rank = 0; rank <= 11; ++rank)
        {
            var rolls = Enumerable.Range(0,100);
            Equal(4 * Math.Min(rank,10), rolls.Count(i => ChestRules.Upgrade(1,rank,i) == 2), "quality percent");
            Equal(Math.Min(rank,5), rolls.Count(i => ChestRules.Rainbow(rank,i)), "rainbow percent");
        }
        foreach (int q in new[] {-100,-50,0,1,2,3,4,5,6})
        {
            Equal(q >= 1 && q <= 4 ? q+1 : q, ChestRules.Upgrade(q,1,3), "one tier");
            Equal(q, ChestRules.Upgrade(q,1,4), "exact threshold");
            Equal(q >= 1 && q <= 5, ChestRules.CanConvert(q,false,false,false), "ordinary tier");
        }
    }

    private static void ChestEligibility()
    {
        Equal(true, ChestRules.OrdinarySource(true,false,false), "floor reward");
        Equal(false, ChestRules.OrdinarySource(false,false,false), "other source");
        Equal(false, ChestRules.OrdinarySource(true,true,false), "override");
        Equal(false, ChestRules.OrdinarySource(true,false,true), "manifest");
        Equal(false, ChestRules.CanConvert(3,true,false,false), "special");
        Equal(false, ChestRules.CanConvert(3,false,true,false), "fixed loot");
        Equal(false, ChestRules.CanConvert(3,false,false,true), "quest at open");
    }

    private static void ModeEligibility()
    {
        foreach (FloorKind floor in Enum.GetValues(typeof(FloorKind)))
        foreach (bool standard in new[] {true,false})
        foreach (bool seeded in new[] {true,false})
        foreach (bool rainbow in new[] {true,false})
        {
            var rules = new GameplayRules(floor,standard,seeded,rainbow);
            bool active = standard && !seeded && floor != FloorKind.Unsupported;
            Equal(active,rules.Active,"gameplay");
            Equal(active && floor == FloorKind.Ordinary,rules.Grants,"equipment and keys");
            Equal(rules.Grants && !rainbow,rules.Chests,"loot");
        }
    }

    private static void DuplicateEvents()
    {
        var seen = new OncePerFloor<object>();
        object target = new object();
        Equal(true,seen.First(target),"first");
        Equal(false,seen.First(target),"duplicate");
        Equal(true,seen.First(new object()),"distinct");
        seen.Reset();
        Equal(true,seen.First(target),"next floor");
    }


    private static void RunTransitions()
    {
        var run = new RunLifecycle();
        object keep = new object(), secret = new object(), shortcut = new object();
        Equal(Arrival.Waiting, run.Enter(null), "no floor");
        Equal(Arrival.Fresh, run.Enter(keep), "Breach start");
        Equal(Arrival.SameFloor, run.Enter(keep), "revive or player replacement");
        Equal(Arrival.NextFloor, run.Enter(secret), "secret floor");
        Equal(false, run.Owns(keep), "old floor");
        run.LeaveRun();
        Equal(Arrival.Fresh, run.Enter(shortcut), "shortcut restart");
        run.LeaveRun();
        run.Generating(keep,true);
        Equal(Arrival.Waiting, run.Enter(keep), "wait for native consumables");
        Equal(false, run.Restored(secret), "unrelated restore");
        Equal(true, run.Restored(keep), "matching restore");
        Equal(false, run.Restored(keep), "duplicate completion");
        Equal(Arrival.Resume, run.Enter(keep), "continue from menu");
        Equal(Arrival.SameFloor, run.Enter(keep), "consume restore once");
        run.Generating(secret,true);
        run.Generating(shortcut,false);
        Equal(Arrival.Fresh, run.Enter(shortcut), "abandoned restore");
        run.LeaveRun();
        Equal(false,run.Owns(shortcut),"death and return");
    }

    private static void StarterCatalog()
    {
        var state = ProgressSave.Deserialize(Prototype());
        var upgrade = UpgradeCatalog.All.Single(u => u.Id=="starting");
        int[] ids = {15,240,115};
        string[] names = {"AK-47","AK-47 + Crutch","AK-47 + Crutch + Ballot"};
        for (int rank=1;rank<=3;rank++)
        {
            state.RestoreRank(upgrade,rank);
            state.Arrive(Arrival.Fresh,true,false,5);
            Equal((1<<rank)-1,state.PendingStarter,"cumulative slots");
            Equal(names[rank-1],new ShopQuote(state,upgrade,1,5,true).Current,"fixed gear");
            for (int i=0;i<rank;i++)
            {
                int part = 1<<i;
                Equal(ids[i],Grants.Pickup(part,state.LegacyStarter),"native ID");
                Equal(true,Grants.Starter(state,part,() => true),"deliver");
                Equal(false,Grants.Starter(state,part,UnexpectedSave),"no duplicate");
            }
            Equal(state.RunKey,state.StarterGrant,"completed grant");
        }
    }

    private static void StarterMigration()
    {
        var state = ProgressSave.Deserialize(Prototype());
        state.RestoreRank(UpgradeCatalog.All.Single(u => u.Id=="starting"),3);
        state.Arrive(Arrival.Fresh,true,false);
        Grants.Starter(state,1,() => true);
        var lines = ProgressSave.Serialize(state);
        var old = ProgressSave.Deserialize(lines.Where(x => !x.StartsWith("starterCatalog=")));
        old.Arrive(Arrival.Resume,true,false);
        Equal(6,old.PendingStarter,"keep completed slot");
        Equal(134,Grants.Pickup(2,old.LegacyStarter),"prior pending catalog");
        Grants.Starter(old,2,() => true);
        old = ProgressSave.Deserialize(ProgressSave.Serialize(old));
        Equal(131,Grants.Pickup(4,old.LegacyStarter),"prior catalog across saves");
        old.Arrive(Arrival.Fresh,true,false);
        Equal(7,old.PendingStarter,"new run");
        Equal(false,old.LegacyStarter,"switch automatically");
        var current = ProgressSave.Deserialize(lines);
        current.Arrive(Arrival.Resume,true,false);
        Equal(6,current.PendingStarter,"partial current grant");
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(lines.Where(
            x => !x.StartsWith("pendingStarter="))),"missing slot mask");
        Equal(240,Grants.Pickup(2,current.LegacyStarter),"new pending catalog");
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(lines.Select(
            x => x.StartsWith("starterCatalog=") ? "starterCatalog=3" : x)),"unknown catalog");
    }

    private static void GrantRetries()
    {
        var state = ProgressSave.Deserialize(Prototype());
        state.StartRun("fresh");
        state.PendingStarter = Grants.StarterMask(1,true);
        Equal(15,Grants.StarterMask(3,true),"all three items and armor");
        Equal(false,Grants.Starter(state,1,() => false),"missing item");
        Equal(true,Grants.Starter(state,Grants.Armor,() => true),"independent armor");
        Equal("",state.StarterGrant,"partial is not complete");
        Throws<IOException>(() => Grants.Starter(state,1,() => { throw new IOException(); }),"delivery exception");
        Equal(1,state.PendingStarter,"failed delivery retained");
        state = ProgressSave.Deserialize(ProgressSave.Serialize(state));
        Equal(false,Grants.Starter(state,Grants.Armor,UnexpectedSave),"no second armor");
        Equal(true,Grants.Starter(state,1,() => true),"item retry");
        Equal(state.RunKey,state.StarterGrant,"all parts confirmed");
        Equal(false,Grants.Floor(state,"fresh:2:1",() => false),"failed keys");
        Equal(true,Grants.Floor(state,"fresh:2:1",() => true),"key retry");
        InTemporaryDirectory(directory => {
            string path = Path.Combine(directory,"progress");
            File.WriteAllText(path,"block subdirectory");
            Throws<IOException>(() => ProgressSave.Write(Path.Combine(path,"bad"),state),"write failed after delivery");
            Equal(false,Grants.Floor(state,"fresh:2:1",UnexpectedSave),"live receipt");
            Equal(false,Grants.Starter(state,1,UnexpectedSave),"live starter receipt");
            File.Delete(path);
            ProgressSave.Write(path,state);
            var saved = ProgressSave.Load(path);
            Equal(false,Grants.Floor(saved,"fresh:2:1",UnexpectedSave),"persisted receipt");
            Equal(true,Grants.Floor(saved,"fresh:4:1",() => true),"secret tileset");
        });
    }

    private static void PendingGrantCompatibility()
    {
        Equal(0,ProgressSave.Deserialize(Prototype()).PendingStarter,"prototype");
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(Prototype().Concat(new[] {"pendingStarter=1"})),
            "cannot be complete and pending");
        foreach (string value in new[] {"-1","2","16","4294967296"})
            Throws<InvalidDataException>(() => ProgressSave.Deserialize(WithField("starter","").Concat(
                new[] {"pendingStarter=" + value})),"unowned or invalid grant");
        var state = ProgressSave.Deserialize(Prototype());
        state.PendingStarter = 1;
        state.StartRun("another");
        Equal(0,state.PendingStarter,"pending belongs to one run");
    }

    private static void CoopEconomy()
    {
        foreach (var factor in new[] {UpgradeEffects.Default.EnemyMoney(1),UpgradeEffects.Default.EnemyMoney(20),
                                      UpgradeEffects.Default.ShopPrice(1),UpgradeEffects.Default.ShopPrice(10)})
        {
            Near(factor,UpgradeEffects.EconomyFactor(true,factor),"solo");
            Near(factor,UpgradeEffects.EconomyFactor(true,factor) *
                UpgradeEffects.EconomyFactor(false,factor),"shared economy");
        }
    }

    private static void WoundedResume()
    {
        Near(.5f,Grants.RestoredHealth(.5f,8),"wounded");
        Near(6.5f,Grants.RestoredHealth(6.5f,8),"above vanilla maximum");
        Near(4,Grants.RestoredHealth(6.5f,4),"new maximum");
        Near(0,Grants.RestoredHealth(0,8),"no revival");
    }


    private static void SnapshotReceipts()
    {
        var state = ProgressSave.Deserialize(Prototype());
        string run = state.RunKey;
        Equal(true,state.Arrive(Arrival.Resume,true,false),"accept native departure inventory");
        Equal(run,state.RunKey,"resume identity");
        Equal(run,state.StarterGrant,"retain starter receipt");
        Equal(0,state.PendingStarter,"no implicit starter replay");
        Equal(0,state.FloorGrants.Count,"ignore later floor receipts");
        Equal(7,state.RegenRooms,"preserve healing counter");
        Equal(true,Grants.Floor(state,run+":1:1",() => true),"destination keys");
        Equal(false,state.Arrive(Arrival.SameFloor,true,false),"no second reset");
        Equal(false,Grants.Floor(state,run+":1:1",UnexpectedSave),"destination keys once");
        state.Arrive(Arrival.Fresh,true,true);
        Equal(9,state.PendingStarter,"fresh robot starter and armor");
        state.Arrive(Arrival.NextFloor,true,true);
        Equal(9,state.PendingStarter,"pending beyond one floor");
        state.Arrive(Arrival.Fresh,true,false);
        Equal(1,state.PendingStarter,"restart without armor");
        state.Arrive(Arrival.Fresh,false,true);
        Equal(0,state.PendingStarter,"special floor");
        state.RunKey = "";
        state.Arrive(Arrival.Resume,true,true);
        Equal(32,state.RunKey.Length,"repair missing run identifier");
        Equal(0,state.PendingStarter,"no inferred grants after recovery");
        Equal(1370L,state.Balance,"wallet preserved");
    }


    private static void SettingBounds()
    {
        foreach (float value in new[] {float.NaN,float.PositiveInfinity,float.NegativeInfinity})
        {
            Near(1,Scaling.Income(value),"income fallback");
            Near(1,Scaling.Prices(value),"price fallback");
            Near(1,new UpgradeEffects(value).Scale,"effect fallback");
            Near(3,Scaling.Seconds(value),"time fallback");
        }
        foreach (string text in new[] {null,"","not numeric","NaN","Infinity","-Infinity","1,5"})
            Near(3,Scaling.Number(text,3),"missing or invalid number");
        Near(1.25f,Scaling.Number("1.25",1),"invariant parsing");
        Near(.1f,Scaling.Income(-4),"legacy income floor");
        Near(10,Scaling.Income(20),"income ceiling");
        Near(.25f,Scaling.Prices(-1),"cost floor");
        Near(10,Scaling.Prices(20),"cost ceiling");
        Near(.25f,new UpgradeEffects(0).Scale,"effect floor");
        Near(5,new UpgradeEffects(6).Scale,"effect ceiling");
        Near(1,Scaling.Seconds(-1),"minimum seconds");
        Near(10,Scaling.Seconds(11),"maximum seconds");
        Equal("Rewards",Scaling.Hud(null),"missing HUD");
        Equal("Rewards",Scaling.Hud("bad"),"invalid HUD");
        Equal("Hidden",Scaling.Hud("hidden"),"HUD case");
        Equal("Always",Scaling.Hud("Always"),"always HUD");
    }

    private static void ScaledStats()
    {
        foreach (float scale in new[] {.25f,.5f,1f,1.25f,2f,5f})
        {
            var e = new UpgradeEffects(scale);
            Near(1 + 2*scale,e.Damage(40),"damage");
            Near(1 + scale,e.FireRate(20),"fire");
            Near(1 / (1+scale),e.ReloadTime(20),"reload speed contribution");
            Near(1 + .6f*scale,e.MovementSpeed(20),"speed");
            Near(Math.Max(.1f,1-.4f*scale),e.Spread(10),"spread");
            Near(1 + .5f*scale,e.BossDamage(10),"boss damage");
            Near(1 + 2*scale,e.EnemyMoney(20),"money");
            Near(1 + 2*scale,e.MagazineCapacity(20),"magazine");
            Near(Math.Max(.1f,1-.3f*scale),e.ShopPrice(10),"shop floor");
            Near(1,e.ReloadTime(0),"unmodified reload");
            Near(1,e.ShopPrice(0),"unmodified shop");
            Near(1,e.Damage(0),"unmodified damage");
            foreach (float factor in new[] {e.EnemyMoney(20),e.ShopPrice(10)})
                Near(factor,UpgradeEffects.EconomyFactor(true,factor) *
                    UpgradeEffects.EconomyFactor(false,factor),"one team modifier");
        }
    }

    private static void DiscreteBenefits()
    {
        var small = new UpgradeEffects(.25f);
        var big = new UpgradeEffects(5);
        for (int i=1; i<=5; ++i)
        {
            Equal(i,UpgradeEffects.Default.Hearts(i),"default hearts");
            Equal(2*i,UpgradeEffects.Default.Armor(i),"default armor");
            Equal(14-2*i,UpgradeEffects.Default.HealingInterval(i),"default medic");
        }
        Equal(0,small.Keys(0),"no free keys");
        Equal(1,small.Keys(2),"minimum key");
        Equal(1,small.Hearts(1),"minimum heart");
        Equal(1,small.Armor(1),"minimum armor");
        Equal(3,small.Armor(5),"half rounds up");
        Equal(13,small.HealingInterval(1),"minimum healing benefit");
        Equal(25,big.Hearts(5),"max hearts");
        Equal(50,big.Armor(5),"max armor");
        Equal(10,big.Keys(2),"max keys");
        Equal(2,big.HealingInterval(5),"safe interval");
        Equal(2,new UpgradeEffects(.75f).Keys(2),"1.5 keys");
        Equal(2,UpgradeEffects.Default.Keys(2),"default keys");
    }

    private static void BonusOdds()
    {
        var small = new UpgradeEffects(.25f);
        var big = new UpgradeEffects(5);
        Near(2.5f,small.ShadowBulletChance(1),"fractional points");
        Near(100,big.ShadowBulletChance(5),"echo capped");
        Near(100,big.TreasureChance(10),"treasure capped");
        Near(25,big.RainbowChance(5),"rainbow maximum");
        Equal(true,ChestRules.Rainbow(1,.249,small),"fractional rainbow");
        Equal(false,ChestRules.Rainbow(1,.25,small),"exclusive threshold");
        Equal(2,ChestRules.Upgrade(1,10,99.999,big),"guaranteed tier");
        Equal(5,ChestRules.Upgrade(5,10,0,big),"quality ceiling");
        Equal(1,ChestRules.Upgrade(1,1,1,small),"treasure threshold");
    }

    private static void PriceAndRewardRules()
    {
        foreach (var u in UpgradeCatalog.All)
            for (int i=0;i<u.Cap;i++) Equal(u.Cost(i),Scaling.Price(u,i,1),"default price");
        var state = new ProgressState();
        state.Credit(100);
        Equal(22L,Scaling.Price(Ballistics(),0,.5f),"22.5 ties to even");
        Equal(450L,Scaling.Price(Ballistics(),0,10),"maximum");
        Equal(11L,Scaling.Price(Ballistics(),0,.25f),"minimum");
        Equal(false,state.TryPurchase(Ballistics(),UnexpectedSave,10),"too expensive");
        Equal(false,state.TryPurchase(Ballistics(),() => false,.5f),"failed discounted purchase");
        Equal(100L,state.Balance,"discount rollback");
        Equal(true,state.TryPurchase(Ballistics(),() => true,.5f),"discount applied");
        Equal(78L,state.Balance,"quoted price charged");
        Equal(1,state.Rank("damage"),"rank retained");
        Equal(0,state.Earn(1,.25f),"bank partial");
        Equal(2,state.Earn(1,2.5f),"bank another half");
        Equal(4,state.Earn(3,1.25f),"scaled room with carry");
        Equal(450,state.Earn(45,10),"scaled boss");
    }

    private static void RunScalePersistence()
    {
        var state = ProgressSave.Deserialize(Prototype());
        var tracker = new RunLifecycle();
        var first = new object();
        tracker.Generating(first,false,2);
        state.Arrive(tracker.Enter(first),true,false,tracker.Effects.Scale);
        tracker.Generating(new object(),false,5);
        Near(2,tracker.Effects.Scale,"unchanged between floors");
        var copy = ProgressSave.Deserialize(ProgressSave.Serialize(state));
        var resumed = new RunLifecycle();
        resumed.Generating(first,true,5,copy.RunEffect);
        Near(2,resumed.Effects.Scale,"saved effect before chest generation");
        resumed.Restored(first);
        copy.Arrive(resumed.Enter(first),true,false,resumed.Effects.Scale);
        resumed.LeaveRun();
        resumed.Generating(first,false,5);
        Near(5,resumed.Effects.Scale,"restart adopts change");
        Equal(1370L,copy.Balance,"wallet unaffected");
        foreach (var upgrade in UpgradeCatalog.All)
            Equal(state.Rank(upgrade.Id),copy.Rank(upgrade.Id),"unchanged ranks");
        Near(1,ProgressSave.Deserialize(Prototype()).RunEffect,"old save");
        Near(1,ProgressSave.Deserialize(Prototype().Concat(new[]{"runEffect=NaN"})).RunEffect,"invalid scale");
    }

    private static void ShopPreviews()
    {
        var e = new UpgradeEffects(1.5f);
        string[] expected = {"+7.5% damage","+7.5% fire rate","6.98% shorter reload time",
            "+2 hearts / +3 Robot armor","+4.5% movement speed","6% less spread","+7.5% boss damage",
            "+15 pts echo chance","Unlocked","+15% enemy money","+15% magazine capacity",
            "Unlocked","Every 11 combat rooms","+2 keys per floor","4.5% off ordinary shop prices",
            "6% chance","1.5% rainbow chance","AK-47"};
        for (int i=0;i<expected.Length;i++)
        {
            var u = UpgradeCatalog.All[i];
            Equal("Locked",e.Bonus(u,0),"locked " + u.Id);
            Equal(expected[i],e.Bonus(u,1),"rank one " + u.Id);
            if (u.Id=="starting" || u.Id=="boss" || u.Id=="infinite")
                Equal(UpgradeEffects.Default.Bonus(u,u.Cap),new UpgradeEffects(5).Bonus(u,u.Cap),"fixed unlock");
        }
    }

    private static Upgrade Ballistics() { return UpgradeCatalog.All.Single(upgrade => upgrade.Id == "damage"); }

    private static bool UnexpectedSave() { throw new Exception("Rejected purchase attempted to save"); }

    private static string[] Prototype()
    {
        return File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "prototype-schema-v1.txt"));
    }

    private static string[] WithField(string field, string value)
    {
        return Prototype().Select(line => line.StartsWith(field + "=", StringComparison.Ordinal) ? field + "=" + value : line).ToArray();
    }

    private static void RejectField(string field, string value)
    {
        Throws<InvalidDataException>(() => ProgressSave.Deserialize(WithField(field, value)), "reject " + field + "=" + value);
    }

    private static void InTemporaryDirectory(Action<string> test)
    {
        string directory = Path.Combine(Path.GetTempPath(), "GungeonLegacy-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try { test(directory); }
        finally { Directory.Delete(directory, true); }
    }

    private static void Equal<T>(T expected, T actual, string message)
    {
        if (!object.Equals(expected, actual))
            throw new Exception(string.Format("{0}: expected {1}, got {2}", message, expected, actual));
    }

    private static void Near(float expected, float actual, string message)
    {
        if (!(Math.Abs(expected - actual) <= .000001f))
            throw new Exception(string.Format("{0}: expected {1}, got {2}", message, expected, actual));
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception(message + ": expected " + typeof(T).Name);
    }
}
