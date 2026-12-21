// Switches off UUVR's own VR UI (its VrUiManager) before it starts.
// On this game it does nothing useful (UI Patch Mode = None, and this mod puts every menu into VR
// itself - see UiToWorld), but its setup looks up a component by name, which now and then hits an
// interop object that has already been garbage collected and crashes the game on startup
// (AccessViolationException in VrUiManager.SetUpUi). With Start / Update / OnSettingChanged
// skipped, that code never runs. Can be turned off with [Comfort] Disable UUVR UI = false.
using System;
using System.Reflection;
using HarmonyLib;

namespace MoonXrStarter
{
    internal static class UuvrUiGuard
    {
        private static bool _patched;

        /// <summary>Called from Plugin.Load: patches now if UUVR is loaded, else as soon as it loads.</summary>
        internal static void Install()
        {
            try
            {
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) TryPatch(a);
                if (!_patched) AppDomain.CurrentDomain.AssemblyLoad += (_, e) => TryPatch(e.LoadedAssembly);
            }
            catch (Exception e) { Plugin.L.LogWarning("UUVR UI guard: could not install: " + e.Message); }
        }

        private static void TryPatch(Assembly a)
        {
            if (_patched) return;
            try
            {
                var t = a.GetType("Uuvr.VrUi.VrUiManager", false);
                if (t == null) return;
                _patched = true;
                var h = new Harmony("claude.moonxrstarter.uuvrui");
                var skip = new HarmonyMethod(typeof(UuvrUiGuard).GetMethod(nameof(Skip), BindingFlags.Static | BindingFlags.NonPublic));
                const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                int n = 0;
                foreach (var name in new[] { "Start", "Update", "OnSettingChanged" })
                {
                    var m = t.GetMethod(name, I, null, Type.EmptyTypes, null);
                    if (m == null) { Plugin.L.LogWarning("UUVR UI guard: VrUiManager." + name + " not found"); continue; }
                    h.Patch(m, prefix: skip);
                    n++;
                }
                Plugin.L.LogMessage($"UUVR UI guard: UUVR's own VR UI switched off ({n} of 3 methods) - this mod shows the menus itself");
            }
            catch (Exception e) { Plugin.L.LogWarning("UUVR UI guard: could not patch: " + e.Message); }
        }

        private static bool Skip() => false;   // don't run UUVR's method
    }
}
