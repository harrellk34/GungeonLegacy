using System;
using BepInEx;
using BepInEx.Bootstrap;
#if GUNFIG
using System.Collections.Generic;
using BepInEx.Configuration;
using Gunfiguration;
#endif

namespace GungeonLegacy {
public sealed partial class Legacy {
    private void Start() {
#if GUNFIG
        PluginInfo plugin;
        if (Chainloader.PluginInfos.TryGetValue("pretzel.etg.gunfig",out plugin) &&
            plugin.Metadata.Version >= new Version(1,2,0) &&
            Chainloader.PluginInfos.ContainsKey("etgmodding.etg.mtgapi")) {
            try { SettingsMenu.Schedule(this); return; }
            catch (Exception error) { Logger.LogWarning("Menu scheduling failed: " + error); }
        }
#endif
        Logger.LogInfo("Using BepInEx settings without Gunfiguration.");
    }

#if GUNFIG
    // Keep optional assembly types off Legacy so the same DLL loads without them.
    private static class SettingsMenu {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        internal static void Schedule(Legacy mod) {
            ETGModMainBehaviour.WaitForGameManagerStart(delegate(GameManager manager) {
                if (mod == null || mod.shuttingDown) return;
                try { Register(mod); }
                catch (Exception error) { mod.Logger.LogError("Gunfiguration unavailable; using BepInEx settings: " + error); }
            });
        }

        private static string ProfilePrefix() {
            // Gunfig stores pages under SaveManager.SavePath, shared by all mod profiles.
            uint hash = 2166136261;
            foreach (char c in Paths.ConfigPath.ToUpperInvariant()) hash = unchecked((hash ^ c) * 16777619);
            return hash.ToString("x8",Inv) + "_";
        }

        private static void Register(Legacy mod) {
            var menu = Gunfig.Get("Gungeon Legacy");
            string id = ProfilePrefix();
            var multipliers = new List<string> {"0.25","0.5","0.75","1","1.25","1.5","2","3","5","10"};
            menu.AddLabel("Progression");
            Numeric(id+"income",mod.rewardScale,Scaling.Income,multipliers,
                "Shard income","Applies to new rewards. Minimum one shard.");
            Numeric(id+"cost",mod.priceScale,Scaling.Prices,multipliers,
                "Upgrade cost","Changes future purchases only.");
            Numeric(id+"effect",mod.effectScale,Scaling.Effect,multipliers.GetRange(0,9),
                "Upgrade effectiveness","Applies on your next fresh run, including Quick Restart.");
            menu.AddLabel("Display and testing");
            string hud = id+"hud";
            var modes = new List<string> {"Rewards","Always","Hidden"};
            string initial = mod.hudEnabled.Value ? mod.hudMode.Value : "Hidden";
            Action<string,string> setHud = delegate(string key,string value) {
                mod.hudMode.Value = Scaling.Hud(value);
                mod.hudEnabled.Value = true;
            };
            menu.AddScrollBox(hud,modes.WithDefault(modes.IndexOf(initial)),"Shard HUD",setHud,
                null,Gunfig.Update.OnConfirm);
            setHud(hud,menu.Value(hud));
            Numeric(id+"duration",mod.duration,Scaling.Seconds,
                new List<string> {"1","2","3","4","5","6","7","8","9","10"},
                "Notification seconds","Duration of new room and boss notices.");
            string debug = id+"diagnostics";
            menu.AddToggle(debug,mod.diagnostics.Value,"Diagnostic logging",
                delegate(string key,string value) { mod.diagnostics.Value = value == "1"; },Gunfig.Update.OnConfirm);
            mod.diagnostics.Value = menu.Enabled(debug);
            menu.AddButton(id+"reset","Restore defaults (confirm to apply)",Reset);
            mod.Logger.LogInfo("Registered Gungeon Legacy settings with Gunfiguration.");
        }

        // FullInspector scans all field types at startup. Capturing the menu
        // in a closure would require Gunfig even when the plugin is absent.
        private static void Reset(string key,string value) {
            var menu = Gunfig.Get("Gungeon Legacy");
            string id = ProfilePrefix();
            menu.SetPendingValue(id+"income","1");
            menu.SetPendingValue(id+"cost","1");
            menu.SetPendingValue(id+"effect","1");
            menu.SetPendingValue(id+"hud","Rewards");
            menu.SetPendingValue(id+"duration","3");
            menu.SetPendingValue(id+"diagnostics","0");
        }

        private static void Numeric(string key,ConfigEntry<float> entry,Func<float,float> validate,
                                    List<string> choices,string label,string help) {
            var menu = Gunfig.Get("Gungeon Legacy");
            var options = new List<string>(choices);
            string initial = entry.Value.ToString("R",Inv);
            if (!options.Contains(initial)) options.Add(initial);
            var info = new List<string>();
            foreach (string option in options) info.Add(help);
            Action<string,string> apply = delegate(string name,string value) {
                entry.Value = validate(Scaling.Number(value,(float)entry.DefaultValue));
            };
            menu.AddScrollBox(key,options.WithDefault(options.IndexOf(initial)),label,apply,info,Gunfig.Update.OnConfirm);
            apply(key,menu.Value(key));
        }
    }
#endif
}
}
