// Easier-to-hit targets.
//
// Research machine: when you point just off its intake, nearby directions are tried too
// ([Motion Controls] Research Aim Assist, in degrees).
//
// Vehicles on [Motion Controls] Aim Assist Vehicles (the motorbike): the game looks for a vehicle
// straight ahead of its own camera, and a bike is a thin target. While you're on foot and your
// right-hand laser or your head points close to one of these vehicles (within Aim Assist Radius
// of its middle, up to 5 m away), the game camera is turned to look straight at it just for the
// game's own vehicle check, then put back - so the "get on" prompt comes up much more easily.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class AimAssist
    {
        // ---------------------------------------------------------------- research machine
        // The game's research machine check (MoonResearchLabInteraction.Aim, run from your hand)
        // finds the intake you point at. When it finds nothing, it is asked again with the aim
        // turned a few degrees around where you point (two rings of 8 directions, up to Research
        // Aim Assist degrees out); the first direction that hits counts. Nothing of the game's own
        // is changed - its shared values must not be touched (that crashed the game).
        private static bool _labRetrying, _labBroken;
        private static int _labLogs;
        private static readonly Vector2[] Dirs =
        {
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
            new Vector2(0.71f, 0.71f), new Vector2(-0.71f, 0.71f), new Vector2(0.71f, -0.71f), new Vector2(-0.71f, -0.71f),
        };

        internal static void Tick() { }

        private static void LabAimPost(MoonCleaners.MoonResearchLabInteraction __instance, MoonCleaners.MoonWorld __0, ref int __1, ref int __2, ref bool __result)
        {
            if (__result || _labRetrying || _labBroken || __instance == null) return;
            float cone = Plugin.ResearchAimAssist.Value;
            if (cone <= 0.1f || !Plugin.MotionControlsEnabled.Value) return;
            var cam = Camera.main;
            if (cam == null) return;
            var tr = cam.transform;
            var baseRot = tr.rotation;
            _labRetrying = true;
            try
            {
                for (int ring = 1; ring <= 2; ring++)
                {
                    float ang = cone * ring / 2f;
                    foreach (var d in Dirs)
                    {
                        tr.rotation = baseRot * Quaternion.Euler(-d.y * ang, d.x * ang, 0f);
                        int lab, input;
                        if (__instance.Aim(__0, out lab, out input))
                        {
                            __1 = lab; __2 = input; __result = true;
                            if (_labLogs < 5) { _labLogs++; Plugin.L.LogInfo($"Aim assist: research machine found {ang:F1} degrees off where you point"); }
                            return;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                _labBroken = true;
                Plugin.L.LogWarning("Aim assist: research machine part switched off: " + (e.InnerException ?? e).Message);
            }
            finally
            {
                try { tr.rotation = baseRot; } catch { }
                _labRetrying = false;
            }
        }

        // ---------------------------------------------------------------- vehicles
        private static readonly List<MoonCleaners.MoonPrototypeVehicle> _vehicles = new List<MoonCleaners.MoonPrototypeVehicle>();
        private static readonly Dictionary<IntPtr, Vector3> _localCentre = new Dictionary<IntPtr, Vector3>();
        private static float _nextVehFind;
        private static string _vehRaw; private static string[] _vehNames = new string[0];
        private static Transform _turned; private static Quaternion _turnedFrom;
        private static bool _vehBroken;
        private static int _assistLogs;
        private static PropertyInfo _placing;

        public static void Install(Harmony h)
        {
            try
            {
                var t = AccessTools.TypeByName("MoonCleaners.MoonPrototypeEquipment");
                var upd = t != null ? AccessTools.Method(t, "Update") : null;
                if (upd == null) { Plugin.L.LogWarning("Aim assist: equipment system not found"); return; }
                _placing = AccessTools.Property(t, "IsPlacing");
                h.Patch(upd, prefix: new HarmonyMethod(typeof(AimAssist).GetMethod(nameof(EquipPre), BindingFlags.Static | BindingFlags.NonPublic)),
                             postfix: new HarmonyMethod(typeof(AimAssist).GetMethod(nameof(EquipPost), BindingFlags.Static | BindingFlags.NonPublic)));
                Plugin.L.LogMessage("Aim assist: installed for vehicles");
                var lt = AccessTools.TypeByName("MoonCleaners.MoonResearchLabInteraction");
                var aim = lt != null ? AccessTools.Method(lt, "Aim") : null;
                if (aim != null)
                {
                    h.Patch(aim, postfix: new HarmonyMethod(typeof(AimAssist).GetMethod(nameof(LabAimPost), BindingFlags.Static | BindingFlags.NonPublic)));
                    Plugin.L.LogMessage("Aim assist: installed for the research machine");
                }
                else Plugin.L.LogWarning("Aim assist: research machine aim not found");
            }
            catch (Exception e) { Plugin.L.LogWarning("Aim assist: install failed: " + e.Message); }
        }

        private static bool Wanted(string name)
        {
            string raw = Plugin.AimAssistVehicles.Value ?? "";
            if (raw != _vehRaw)
            {
                _vehRaw = raw;
                var l = new List<string>();
                foreach (var p in raw.Split(',')) { var x = p.Trim(); if (x.Length > 0) l.Add(x); }
                _vehNames = l.ToArray();
            }
            foreach (var n in _vehNames) if (name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static Vector3 Centre(MoonCleaners.MoonPrototypeVehicle v)
        {
            var tr = v.transform;
            if (!_localCentre.TryGetValue(v.Pointer, out var lc))
            {
                // The middle of the vehicle's visible model, kept in its own space (it moves).
                bool any = false; Bounds b = default;
                foreach (var r in v.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                lc = any ? tr.InverseTransformPoint(b.center) : new Vector3(0f, 0.6f, 0f);
                _localCentre[v.Pointer] = lc;
            }
            return tr.TransformPoint(lc);
        }

        private static bool Near(Vector3 o, Vector3 dir, Vector3 c, float radius, out float perp)
        {
            perp = float.MaxValue;
            Vector3 v = c - o;
            float t = Vector3.Dot(v, dir);
            if (t < 0.2f || t > 5f) return false;
            perp = (v - dir * t).magnitude;
            return perp <= radius;
        }

        private static void EquipPre(object __instance)
        {
            _turned = null;
            if (_vehBroken || !XrStarter.Started || !Plugin.MotionControlsEnabled.Value || Plugin.AimAssistRadius.Value <= 0f) return;
            try
            {
                if (VehicleView.InVehicle) return;   // driving
                if (_placing != null && __instance != null && _placing.GetValue(__instance) is bool p && p) return;
                if (Time.unscaledTime >= _nextVehFind)
                {
                    _nextVehFind = Time.unscaledTime + 2f;
                    _vehicles.Clear();
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MoonCleaners.MoonPrototypeVehicle>()))
                    {
                        var v = o.TryCast<MoonCleaners.MoonPrototypeVehicle>();
                        if (v != null && v.gameObject.scene.IsValid() && Wanted(v.gameObject.name)) _vehicles.Add(v);
                    }
                }
                if (_vehicles.Count == 0) return;
                var cam = Camera.main;
                if (cam == null) return;

                bool hand = MotionControls.TryGetHandAim(out var hp, out var hrot);
                bool head = HeadTracking.TryGetHeadPose(out var ep, out var erot);
                float radius = Plugin.AimAssistRadius.Value;
                MoonCleaners.MoonPrototypeVehicle best = null; float bestPerp = float.MaxValue; Vector3 bestC = default;
                foreach (var v in _vehicles)
                {
                    if (v == null || v.WasCollected || !v.gameObject.activeInHierarchy) continue;
                    var c = Centre(v);
                    if (hand && Near(hp, hrot * Vector3.forward, c, radius, out var d1) && d1 < bestPerp) { best = v; bestPerp = d1; bestC = c; }
                    if (head && Near(ep, erot * Vector3.forward, c, radius, out var d2) && d2 < bestPerp) { best = v; bestPerp = d2; bestC = c; }
                }
                if (best == null) return;
                var tr = cam.transform;
                Vector3 look = bestC - tr.position;
                if (look.sqrMagnitude < 0.01f) return;
                _turnedFrom = tr.rotation;
                tr.rotation = Quaternion.LookRotation(look, HeadTracking.WorldUp(tr.position));
                _turned = tr;
                if (_assistLogs < 5) { _assistLogs++; Plugin.L.LogInfo($"Aim assist: pointing at '{best.gameObject.name}' ({bestPerp:F2} m off) - aimed straight at it"); }
            }
            catch (Exception e)
            {
                _vehBroken = true; _turned = null;
                Plugin.L.LogWarning("Aim assist: vehicle part switched off: " + (e.InnerException ?? e).Message);
            }
        }

        private static void EquipPost()
        {
            if (_turned == null) return;
            try { _turned.rotation = _turnedFrom; } catch { }
            _turned = null;
        }
    }
}
