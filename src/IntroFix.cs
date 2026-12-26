// The studio intro can get stuck in VR: its video stops on the last frame but never reports that it
// has finished, so the game's black intro screen stays up for ever (all you see is black and the
// laser). This ends the intro when the video is done, and lets the right trigger skip it.
using System;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class IntroFix
    {
        private const float LastFrameHold = 0.75f;   // stay on the finished logo this long, then go
        private const float LongestIntro = 40f;      // whatever the video says, never longer than this

        private static MoonCleaners.MoonStudioIntro _intro;
        private static bool _done, _triggerUp;
        private static float _nextFind, _firstLook = -1f, _found, _endSince = -1f;

        /// <summary>True while the studio intro is covering the view.</summary>
        internal static bool Showing => !_done && _intro != null;

        internal static void Tick()
        {
            if (_done) return;
            try
            {
                float t = Time.unscaledTime;
                if (_firstLook < 0f) _firstLook = t;
                if (_intro == null)
                {
                    if (_found > 0f || t - _firstLook > 60f) { _done = true; return; }   // it ended by itself, or never came
                    if (t < _nextFind) return;
                    _nextFind = t + 0.5f;
                    // (FindObjectOfType isn't in the game's build: "Method unstripping failed".)
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MoonCleaners.MoonStudioIntro>()))
                    {
                        var m = o.TryCast<MoonCleaners.MoonStudioIntro>();
                        if (m != null && m.gameObject.scene.IsValid()) { _intro = m; break; }
                    }
                    if (_intro == null) return;
                    _found = t;
                }

                string why = null;
                var p = _intro.player;
                if (p != null && p.frameCount > 0 && p.frame >= (long)p.frameCount - 2)
                {
                    if (_endSince < 0f) _endSince = t;
                    if (t - _endSince > LastFrameHold) why = "its video is done";
                }
                else _endSince = -1f;

                // Skip: a fresh pull of the trigger, not one held since before the headset came on.
                bool down = XrStarter.Started && MotionControls.RawRightTrigger > 0.6f;
                if (!down) _triggerUp = XrStarter.Started;
                else if (_triggerUp) why = "skipped with the trigger";
                if (why == null && t - _found > LongestIntro) why = "it went on too long";
                if (why == null) return;

                var intro = _intro;
                _done = true; _intro = null;
                Plugin.L.LogInfo("Studio intro: ended (" + why + ")");
                intro.Finish();
            }
            catch (Exception e)
            {
                _done = true; _intro = null;
                Plugin.L.LogWarning("Studio intro: could not end it: " + (e.InnerException ?? e).Message);
            }
        }
    }
}
