// Waits for SteamVR and the headset before VR is started, and tells you on the monitor what it is
// waiting for. Starting VR before SteamVR is up froze the game for 10+ seconds, and if the headset
// wasn't connected yet, VR never came on. Here SteamVR is started (once) if it isn't running, and
// VR starts when SteamVR's compositor is up: that only runs once SteamVR has found a headset.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class VrWait
    {
        internal enum State { Unknown, NoSteamVr, NoHeadset, Ready }

        private static volatile int _state = (int)State.Unknown;
        private static volatile bool _stop;
        private static bool _started;
        internal static State Now => (State)_state;

        // ------------------------------------------------------------------ watching SteamVR
        // On a background thread, so looking through the running programs never costs a frame.
        internal static void Begin()
        {
            if (_started) return;
            _started = true;
            if (OnWine())
            {
                // Linux / Proton: SteamVR runs outside Wine, where it can't be seen from here.
                Plugin.L.LogInfo("VR start: running under Wine/Proton - not waiting for SteamVR");
                _state = (int)State.Ready;
                return;
            }
            Task.Run(Watch);
        }

        internal static void End() => _stop = true;

        private static void Watch()
        {
            int up = 0;
            bool launched = false;
            while (!_stop)
            {
                try
                {
                    bool server = Running("vrserver"), compositor = Running("vrcompositor");
                    up = server && compositor ? up + 1 : 0;
                    // Up for a few seconds running: SteamVR can come up for a moment and close again.
                    var s = up >= 3 ? State.Ready : server ? State.NoHeadset : State.NoSteamVr;
                    if ((int)s != _state)
                    {
                        _state = (int)s;
                        Plugin.L.LogInfo("VR start: " + (s == State.Ready ? "SteamVR and the headset are ready"
                            : s == State.NoHeadset ? "SteamVR is running, waiting for the headset" : "SteamVR isn't running"));
                    }
                    if (!launched && !server && Plugin.StartSteamVr.Value && !Running("vrmonitor"))
                    {
                        launched = true;
                        Plugin.L.LogMessage("VR start: starting SteamVR");
                        Process.Start(new ProcessStartInfo("steam://rungameid/250820") { UseShellExecute = true })?.Dispose();
                    }
                }
                catch (Exception e) { Plugin.L.LogWarning("VR start: " + e.Message); }
                Thread.Sleep(1000);
            }
        }

        private static bool Running(string name)
        {
            var all = Process.GetProcessesByName(name);
            foreach (var p in all) p.Dispose();
            return all.Length > 0;
        }

        private static bool OnWine()
        {
            try { return NativeLibrary.TryLoad("ntdll.dll", out var h) && NativeLibrary.TryGetExport(h, "wine_get_version", out _); }
            catch { return false; }
        }

        // ------------------------------------------------------------------ message on the monitor
        internal const string NoticeName = "MoonXr VR waiting notice";   // UiToWorld leaves this one on the screen
        private const float ShowAfter = 4f, HideAfter = 180f;
        private static GameObject _notice;
        private static TMPro.TextMeshProUGUI _text;
        private static float _since = -1f;
        private static bool _noticeBroken;

        internal static void TickNotice(bool startFailed)
        {
            if (_noticeBroken) return;
            try
            {
                float t = Time.unscaledTime;
                if (_since < 0f) _since = t;
                // Not straight away (SteamVR may be a second from ready), and not for ever, in case
                // you're playing on the monitor on purpose. VR still starts if the headset turns up.
                if (t - _since < ShowAfter || t - _since > HideAfter) { if (_notice != null) _notice.SetActive(false); return; }
                if (_notice == null && !BuildNotice()) return;
                if (!_notice.activeSelf) _notice.SetActive(true);
                string msg;
                if (startFailed) msg = "<b>VR didn't start - trying again</b>\nCheck the headset is connected and shows SteamVR.";
                else if (Now == State.Ready) msg = "<b>Headset found - starting VR</b>";
                else if (Now == State.NoHeadset) msg = "<b>SteamVR can't find your headset yet</b>\nConnect it (Quest: start Quest Link). If nothing happens, restart SteamVR.";
                else msg = "<b>Waiting for your VR headset</b>\nConnect it (Quest: start Quest Link), then start SteamVR. VR comes on by itself.";
                if (_text.text != msg) _text.text = msg;
            }
            catch (Exception e)
            {
                _noticeBroken = true;
                Plugin.L.LogWarning("VR start: could not show the message: " + e.Message);
                RemoveNotice();
            }
        }

        internal static void RemoveNotice()
        {
            try { if (_notice != null) UnityEngine.Object.Destroy(_notice); } catch { }
            _notice = null; _text = null;
        }

        private static bool BuildNotice()
        {
            TMPro.TMP_FontAsset font = null;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<TMPro.TMP_FontAsset>()))
            {
                font = o.TryCast<TMPro.TMP_FontAsset>();
                if (font != null) break;
            }
            if (font == null) return false;   // game still loading: next frame

            _notice = new GameObject(NoticeName);
            UnityEngine.Object.DontDestroyOnLoad(_notice);
            _notice.layer = 5;
            var canvas = _notice.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32500;   // in front of the studio intro
            float s = Mathf.Max(0.5f, Screen.height / 1080f);

            var bg = new GameObject("Background");
            bg.layer = 5;
            bg.transform.SetParent(_notice.transform, false);
            var rt = bg.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -30f * s);
            rt.sizeDelta = new Vector2(1100f * s, 130f * s);
            var img = bg.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.08f, 0.09f, 0.11f, 0.92f); img.raycastTarget = false;

            var tg = new GameObject("Text");
            tg.layer = 5;
            tg.transform.SetParent(rt, false);
            var tr = tg.AddComponent<RectTransform>();
            tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
            tr.sizeDelta = new Vector2(1060f * s, 120f * s);
            _text = tg.AddComponent<TMPro.TextMeshProUGUI>();
            _text.font = font; _text.fontSize = 28f * s;
            _text.alignment = TMPro.TextAlignmentOptions.Center;
            _text.color = new Color(1f, 0.85f, 0.2f, 1f); _text.raycastTarget = false;
            Plugin.L.LogInfo("VR start: showing the waiting message on the monitor");
            return true;
        }
    }
}
