using System;
using UnityEngine;

namespace GungeonLegacy {
public sealed partial class Legacy {
    private static readonly int[] StarterItems = {15,134,131};
    private float nextGrant;

    private void GrantFloor(GameManager g, PlayerController p) {
        nextGrant = Time.realtimeSinceStartup + 5;
        string key = progress.RunKey + ":" + ((int)g.Dungeon.tileIndices.tilesetId).ToString(Inv)
            + ":" + g.CurrentFloor.ToString(Inv);
        int keys = run.Effects.Keys(Rank("keys"));
        bool changed = false;
        if (keys > 0 && !progress.FloorGrants.Contains(key)) {
            try {
                changed = Grants.Floor(progress,key,delegate {
                    var shared = p.carriedConsumables;
                    int total = shared.KeyBullets + keys;
                    // The native setter updates the backing field before notifying the HUD.
                    try { shared.KeyBullets = total; }
                    catch (Exception error) {
                        if (shared.KeyBullets != total) throw;
                        Logger.LogWarning("Keys delivered but notification failed: " + error);
                    }
                    return shared.KeyBullets == total;
                });
                if (changed) DebugLog("Floor keys +" + keys + " total=" + p.carriedConsumables.KeyBullets);
                else Logger.LogWarning("Key delivery pending; will retry");
            } catch (Exception error) { Logger.LogWarning("Key delivery pending: " + error); }
        }

        if (progress.PendingStarter != 0 && Alive(p) && p.CurrentRoom != null && p.inventory != null) {
            for (int part = 1; part <= Grants.Armor; part <<= 1) {
                if ((progress.PendingStarter & part) == 0) continue;
                try {
                    if (Grants.Starter(progress,part,delegate { return Deliver(p,part); })) {
                        changed = true;
                        DebugLog("Delivered starter part=" + part + " remaining=" + progress.PendingStarter);
                    } else Logger.LogWarning("Starter part " + part + " pending; will retry");
                } catch (Exception error) {
                    Logger.LogWarning("Starter part " + part + " pending: " + error);
                }
            }
        }
        if (changed) { dirty = true; Save(); }
        if (progress.PendingStarter == 0 && (keys == 0 || progress.FloorGrants.Contains(key)))
            nextGrant = float.PositiveInfinity;
    }

    private bool Deliver(PlayerController p, int part) {
        if (part == Grants.Armor) {
            if (p.characterIdentity != PlayableCharacters.Robot) return false;
            var hp = p.healthHaver;
            float total = hp.Armor + run.Effects.Armor(Rank("health"));
            try { hp.Armor = total; }
            catch (Exception error) {
                if (hp.Armor != total) throw;
                Logger.LogWarning("Armor delivered but notification failed: " + error);
            }
            return hp.Armor == total;
        }
        int id = StarterItems[part == 1 ? 0 : part == 2 ? 1 : 2];
        var item = PickupObjectDatabase.GetById(id);
        if (item == null || item.gameObject == null) return false;
        // GivePrefabToPlayer returns void. Random-gun characters get a native
        // ChangeToRandomGun instead of the requested gun.
        bool randomGun = id == StarterItems[0] && p.CharacterUsesRandomGuns;
        try { LootEngine.GivePrefabToPlayer(item.gameObject,p); }
        catch (Exception error) {
            if (randomGun || !p.HasPickupID(id)) throw;
            Logger.LogWarning("Pickup present after delivery exception: " + error);
        }
        return randomGun || p.HasPickupID(id);
    }
}
}
