// Laser pointing for menus that the game builds from ordinary UI buttons but that don't react
// to the controllers in VR: the Leviathan's container drop / cargo menu, the new-game ("New hire")
// menu and the main menu (list: [Motion Controls] Laser Click Menus). Point the right-hand laser
// at a button and pull the right trigger to press it - the same way the garage menu works.
// Buttons and toggles are pressed, sliders jump to where you point, anything else is selected
// (so the game's own A / confirm acts on it). The first time each menu opens, its buttons are
// written to the log.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class CargoMenu
    {
        private class Menu
        {
            public string Name;
            public Canvas Canvas;
            public bool Logged;
        }
        private static readonly List<Menu> _menus = new List<Menu>();
        private static string _raw;
        private static float _nextFind;
        private static int _openFrame = -100, _hoverFrame = -100;
        private static bool _wasDown, _broken;
        private static int _clickLogs;
        private static RectTransform _openPanel;
        private static readonly List<(UnityEngine.UI.Selectable, RectTransform, bool)> _list = new List<(UnityEngine.UI.Selectable, RectTransform, bool)>();
        private static IntPtr _listPanel; private static float _nextList;   // the front-most open menu (for the laser)

        /// <summary>True while one of these menus is showing.</summary>
        internal static bool Open => Time.frameCount - _openFrame <= 2;
        /// <summary>True while the laser is on one of them (the trigger then presses, not drives/sweeps).</summary>
        internal static bool Hovering => Time.frameCount - _hoverFrame <= 2;

        private static void RefreshList()
        {
            string raw = Plugin.LaserClickMenus.Value ?? "";
            if (raw == _raw) return;
            _raw = raw;
            _menus.Clear();
            foreach (var p in raw.Split(',')) { var x = p.Trim(); if (x.Length > 0) _menus.Add(new Menu { Name = x }); }
            _nextFind = 0f;
        }

        private static bool Showing(Canvas c)
        {
            if (c == null || c.WasCollected) return false;
            if (!c.gameObject.activeInHierarchy || !c.enabled) return false;
            var g = c.GetComponent<CanvasGroup>();
            if (g != null && g.alpha < 0.05f) return false;
            // Some screens stay switched on and are hidden by shrinking (HUD hiding): skip those.
            var s = c.transform.lossyScale;
            return s.x > 1e-6f;
        }

        private static readonly string[] BlockerNames = { "New hire canvas", "Loading screen canvas", "Teleport screen canvas" };
        private static readonly Canvas[] _blockers = new Canvas[3];
        private static float _nextBlockerFind;
        private static int _blockLogs;
        private static bool Blocked()
        {
            bool missing = false;
            for (int i = 0; i < _blockers.Length; i++) if (_blockers[i] == null || _blockers[i].WasCollected) { _blockers[i] = null; missing = true; }
            if (missing && Time.unscaledTime >= _nextBlockerFind)
            {
                _nextBlockerFind = Time.unscaledTime + 2f;
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Canvas>()))
                {
                    var c = o.TryCast<Canvas>();
                    if (c == null || !c.gameObject.scene.IsValid()) continue;
                    string n = c.gameObject.name;
                    for (int i = 0; i < BlockerNames.Length; i++) if (_blockers[i] == null && n == BlockerNames[i]) _blockers[i] = c;
                }
            }
            for (int i = 0; i < _blockers.Length; i++)
            {
                var c = _blockers[i];
                if (c == null || !Showing(c)) continue;
                // The contract canvas stays switched on: count it only while something on it shows.
                bool anyShown = false;
                foreach (var g in c.GetComponentsInChildren<CanvasGroup>(false))
                    if (g != null && g.alpha > 0.05f && g.transform.Pointer != c.transform.Pointer) { anyShown = true; break; }
                if (!anyShown && c.GetComponentsInChildren<CanvasGroup>(false).Length > 1) continue;
                if (_blockLogs < 5) { _blockLogs++; Plugin.L.LogInfo($"Laser menus: '{BlockerNames[i]}' is in front - trigger left to the game"); }
                return true;
            }
            return false;
        }

        private static bool Hit(RectTransform panel, Vector3 p, Vector3 dir, out Vector3 point, out float dist)
        {
            point = default; dist = 0f;
            if (panel == null) return false;
            var plane = new Plane(panel.forward, panel.position);
            if (!plane.Raycast(new Ray(p, dir), out dist) || dist <= 0f) return false;
            point = p + dir * dist;
            Vector3 l = panel.InverseTransformPoint(point);
            return panel.rect.Contains(new Vector2(l.x, l.y));
        }

        /// <summary>For the laser: distance to an open menu if the beam lands on it.</summary>
        internal static bool TryClip(Vector3 p, Vector3 dir, out float dist)
        {
            dist = 0f;
            try { return Open && Hit(_openPanel, p, dir, out _, out dist); }
            catch { return false; }
        }

        internal static void Tick()
        {
            if (_broken || !XrStarter.Started || !Plugin.MotionControlsEnabled.Value) return;
            try
            {
                RefreshList();
                if (_menus.Count == 0) return;
                bool missing = false;
                foreach (var m in _menus) if (m.Canvas == null || m.Canvas.WasCollected) { m.Canvas = null; missing = true; }
                if (missing && Time.unscaledTime >= _nextFind)
                {
                    _nextFind = Time.unscaledTime + 2f;
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Canvas>()))
                    {
                        var c = o.TryCast<Canvas>();
                        if (c == null || !c.gameObject.scene.IsValid()) continue;
                        string n = c.gameObject.name;
                        foreach (var m in _menus) if (m.Canvas == null && n == m.Name) { m.Canvas = c; break; }
                    }
                }

                // The VR keyboard is up: it has the laser and trigger.
                if (VrKeyboard.Open) { _wasDown = true; return; }
                // A screen in front of these menus (the new-hire contract, loading screens) keeps the
                // controls to itself: then the laser and trigger are left to the game entirely.
                if (Blocked()) { _wasDown = false; _openPanel = null; return; }

                // The open menu that is front-most (highest sort order) is the one you point at.
                Menu open = null; int bestSort = int.MinValue;
                foreach (var m in _menus)
                {
                    if (!Showing(m.Canvas)) continue;
                    int so = 0; try { so = m.Canvas.sortingOrder; } catch { }
                    if (open == null || so > bestSort) { open = m; bestSort = so; }
                }
                if (open == null) { _wasDown = false; _openPanel = null; return; }
                _openFrame = Time.frameCount;
                var panel = open.Canvas.transform.TryCast<RectTransform>();
                _openPanel = panel;
                if (!open.Logged) { open.Logged = true; LogButtons(open); }

                bool aim = MotionControls.TryGetHandAim(out var hp, out var hr);
                Vector3 pt = default;
                bool onIt = aim && Hit(panel, hp, hr * Vector3.forward, out pt, out _);
                bool down = MotionControls.RawRightTrigger > 0.6f;
                bool press = down && !_wasDown;
                _wasDown = down;
                if (!onIt) return;

                // The smallest control under the laser is the one on top.
                if (panel.Pointer != _listPanel || Time.unscaledTime >= _nextList)
                {
                    _listPanel = panel.Pointer; _nextList = Time.unscaledTime + 0.5f;
                    _list.Clear();
                    foreach (var sel in panel.GetComponentsInChildren<UnityEngine.UI.Selectable>(false))
                    {
                        if (sel == null) continue;
                        var rt = sel.transform.TryCast<RectTransform>();
                        if (rt != null) _list.Add((sel, rt, sel.GetIl2CppType().Name.Contains("InputField")));
                    }
                }
                UnityEngine.UI.Selectable best = null; float bestArea = float.MaxValue; bool bestText = false;
                foreach (var (sel, rt, text) in _list)
                {
                    if (sel == null || sel.WasCollected || !sel.isActiveAndEnabled || !sel.interactable) continue;
                    Vector3 l = rt.InverseTransformPoint(pt);
                    var r = rt.rect;
                    if (!r.Contains(new Vector2(l.x, l.y))) continue;
                    float area = r.width * r.height;
                    // A text box always wins over buttons on top of it (the game lays invisible
                    // buttons over the world name box).
                    if (bestText && !text) continue;
                    if ((text && !bestText) || area < bestArea) { bestArea = area; best = sel; bestText = text; }
                }
                _hoverFrame = Time.frameCount;
                // A text box (world name, search, password): opens the game's own on-screen
                // keyboard (Steam's, the one the flat game shows), and the typed text goes in the box.
                if (bestText)
                {
                    if (press) OpenKeyboard(best);
                    return;
                }
                if (!press) return;
                if (best == null)
                {
                    if (_clickLogs < 10) { _clickLogs++; Plugin.L.LogInfo($"Laser menus: right trigger on '{open.Name}', but no button under the laser"); }
                    return;
                }
                if (_clickLogs < 40) { _clickLogs++; Plugin.L.LogInfo($"Laser menus: right trigger presses '{best.gameObject.name}' ({best.GetIl2CppType().Name}) on '{open.Name}'"); }
                var b = best.TryCast<UnityEngine.UI.Button>();
                if (b != null) { b.Select(); b.onClick.Invoke(); return; }
                var tg = best.TryCast<UnityEngine.UI.Toggle>();
                if (tg != null) { tg.isOn = !tg.isOn; return; }
                var sl = best.TryCast<UnityEngine.UI.Slider>();
                if (sl != null)
                {
                    var srt = sl.transform.TryCast<RectTransform>();
                    Vector3 l = srt.InverseTransformPoint(pt);
                    var r = srt.rect;
                    bool vertical = sl.direction == UnityEngine.UI.Slider.Direction.BottomToTop || sl.direction == UnityEngine.UI.Slider.Direction.TopToBottom;
                    float t = vertical ? Mathf.InverseLerp(r.yMin, r.yMax, l.y) : Mathf.InverseLerp(r.xMin, r.xMax, l.x);
                    if (sl.direction == UnityEngine.UI.Slider.Direction.RightToLeft || sl.direction == UnityEngine.UI.Slider.Direction.TopToBottom) t = 1f - t;
                    sl.value = Mathf.Lerp(sl.minValue, sl.maxValue, t);
                    return;
                }
                best.Select();   // anything else (text box, drop-down): highlight it for the game's own controls
            }
            catch (Exception e)
            {
                _broken = true;
                Plugin.L.LogWarning("Laser menus: switched off after an error: " + (e.InnerException ?? e).Message);
            }
        }

        private static void OpenKeyboard(UnityEngine.UI.Selectable sel)
        {
            var f = sel.TryCast<TMPro.TMP_InputField>();
            if (f == null) { sel.Select(); return; }
            VrKeyboard.Show(f, _openPanel);
        }

        private static void LogButtons(Menu m)
        {
            try
            {
                var names = new List<string>();
                foreach (var sel in m.Canvas.GetComponentsInChildren<UnityEngine.UI.Selectable>(true))
                    if (sel != null) names.Add($"{sel.gameObject.name} ({sel.GetIl2CppType().Name}{(sel.isActiveAndEnabled ? "" : ", hidden")})");
                Plugin.L.LogInfo($"Laser menus: '{m.Name}' open, {names.Count} control(s): " + string.Join(", ", names));
            }
            catch (Exception e) { Plugin.L.LogInfo("Laser menus: could not list controls: " + e.Message); }
        }
    }
}
