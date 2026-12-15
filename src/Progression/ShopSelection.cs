using System;
using System.Collections.Generic;

namespace GungeonLegacy {
    internal enum PurchaseState { Ready, Short, Maxed, Unavailable }

    // Shared by the native view and the fallback. Transactions stay in ProgressState.
    internal sealed class ShopQuote {
        internal readonly int Rank;
        internal readonly long Price;
        internal readonly string Current, Next;
        internal readonly PurchaseState State;

        internal ShopQuote(ProgressState progress, Upgrade u, float cost, float effect, bool available) {
            Rank=progress.Rank(u.Id);
            bool full=Rank>=u.Cap;
            var preview=new UpgradeEffects(effect);
            Current=preview.Bonus(u,Rank);
            Next=full ? "Fully upgraded" : preview.Bonus(u,Rank+1);
            Price=full ? 0 : Scaling.Price(u,Rank,cost);
            State=!available ? PurchaseState.Unavailable : full ? PurchaseState.Maxed :
                  progress.Balance<Price ? PurchaseState.Short : PurchaseState.Ready;
        }
    }

    internal sealed class ShopSelection {
        internal const int Rows=6;
        internal static readonly string[] Groups={"Combat","Utility","Fortune"};
        private readonly List<Upgrade> items=new List<Upgrade>();
        internal int Group { get; private set; }
        internal int Index { get; private set; }
        internal int First { get; private set; }
        internal int Count { get { return items.Count; } }
        internal Upgrade Selected { get { return items[Index]; } }
        internal Upgrade At(int row) { return items[First+row]; }

        internal ShopSelection() { Switch(0); }
        internal void Switch(int group) {
            Group=(group+Groups.Length)%Groups.Length;
            First=Index=0;
            items.Clear();
            foreach(var u in UpgradeCatalog.All) if(u.Group==Groups[Group]) items.Add(u);
        }
        internal void Select(int index) {
            Index=Math.Max(0,Math.Min(index,items.Count-1));
            First=Math.Max(Index-Rows+1,Math.Min(First,Index));
        }
    }

    internal sealed class PurchaseGate {
        private float readyAt;
        private bool armed;
        internal void Reset(float now) { readyAt=now+.3f; armed=false; }
        internal bool Accept(float now,bool held,bool pressed) {
            if(!held && !pressed) armed=true;
            if(!pressed) return false;
            bool accepted=armed && now>=readyAt;
            armed=false;
            if(accepted) readyAt=now+.35f;
            return accepted;
        }
    }
}
