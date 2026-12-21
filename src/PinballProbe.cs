// Diagnostics for the pinball table (new in the December 2026 update), which shows texture
// problems in VR. Changes nothing: once when the table is first found, and once when you start
// playing, it writes the table's cameras (and any picture they film into), and every material
// whose shader is missing / unsupported in VR, to the log. Lines start with "Pinball probe:".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class PinballProbe
    {
        private static MoonCleaners.MoonPinballPlayer _player;
        private static float _nextFind;
        private static bool _broken, _loggedFound, _loggedPlaying;

        /// <summary>True while you're playing pinball.</summary>
        internal static bool Playing { get; private set; }

        internal static void Tick()
        {
            if (_broken || !XrStarter.Started) { Playing = false; return; }
            if (_player == null) Playing = false;
            try
            {
                if (_player == null || _player.WasCollected)
                {
                    _player = null;
                    if (Time.unscaledTime < _nextFind) return;
                    _nextFind = Time.unscaledTime + 5f;
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MoonCleaners.MoonPinballPlayer>()))
                    {
                        var p = o.TryCast<MoonCleaners.MoonPinballPlayer>();
                        if (p != null && p.gameObject.scene.IsValid()) { _player = p; break; }
                    }
                    if (_player == null) return;
                }
                bool playing = false;
                try { playing = _player.Playing; } catch { }
                Playing = playing;
                if (playing && !_loggedPlaying) { _loggedPlaying = true; Dump("started playing (view " + SafeView() + ")"); }
            }
            catch (Exception e)
            {
                _broken = true;
                Plugin.L.LogWarning("Pinball probe: stopped after an error: " + (e.InnerException ?? e).Message);
            }
        }

        private static string SafeView() { try { return _player.view.ToString(); } catch { return "?"; } }

        private static void Dump(string why)
        {
            // The table: the pinball component sits on the player; its "Machine" is the table.
            Transform root = null;
            try
            {
                var m = _player.GetType().GetProperty("Machine", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(_player);
                if (m is Component mc) root = mc.transform;
                else if (m is GameObject mg) root = mg.transform;
            }
            catch { }
            if (root == null) { Plugin.L.LogInfo($"Pinball probe: {why} - no table yet"); return; }
            Plugin.L.LogInfo($"Pinball probe: {why} - table '{root.name}' (under '{(root.parent != null ? root.parent.name : "-")}')");
            int lines = 0;
            // Lights on the table, and how many extra lights the game lets shine on one object.
            try
            {
                int lit = 0, on = 0, shadows = 0;
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l == null) continue;
                    lit++;
                    if (l.enabled && l.gameObject.activeInHierarchy) on++;
                    if (l.shadows != LightShadows.None) shadows++;
                }
                string limit = "?";
                var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                var urp = asset != null ? asset.TryCast<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>() : null;
                if (urp != null) limit = urp.maxAdditionalLightsCount.ToString();
                Plugin.L.LogInfo($"Pinball probe:   {lit} lights on the table ({on} on now, {shadows} casting shadows); extra lights per object allowed: {limit}");
            }
            catch (Exception e) { Plugin.L.LogInfo("Pinball probe:   lights: " + e.Message); }
            foreach (var cam in root.GetComponentsInChildren<Camera>(true))
            {
                if (cam == null) continue;
                var rt = cam.targetTexture;
                Plugin.L.LogInfo($"Pinball probe:   camera '{cam.name}' (parent '{(cam.transform.parent != null ? cam.transform.parent.name : "-")}') enabled {cam.enabled}, films into {(rt != null ? $"'{rt.name}' {rt.width}x{rt.height}" : "the screen")}");
                if (++lines > 20) break;
            }
            var seen = new HashSet<string>();
            int bad = 0, total = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    total++;
                    var sh = m.shader;
                    string shn = sh != null ? sh.name : "none";
                    bool ok = sh != null && sh.isSupported && shn != "Hidden/InternalErrorShader";
                    var tex = m.mainTexture;
                    string key = r.name + "|" + m.name;
                    // Log broken materials, and screen-like ones (filmed pictures) once each.
                    bool filmed = tex != null && tex.TryCast<RenderTexture>() != null;
                    if ((ok && !filmed) || !seen.Add(key)) continue;
                    if (!ok) bad++;
                    Plugin.L.LogInfo($"Pinball probe:   {(ok ? "screen" : "BROKEN")} '{r.name}' material '{m.name}' shader '{shn}' supported {(sh != null && sh.isSupported)}, texture {(tex != null ? $"'{tex.name}'" : "none")}, visible {r.enabled && r.gameObject.activeInHierarchy}");
                    if (++lines > 80) { Plugin.L.LogInfo("Pinball probe:   (more not listed)"); return; }
                }
            }
            Plugin.L.LogInfo($"Pinball probe: {total} materials, {bad} with a missing / unsupported shader");
        }
    }
}
