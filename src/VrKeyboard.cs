// A keyboard in VR for the game's text boxes (world name, server search, host password). Steam's
// own on-screen keyboard (what the flat game shows) doesn't appear inside SteamVR, so when you
// point at a text box and pull the right trigger, this floats in front of you instead: point at
// a key and pull the right trigger. Done puts the text in the box; Cancel leaves it as it was.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class VrKeyboard
    {
        private class Key { public RectTransform Rect; public UnityEngine.UI.Image Bg; public TMPro.TextMeshProUGUI Label; public string Ch; public Action Act; }

        private static GameObject _panel;
        private static RectTransform _rect;
        private static TMPro.TextMeshProUGUI _display, _title;
        private static readonly List<Key> _keys = new List<Key>();
        private static TMPro.TMP_InputField _field;
        private static string _text = "";
        private static int _max = 32;
        private static bool _shift = true, _wasDown, _failed;
        private static Key _hover;
        private static Vector3 _pos; private static Quaternion _rot; private static float _scale;
        private static int _openFrame = -100;

        /// <summary>True while the keyboard is up.</summary>
        internal static bool Open => _field != null;
        /// <summary>True while the laser is on the keyboard.</summary>
        internal static bool Hovering => Open && Time.frameCount - _hoverFrame <= 2;
        private static int _hoverFrame = -100;

        private static readonly Color PanelColour = new Color(0.08f, 0.09f, 0.11f, 0.95f);
        private static readonly Color KeyColour = new Color(0.20f, 0.22f, 0.26f, 1f);
        private static readonly Color HoverColour = new Color(1f, 0.85f, 0.2f, 1f);
        private const float KeySize = 80f, Gap = 8f;

        /// <summary>Show the keyboard for this text box, in front of the menu it's on.</summary>
        internal static void Show(TMPro.TMP_InputField field, RectTransform menu)
        {
            try
            {
                if (_panel == null) Build();
                _field = field;
                _text = field.text ?? "";
                _max = field.characterLimit > 0 ? field.characterLimit : 40;
                _shift = _text.Length == 0;
                _title.text = field.gameObject.name;
                _openFrame = Time.frameCount;
                _wasDown = true;   // the trigger that opened it doesn't also press a key
                // Between your eyes and the menu, a little lower, facing you.
                Vector3 eye = menu.position - menu.forward * 1.5f;
                if (HeadTracking.TryGetHeadWorld(out var h)) eye = h;
                Vector3 up = HeadTracking.WorldUp(eye);
                Vector3 to = menu.position - eye;
                float d = Mathf.Clamp(to.magnitude * 0.55f, 0.6f, 1.2f);
                Vector3 dir = to.normalized;
                _pos = eye + dir * d - up * (d * 0.25f);
                _rot = Quaternion.LookRotation(_pos - eye, up);
                float worldWidth = d * 0.95f;
                _scale = worldWidth / _rect.sizeDelta.x;
                _panel.SetActive(true);
                UpdateDisplay();
                Plugin.L.LogInfo($"VR keyboard: open for '{field.gameObject.name}'");
            }
            catch (Exception e)
            {
                _failed = true; _field = null;
                Plugin.L.LogWarning("VR keyboard: could not open: " + (e.InnerException ?? e).Message);
            }
        }

        private static void Close(bool keep)
        {
            var f = _field;
            _field = null;
            try { if (_panel != null) _panel.SetActive(false); } catch { }
            if (!keep || f == null) { Plugin.L.LogInfo("VR keyboard: cancelled"); return; }
            try
            {
                if (f.WasCollected) return;
                f.text = _text;
                f.onEndEdit?.Invoke(_text);
                f.onSubmit?.Invoke(_text);
                Plugin.L.LogInfo($"VR keyboard: typed into '{f.gameObject.name}'");
            }
            catch (Exception e) { Plugin.L.LogWarning("VR keyboard: could not put the text in: " + e.Message); }
        }

        private static void Type(string s)
        {
            if (_text.Length >= _max) return;
            _text += _shift ? s.ToUpperInvariant() : s.ToLowerInvariant();
            if (_shift && _text.Length > 0) _shift = false;   // one capital, like a phone keyboard
            UpdateDisplay();
        }

        private static void UpdateDisplay()
        {
            _display.text = _text + "<color=#FFD633>|</color>";
            foreach (var k in _keys)
                if (k.Ch != null && k.Ch.Length == 1 && char.IsLetter(k.Ch[0]))
                    k.Label.text = _shift ? k.Ch.ToUpperInvariant() : k.Ch.ToLowerInvariant();
        }

        // ------------------------------------------------------------------ building
        private static TMPro.TMP_FontAsset _font;
        private static TMPro.TMP_FontAsset GetFont()
        {
            if (_font != null) return _font;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<TMPro.TMP_FontAsset>()))
            {
                var f = o.TryCast<TMPro.TMP_FontAsset>();
                if (f != null) { _font = f; break; }
            }
            return _font;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static TMPro.TextMeshProUGUI Text(Transform parent, Vector2 pos, Vector2 size, float fontSize, string text, TMPro.TextAlignmentOptions align = TMPro.TextAlignmentOptions.Center)
        {
            var rt = Rect(parent, "Text", pos, size);
            var t = rt.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            var f = GetFont(); if (f != null) t.font = f;
            t.fontSize = fontSize; t.alignment = align; t.color = Color.white; t.raycastTarget = false;
            t.text = text;
            return t;
        }

        private static void AddKey(string label, string ch, Vector2 pos, float width, Action act = null)
        {
            var size = new Vector2(width, KeySize);
            var rt = Rect(_rect, "Key " + label, pos, size);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = KeyColour; img.raycastTarget = false;
            var t = Text(rt, Vector2.zero, size, 36f, label);
            _keys.Add(new Key { Rect = rt, Bg = img, Label = t, Ch = ch, Act = act ?? (() => Type(ch)) });
        }

        private static void Build()
        {
            _panel = new GameObject("MoonXr VR keyboard");   // "MoonXr" so the pink-object fix leaves it alone
            UnityEngine.Object.DontDestroyOnLoad(_panel);
            _panel.layer = 5;
            var canvas = _panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 3400;
            _rect = _panel.GetComponent<RectTransform>();
            _rect.sizeDelta = new Vector2(980f, 640f);
            var bg = _panel.AddComponent<UnityEngine.UI.Image>();
            bg.color = PanelColour; bg.raycastTarget = false;

            _title = Text(_rect, new Vector2(0f, 280f), new Vector2(940f, 40f), 26f, "");
            _title.color = new Color(0.75f, 0.75f, 0.78f, 1f);
            var box = Rect(_rect, "Text box", new Vector2(0f, 215f), new Vector2(940f, 76f));
            var boxImg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
            boxImg.color = new Color(0.02f, 0.02f, 0.03f, 1f); boxImg.raycastTarget = false;
            _display = Text(box, new Vector2(0f, 0f), new Vector2(910f, 70f), 40f, "", TMPro.TextAlignmentOptions.Left);

            string[] rows = { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm-.!" };
            float step = KeySize + Gap;
            for (int r = 0; r < rows.Length; r++)
            {
                float y = 120f - r * step;
                float x0 = -(rows[r].Length - 1) * step / 2f;
                for (int i = 0; i < rows[r].Length; i++)
                {
                    string c = rows[r][i].ToString();
                    AddKey(c, c, new Vector2(x0 + i * step, y), KeySize);
                }
            }
            // Bottom rows: Shift / Space / Delete, then Clear / Cancel / Done.
            float yb = 120f - 4 * step;
            AddKey("Shift", null, new Vector2(-330f, yb), 260f, () => { _shift = !_shift; UpdateDisplay(); });
            AddKey("Space", " ", new Vector2(0f, yb), 380f, () => { if (_text.Length < _max) { _text += " "; UpdateDisplay(); } });
            AddKey("Delete", null, new Vector2(330f, yb), 260f, () => { if (_text.Length > 0) { _text = _text.Substring(0, _text.Length - 1); UpdateDisplay(); } });
            float yc = yb - step;
            AddKey("Clear", null, new Vector2(-330f, yc), 260f, () => { _text = ""; _shift = true; UpdateDisplay(); });
            AddKey("Cancel", null, new Vector2(0f, yc), 380f, () => Close(false));
            AddKey("Done", null, new Vector2(330f, yc), 260f, () => Close(true));
            // Panel: title + text box at the top, six rows of keys; everything nudged up half a
            // row so the extra bottom row fits inside.
            _rect.sizeDelta = new Vector2(980f, 640f + step);
            for (int i = 0; i < _rect.childCount; i++)
            {
                var ch = _rect.GetChild(i).TryCast<RectTransform>();
                if (ch != null) ch.anchoredPosition += new Vector2(0f, step / 2f);
            }
            _panel.SetActive(false);
            Plugin.L.LogInfo("VR keyboard: built");
        }

        // ------------------------------------------------------------------ per frame
        private static bool Hit(Vector3 p, Vector3 dir, out Vector3 point, out float dist)
        {
            point = default; dist = 0f;
            if (!Open || _rect == null) return false;
            var plane = new Plane(_rect.forward, _rect.position);
            if (!plane.Raycast(new Ray(p, dir), out dist) || dist <= 0f) return false;
            point = p + dir * dist;
            Vector3 l = _rect.InverseTransformPoint(point);
            return _rect.rect.Contains(new Vector2(l.x, l.y));
        }

        internal static bool TryClip(Vector3 p, Vector3 dir, out float dist)
        {
            dist = 0f;
            try { return Hit(p, dir, out _, out dist); } catch { return false; }
        }

        internal static void Tick()
        {
            if (_failed || !Open) return;
            try
            {
                // The text box went away (menu closed): close without typing.
                if (_field == null || _field.WasCollected || !_field.gameObject.activeInHierarchy) { Close(false); return; }
                _rect.SetPositionAndRotation(_pos, _rot);
                _rect.localScale = new Vector3(_scale, _scale, _scale);

                _hover = null;
                if (MotionControls.TryGetHandAim(out var ap, out var ar) && Hit(ap, ar * Vector3.forward, out var pt, out _))
                {
                    _hoverFrame = Time.frameCount;
                    foreach (var k in _keys)
                    {
                        Vector3 l = k.Rect.InverseTransformPoint(pt);
                        if (k.Rect.rect.Contains(new Vector2(l.x, l.y))) { _hover = k; break; }
                    }
                }
                foreach (var k in _keys)
                {
                    bool h = k == _hover;
                    k.Bg.color = h ? HoverColour : KeyColour;
                    k.Label.color = h ? Color.black : Color.white;
                }
                bool down = MotionControls.RawRightTrigger > 0.6f;
                if (down && !_wasDown && _hover != null) _hover.Act();
                _wasDown = down;
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.L.LogWarning("VR keyboard: switched off after an error: " + (e.InnerException ?? e).Message);
                try { _field = null; if (_panel != null) _panel.SetActive(false); } catch { }
            }
        }
    }
}
