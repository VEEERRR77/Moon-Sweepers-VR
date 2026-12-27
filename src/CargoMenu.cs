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

        // ------------------------------------------------------------------ pause menu
        private const string PauseName = "Pause menu";
        private const string RobotName = "Robot menus";   // all the robot screens: tablet, dock, customise
        private static MoonCleaners.MoonPauseMenu _pauseMenu;
        private static float _nextPauseFind;
        private static UnityEngine.UI.Slider _drag;              // slider being dragged with the trigger held
        private static MoonCleaners.MoonWorkshopHover _lit;      // row lit up by the laser
        private static IntPtr _litOf;
        private static bool _eat;

        /// <summary>A pull of the trigger that pressed something on the pause menu or a robot screen: the game doesn't
        /// see it until you let go, so choosing Resume can't start the tool in your hand.</summary>
        internal static bool TriggerUsed
        {
            get { if (_eat && MotionControls.RawRightTrigger < 0.3f) _eat = false; return _eat; }
        }

        // An "are you sure?" box on the pause menu: only its own buttons may be pressed.
        private static Transform PauseDialog()
        {
            if (_pauseMenu == null || _pauseMenu.WasCollected || !_pauseMenu.isActiveAndEnabled)
            {
                _pauseMenu = null;
                if (Time.unscaledTime < _nextPauseFind) return null;
                _nextPauseFind = Time.unscaledTime + 1f;
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MoonCleaners.MoonPauseMenu>()))
                {
                    var m = o.TryCast<MoonCleaners.MoonPauseMenu>();
                    if (m != null && m.gameObject.scene.IsValid() && m.isActiveAndEnabled) { _pauseMenu = m; break; }
                }
                if (_pauseMenu == null) return null;
            }
            var d = _pauseMenu.dialog;
            return d != null && d.Open ? d.root : null;
        }

        // Rows scrolled out of a list, and anything on a page that has faded out, can't be pressed.
        private static bool Reachable(Transform t, Vector3 pt)
        {
            for (var p = t; p != null; p = p.parent)
            {
                var g = p.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) return false;
                var sr = p.GetComponent<UnityEngine.UI.ScrollRect>();
                if (sr == null) continue;
                var v = sr.viewport != null ? sr.viewport : sr.transform.TryCast<RectTransform>();
                if (v == null) continue;
                Vector3 l = v.InverseTransformPoint(pt);
                if (!v.rect.Contains(new Vector2(l.x, l.y))) return false;
            }
            return true;
        }

        // Lights up the row under the laser, the way the game does for the mouse.
        private static void Light(UnityEngine.UI.Selectable sel)
        {
            IntPtr p = sel != null ? sel.Pointer : IntPtr.Zero;
            if (p == _litOf) return;
            _litOf = p;
            var old = _lit; _lit = null;
            try { if (old != null && !old.WasCollected && old.Over) old.OnPointerExit(null); } catch { }
            if (sel == null) return;
            try
            {
                var h = sel.GetComponent<MoonCleaners.MoonWorkshopHover>();
                if (h != null) { _lit = h; h.OnPointerEnter(null); }
            }
            catch { }
        }

        private static void SetSlider(UnityEngine.UI.Slider sl, Vector3 pt)
        {
            var srt = sl.transform.TryCast<RectTransform>();
            Vector3 l = srt.InverseTransformPoint(pt);
            var r = srt.rect;
            bool vertical = sl.direction == UnityEngine.UI.Slider.Direction.BottomToTop || sl.direction == UnityEngine.UI.Slider.Direction.TopToBottom;
            float t = vertical ? Mathf.InverseLerp(r.yMin, r.yMax, l.y) : Mathf.InverseLerp(r.xMin, r.xMax, l.x);
            if (sl.direction == UnityEngine.UI.Slider.Direction.RightToLeft || sl.direction == UnityEngine.UI.Slider.Direction.TopToBottom) t = 1f - t;
            sl.value = Mathf.Lerp(sl.minValue, sl.maxValue, t);
        }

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
                foreach (var m in _menus)
                {
                    if (m.Name != RobotName) continue;
                    var rc = UiToWorld.RobotCanvas;
                    if (rc != null && (m.Canvas == null || m.Canvas.Pointer != rc.Pointer)) m.Logged = false;
                    m.Canvas = rc;
                }
                foreach (var m in _menus) if (m.Name != RobotName) if (m.Canvas == null || m.Canvas.WasCollected) { m.Canvas = null; missing = true; }
                if (missing && Time.unscaledTime >= _nextFind)
                {
                    _nextFind = Time.unscaledTime + 2f;
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Canvas>()))
                    {
                        var c = o.TryCast<Canvas>();
                        if (c == null || !c.gameObject.scene.IsValid()) continue;
                        string n = c.gameObject.name;
                        foreach (var m in _menus) if (m.Canvas == null && m.Name != RobotName && n == m.Name) { m.Canvas = c; break; }
                    }
                }

                // The studio intro covers the menu: the trigger skips it, rather than pressing something unseen.
                if (IntroFix.Showing) { _wasDown = true; _openPanel = null; return; }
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
                    // The pause canvas can stay switched on while you play: ask whether it's really up.
                    if (m.Name == PauseName && UiToWorld.PauseCanvas == null) continue;
                    int so = 0; try { so = m.Canvas.sortingOrder; } catch { }
                    if (open == null || so > bestSort) { open = m; bestSort = so; }
                }
                bool paused = open != null && open.Name == PauseName;
                bool robot = open != null && open.Name == RobotName;
                bool full = paused || robot;   // rows light up, sliders drag, the trigger stays with the menu
                if (!full) { Light(null); _drag = null; }
                // Trigger already held when a menu opens (it's what opens the robot tablet): not a press.
                if (open == null) { _wasDown = MotionControls.RawRightTrigger > 0.6f; _openPanel = null; return; }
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
                if (full)
                {
                    // The VR Settings / VR Controls panel is in front of the pause menu there.
                    if (paused && VrMenu.Hovering) { Light(null); _drag = null; if (down) _eat = true; return; }
                    if (!down) _drag = null;
                    if (_drag != null && !_drag.WasCollected && _drag.isActiveAndEnabled)
                    {
                        _hoverFrame = Time.frameCount;
                        if (onIt) SetSlider(_drag, pt);
                        return;
                    }
                    if (!onIt) Light(null);
                }
                if (!onIt) return;
                Transform dialog = paused ? PauseDialog() : null;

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
                    if (robot && !Reachable(rt, pt)) continue;
                    if (paused && (!sel.IsInteractable() || (dialog != null && !rt.IsChildOf(dialog)) || !Reachable(rt, pt))) continue;
                    float area = r.width * r.height;
                    // A text box always wins over buttons on top of it (the game lays invisible
                    // buttons over the world name box).
                    if (bestText && !text) continue;
                    if ((text && !bestText) || area < bestArea) { bestArea = area; best = sel; bestText = text; }
                }
                _hoverFrame = Time.frameCount;
                if (full) { Light(best); if (press) _eat = true; }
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
                if (_clickLogs < 120) { _clickLogs++; Plugin.L.LogInfo($"Laser menus: right trigger presses '{best.gameObject.name}' ({best.GetIl2CppType().Name}) on '{open.Name}'"); }
                var b = best.TryCast<UnityEngine.UI.Button>();
                if (b != null)
                {
                    if (!robot) b.Select();   // the robot screens keep their own highlight; A would press this one as well
                    b.onClick.Invoke();
                    return;
                }
                var tg = best.TryCast<UnityEngine.UI.Toggle>();
                if (tg != null) { tg.isOn = !tg.isOn; return; }
                var sl = best.TryCast<UnityEngine.UI.Slider>();
                if (sl != null)
                {
                    SetSlider(sl, pt);
                    if (full) _drag = sl;   // keeps following the laser until you let go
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
