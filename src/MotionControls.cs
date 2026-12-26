// EXPERIMENT (Level 3): motion controls.
//  - The game's sweeping is driven by MoonBrush.Sweep(Ray ...). We replace that ray with one
//    coming out of the right-hand controller, so you clean where you point your hand.
//  - Quest thumbsticks/triggers are fed into the game's own input getters (MoonInput).
// Everything is wrapped so a failure only disables this feature and logs why.
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

namespace MoonXrStarter
{
    internal static class MotionControls
    {
        private static bool _installed;
        private static int _frame = -1;
        private static bool _rightOk, _leftOk;
        private static Vector3 _rPos; private static Quaternion _rRot;
        private static float _rTrigger, _lTrigger;
        private static Vector2 _rStick, _lStick;
        private static float _nextViewAdj, _nextToolAdj;
        private static bool _recenterHeld, _laserToggleHeld, _hudToggleHeld;
        private static float _nextColourAdj, _nextBrightAdj;
        internal static Vector3 HandPos; internal static Quaternion HandRot = Quaternion.identity; internal static int HandFrame = -1;
        private static bool _loggedRay, _loggedInput, _loggedErr, _loggedValues;
        private static Vector2 Dead(Vector2 v) => v.sqrMagnitude < 0.02f ? Vector2.zero : v;
        internal static void Tick()
        {
            // Safety net: if a patched game method ever bailed out mid-way, put the camera back.
            if (_depth != 0 || _swapped != null) { _depth = 1; BrushPost(); }
            if (_installed && Plugin.MotionControlsEnabled.Value) Poll();
        }

        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            try
            {
                var h = new Harmony("claude.moonxrstarter.motion");
                var brush = AccessTools.TypeByName("MoonCleaners.MoonBrush");
                var late = brush != null ? AccessTools.Method(brush, "LateUpdate") : null;
                if (!Plugin.MotionHandAim.Value) Plugin.L.LogInfo("Motion: hand aim disabled in config");
                else if (late != null)
                {
                    h.Patch(late,
                        prefix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(BrushPre), BindingFlags.Static | BindingFlags.NonPublic)),
                        postfix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(BrushPost), BindingFlags.Static | BindingFlags.NonPublic)));
                    Plugin.L.LogMessage("Motion: patched MoonBrush.LateUpdate (hand aim)");
                }
                else Plugin.L.LogWarning("Motion: MoonBrush.LateUpdate not found");
                // Every frame: is the held tool cleaning right now (brush sweeping / vacuum vacuuming)?
                // Used to put a held vacuum back exactly where the game wants it while in use.
                if (late != null)
                {
                    try { h.Patch(late, postfix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(ToolStatePost), BindingFlags.Static | BindingFlags.NonPublic))); }
                    catch (Exception e) { Plugin.L.LogWarning("Motion: could not watch the tool state: " + e.Message); }
                }

                // Interactions (pick up, use, open...) are decided by where the game camera looks.
                // Run those checks from the right hand too, so you point at things to highlight them.
                if (Plugin.MotionHandAim.Value && Plugin.HandInteraction.Value && brush != null)
                {
                    var pre = new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(BrushPre), BindingFlags.Static | BindingFlags.NonPublic));
                    var post = new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(BrushPost), BindingFlags.Static | BindingFlags.NonPublic));
                    Type[] types;
                    try { types = brush.Assembly.GetTypes(); }
                    catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                    var extra = new System.Collections.Generic.HashSet<string> { "MoonDustHand", "MoonCoffee", "MoonCatcherLook", "MoonLoungePlayer" };
                    const BindingFlags D = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                    int n = 0; string names = "";
                    foreach (var t in types)
                    {
                        if (t == null || t.Namespace != "MoonCleaners" || t.IsNested) continue;
                        if (!t.Name.EndsWith("Interaction") && !extra.Contains(t.Name)) continue;
                        bool any = false;
                        foreach (var mn in new[] { "Update", "LateUpdate" })
                        {
                            try
                            {
                                var m = t.GetMethod(mn, D, null, Type.EmptyTypes, null);
                                if (m == null) continue;
                                h.Patch(m, prefix: pre, postfix: post);
                                n++; any = true;
                            }
                            catch (Exception e) { Plugin.L.LogWarning($"Motion: could not hook {t.Name}.{mn}: {e.Message}"); }
                        }
                        if (any) names += t.Name.Replace("Moon", "").Replace("Interaction", "") + " ";
                    }
                    Plugin.L.LogMessage($"Motion: hand-aimed interaction on {n} methods: {names}");
                    // The garage's "press Y" prompt and the equipment system (start pushing the push
                    // sweeper, get into vehicles, capsules...) also aim from the camera: point with
                    // the hand there too - but not while the garage menu is open or while you drive.
                    HookGuarded(h, "MoonCleaners.MoonGarageMenu", "IsOpen", false);
                    // (The equipment system - push sweepers, vehicles - stays on the game's own aiming:
                    // aiming it from the hand stopped the push sweeper prompt appearing at all.)
                }

                MenuFix.Install(h);
                MapFix.Install(h);
                WallFix.Install(h);
                BuildFix.Install(h);
                ChessPointer.Install(h);
                GarageFix.Install(h);
                AimAssist.Install(h);

                // The coffee mug is shown relative to the (screen-space) game camera, so in VR it
                // floats away from you. Put it in the right hand instead, after the game positioned it.
                var coffee = AccessTools.TypeByName("MoonCleaners.MoonCoffee");
                var coffeeLate = coffee != null ? AccessTools.Method(coffee, "LateUpdate") : null;
                if (coffeeLate != null)
                {
                    h.Patch(coffeeLate, postfix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(CoffeePost), BindingFlags.Static | BindingFlags.NonPublic)));
                    Plugin.L.LogMessage("Motion: patched MoonCoffee.LateUpdate (cup in hand)");
                }
                else Plugin.L.LogWarning("Motion: MoonCoffee.LateUpdate not found");

                // Hide the brush reticle while sweeping (only its drawing is skipped).
                var draw = brush != null ? AccessTools.Method(brush, "DrawBrushReticle") : null;
                _hideReticle = brush != null ? AccessTools.Method(brush, "HideBrushReticle") : null;
                if (draw != null)
                {
                    h.Patch(draw, prefix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(ReticlePre), BindingFlags.Static | BindingFlags.NonPublic)));
                    Plugin.L.LogMessage("Motion: reticle hiding while sweeping installed (hide method " + (_hideReticle != null ? "found" : "MISSING") + ")");
                }
                else Plugin.L.LogWarning("Motion: MoonBrush.DrawBrushReticle not found");

                // The game's menus read sticks/triggers through its own MoonInput helper, which
                // ignores our virtual gamepad's analog values - so top those up directly.
                _moonInput = AccessTools.TypeByName("MoonCleaners.MoonInput");
                if (Plugin.MotionInput.Value && _moonInput != null)
                {
                    PatchGetter(h, _moonInput, "LeftStick", nameof(LeftStickPost));
                    PatchGetter(h, _moonInput, "RightStick", nameof(RightStickPost));
                    PatchGetter(h, _moonInput, "LeftTrigger", nameof(LeftTriggerPost));
                    PatchGetter(h, _moonInput, "RightTrigger", nameof(RightTriggerPost));
                }

            }
            catch (Exception e)
            {
                Plugin.L.LogError("Motion: install failed: " + e);
            }
        }

        private static Type _moonInput;
        private static Vector2 _sentL, _sentR; private static float _sentLT, _sentRT;
        private static int _diag;

        private static void LeftStickPost(ref Vector2 __result)
        {
            if (_sentL.sqrMagnitude > 0.25f && _diag < 3)
            {
                _diag++;
                try
                {
                    string cur = "none"; var gp = UnityEngine.InputSystem.Gamepad.current; if (gp != null) cur = gp.name;
                    object P(string n) { try { return _moonInput.GetProperty(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null); } catch { return "?"; } }
                    Plugin.L.LogInfo($"Motion: menu check - game saw left stick {__result}, ours {_sentL}, current pad '{cur}', usingGamepad {P("UsingGamepad")}, resting {P("ControllerResting")}");
                }
                catch { }
            }
            if (_sentL.sqrMagnitude > __result.sqrMagnitude) __result = _sentL;
        }
        private static void RightStickPost(ref Vector2 __result) { if (_sentR.sqrMagnitude > __result.sqrMagnitude) __result = _sentR; }
        private static void LeftTriggerPost(ref float __result) { if (_sentLT > __result) __result = _sentLT; }
        private static void RightTriggerPost(ref float __result) { if (_sentRT > __result) __result = _sentRT; }

        private static void PatchGetter(Harmony h, Type t, string prop, string post)
        {
            try
            {
                var g = AccessTools.PropertyGetter(t, prop);
                if (g == null) { Plugin.L.LogWarning("Motion: no getter " + prop); return; }
                h.Patch(g, postfix: new HarmonyMethod(typeof(MotionControls).GetMethod(post, BindingFlags.Static | BindingFlags.NonPublic)));
                Plugin.L.LogInfo("Motion: patched MoonInput." + prop);
            }
            catch (Exception e) { Plugin.L.LogWarning("Motion: could not patch " + prop + ": " + e.Message); }
        }

        /// <summary>True while one of the game's menus (or one of ours) is open, where the right stick is a menu control.</summary>
        private static bool InMenu()
        {
            try
            {
                return UiToWorld.PauseCanvas != null || UiToWorld.MainMenuShowing || UiToWorld.ResearchOpen || UiToWorld.RobotMenuOpen
                    || BuildFix.Open || GarageFix.Open || MapFix.Open || WallFix.Open
                    || HeadTracking.ChessActive || Radio.Hovering || VrMenu.Shown;
            }
            catch { return false; }
        }

        // Read both controllers once per frame.
        private static void Poll()
        {
            int f = Time.frameCount;
            if (f == _frame) return;
            _frame = f;
            _rightOk = _leftOk = _leftPoseOk = false;
            _rTrigger = _lTrigger = 0f; _rStick = _lStick = Vector2.zero;
            uint buttons = 0;
            try
            {
                EnsureReflection();
                ulong rid = DeviceId(XRNode.RightHand), lid = DeviceId(XRNode.LeftHand);
                if (rid != 0UL && rid != ulong.MaxValue)
                {
                    _rRot = InputTracking.GetLocalRotation(XRNode.RightHand);
                    _rPos = InputTracking.GetLocalPosition(XRNode.RightHand);
                    _rightOk = !(_rRot.x == 0f && _rRot.y == 0f && _rRot.z == 0f && _rRot.w == 0f);
                    if (!_inputBroken) try
                    {
                        _rTrigger = ReadFloat(rid, _uTrigger); _rStick = ReadVec2(rid, _uAxis);
                    } catch { _inputBroken = true; }
                }
                if (lid != 0UL && lid != ulong.MaxValue)
                {
                    _leftOk = true;
                    _lRot = InputTracking.GetLocalRotation(XRNode.LeftHand);
                    _lPos = InputTracking.GetLocalPosition(XRNode.LeftHand);
                    _leftPoseOk = !(_lRot.x == 0f && _lRot.y == 0f && _lRot.z == 0f && _lRot.w == 0f);
                    if (!_inputBroken) try
                    {
                        _lTrigger = ReadFloat(lid, _uTrigger); _lStick = ReadVec2(lid, _uAxis);
                    } catch { _inputBroken = true; }
                }
                // Preferred source: the Input System's own XR controller devices.
                if (Plugin.MotionInput.Value && XrPadSource.Read(out uint b2, out Vector2 l2, out Vector2 r2, out float lt2, out float rt2))
                {
                    buttons |= b2;
                    if (l2.sqrMagnitude > _lStick.sqrMagnitude) _lStick = l2;
                    if (r2.sqrMagnitude > _rStick.sqrMagnitude) _rStick = r2;
                    _lTrigger = Mathf.Max(_lTrigger, lt2); _rTrigger = Mathf.Max(_rTrigger, rt2);
                }
                // Build menu: the right trigger chooses (with the laser: the card you point at;
                // without: works as A on the highlighted card). Either way the game doesn't see it.
                RawRightTrigger = _rTrigger;
                if (BuildFix.Open)
                {
                    // laser mode: only while pointing at a card (the card under the laser is selected).
                    bool inject = _rTrigger > 0.6f && (!Plugin.BuildMenuLaser.Value || BuildFix.Hovering);
                    if (inject) buttons |= 1u << 6;
                    bool held = _rTrigger > 0.6f;
                    if (held && !_buildTrigHeld && _buildTrigLogs++ < 10)
                        Plugin.L.LogInfo($"Build: right trigger in menu (pointing at a card {BuildFix.Hovering}, sent A {inject})");
                    _buildTrigHeld = held;
                    _rTrigger = 0f;
                }
                // Chess: the right trigger clicks the virtual mouse (at the square the laser points
                // at, see ChessPointer), and doesn't sweep.
                // Garage menu: the same, the trigger is the mouse click there (see GarageFix).
                if (HeadTracking.ChessActive || GarageFix.Open || CargoMenu.Hovering || CargoMenu.TriggerUsed || VrKeyboard.Open || Radio.Hovering || VrMenu.Hovering)
                {
                    _rTrigger = 0f;
                }
                // Right thumb on the thumb rest: the left stick becomes the D-pad (like Quest games) -
                // only once the thumb has rested there for a moment, so brushing it doesn't do it.
                if (XrPadSource.ThumbRest) { if (_restSince < 0f) _restSince = Time.unscaledTime; }
                else _restSince = -1f;
                // While building, the D-pad is needed straight away; walking around, the hold stops
                // an accidental D-pad up (moon map).
                float hold = BuildFix.Building ? 0f : Plugin.ThumbRestHold.Value;
                bool restHeld = _restSince >= 0f && Time.unscaledTime - _restSince >= hold;
                if (Plugin.ThumbRestDpad.Value && restHeld)
                {
                    var d = _lStick;
                    if (d.sqrMagnitude > 0.25f)
                    {
                        if (Mathf.Abs(d.y) >= Mathf.Abs(d.x)) buttons |= d.y > 0f ? 1u << 0 : 1u << 1;
                        else buttons |= d.x < 0f ? 1u << 2 : 1u << 3;
                    }
                    _lStick = Vector2.zero;
                }
                // Both grips held: sticks adjust heights instead of moving you.
                //   right stick up/down = your view height, left stick up/down = tool height.
                if ((buttons & (1u << 10)) != 0 && (buttons & (1u << 11)) != 0)
                {
                    float now = Time.unscaledTime;
                    if (Mathf.Abs(_rStick.y) > 0.6f && now >= _nextViewAdj) { _nextViewAdj = now + 0.3f; HeadTracking.ChangeHeight(_rStick.y > 0f ? 0.05f : -0.05f); }
                    if (Mathf.Abs(_lStick.y) > 0.6f && now >= _nextToolAdj) { _nextToolAdj = now + 0.3f; HeadTracking.ChangeToolHeight(_lStick.y > 0f ? 0.05f : -0.05f); }
                    // ...right stick left/right changes the laser colour...
                    if (Mathf.Abs(_rStick.x) > 0.7f && now >= _nextColourAdj) { _nextColourAdj = now + 0.4f; Laser.CycleColour(_rStick.x > 0f ? 1 : -1); }
                    // ...left stick left/right changes the laser brightness...
                    if (Mathf.Abs(_lStick.x) > 0.7f && now >= _nextBrightAdj) { _nextBrightAdj = now + 0.25f; Laser.ChangeBrightness(_lStick.x > 0f ? 1 : -1); }
                    _lStick = _rStick = Vector2.zero;
                    // ...X turns the laser on/off...
                    bool x = (buttons & (1u << 7)) != 0;
                    if (x && !_laserToggleHeld) Laser.Toggle();
                    _laserToggleHeld = x;
                    buttons &= ~(1u << 7);
                    // ...left stick click hides / shows the HUD...
                    bool lsc = (buttons & (1u << 8)) != 0;
                    if (lsc && !_hudToggleHeld) UiToWorld.ToggleHud();
                    _hudToggleHeld = lsc;
                    buttons &= ~(1u << 8);
                    // ...Y shows / hides the radio on your left wrist...
                    bool y = (buttons & (1u << 4)) != 0;
                    if (y && !_radioToggleHeld && Plugin.RadioEnabled.Value) Radio.ToggleShown();
                    _radioToggleHeld = y;
                    if (y) buttons &= ~((1u << 4) | (1u << 13));   // not Y / Select in the game
                    // ...and A recenters the view (kept away from the game so you don't jump).
                    bool a = (buttons & (1u << 6)) != 0;
                    if (a && !_recenterHeld) { HeadTracking.Recenter(); Plugin.L.LogInfo("Head tracking: recentered (grips + A)"); }
                    _recenterHeld = a;
                    buttons &= ~(1u << 6);
                }
                else { _recenterHeld = false; _laserToggleHeld = false; _hudToggleHeld = false; _radioToggleHeld = false; }
                // Right stick up/down is passed to the game, so it looks up/down the same way
                // left/right turns you - unless the "Right stick look up/down" comfort option is off.
                // Menus still get it (some scroll with the right stick).
                if (!Plugin.RightStickLook.Value && !InMenu()) _rStick.y = 0f;
                _sentL = Dead(_lStick); _sentR = Dead(_rStick); _sentLT = _lTrigger < 0.05f ? 0f : _lTrigger; _sentRT = _rTrigger < 0.05f ? 0f : _rTrigger;
                if (Plugin.MotionInput.Value && (_rightOk || _leftOk))
                    VirtualPad.Send(buttons, Dead(_lStick), Dead(_rStick), _lTrigger < 0.05f ? 0f : _lTrigger, _rTrigger < 0.05f ? 0f : _rTrigger);
                if (!_loggedValues && (_rTrigger > 0.5f || _lTrigger > 0.5f || _lStick.sqrMagnitude > 0.25f || _rStick.sqrMagnitude > 0.25f || buttons != 0))
                {
                    _loggedValues = true;
                    Plugin.L.LogInfo($"Motion: controller readings OK (LT {_lTrigger:F1} RT {_rTrigger:F1} L {_lStick} R {_rStick} buttons {buttons})");
                }
                if (!_loggedInput && (_rightOk || _leftOk))
                {
                    _loggedInput = true;
                    Plugin.L.LogInfo($"Motion: controllers detected (right pose {_rightOk}, left {_leftOk})");
                }
            }
            catch (Exception e)
            {
                _inputBroken = true; // stop retrying stick/trigger reads; hand pose still works
                if (!_loggedErr) { _loggedErr = true; Plugin.L.LogError("Motion: poll error: " + e); }
            }
        }

        private static MethodInfo _mDeviceId, _mFloat, _mVec2, _mBool;
        private static object _uGrip, _uPrimary, _uSecondary, _uStickClick, _uMenu;
        // ---- reticle + laser support
        private static MethodInfo _hideReticle;
        private static PropertyInfo _sweepingProp, _reticleMatProp;
        private static bool _reticleHidden, _loggedReticleErr;
        internal static object Brush;
        internal static bool BrushSweeping;

        /// <summary>True while the player is sweeping (sweep trigger held, or the brush reports it is cleaning).</summary>
        internal static bool SweepHeld()
        {
            Poll();
            if (_rTrigger > 0.3f || BrushSweeping) return true;
            try { var gp = UnityEngine.InputSystem.Gamepad.current; if (gp != null && gp.rightTrigger.isPressed) return true; } catch { }
            return false;
        }

        private static Vector3 _lPos; private static Quaternion _lRot;
        private static bool _leftPoseOk;

        /// <summary>A controller's pose in world space (no aiming tilt).</summary>
        internal static bool TryGetHandPose(bool left, out Vector3 pos, out Quaternion rot)
        {
            pos = default; rot = Quaternion.identity;
            if (!_installed || !Plugin.MotionControlsEnabled.Value) return false;
            Poll();
            if (left ? !_leftPoseOk : !_rightOk) return false;
            return HeadTracking.TrackingToWorld(left ? _lPos : _rPos, left ? _lRot : _rRot, out pos, out rot);
        }

        /// <summary>The right-hand aiming pose in world space (the same one the game's aiming uses).</summary>
        internal static bool TryGetHandAim(out Vector3 pos, out Quaternion rot)
        {
            pos = default; rot = Quaternion.identity;
            if (!_installed || !Plugin.MotionControlsEnabled.Value || !Plugin.MotionHandAim.Value) return false;
            Poll();
            if (!_rightOk) return false;
            if (!HeadTracking.TrackingToWorld(_rPos, _rRot, out var wp, out var wr)) return false;
            pos = wp; rot = wr * Quaternion.Euler(Plugin.HandAimPitch.Value, 0f, 0f);
            return true;
        }

        /// <summary>The brush's reticle material (used to colour the laser), or null.</summary>
        internal static Material ReticleMaterial()
        {
            try
            {
                if (Brush == null) return null;
                if (_reticleMatProp == null) _reticleMatProp = Brush.GetType().GetProperty("reticleMaterial", AnyInst);
                return _reticleMatProp?.GetValue(Brush) as Material;
            }
            catch { return null; }
        }

        private static PropertyInfo _stSweeping, _stVacuuming; private static Type _stType; private static bool _stLogged;
        private static int _toolStateFrame = -100;
        private static bool _toolSweeping, _toolVacuuming;
        /// <summary>True while the game says the held vacuum is vacuuming (read every frame).</summary>
        internal static bool ToolVacuuming => Time.frameCount - _toolStateFrame <= 2 && _toolVacuuming;
        /// <summary>True while the game says the held tool is sweeping (read every frame).</summary>
        internal static bool ToolSweeping => Time.frameCount - _toolStateFrame <= 2 && _toolSweeping;

        private static void ToolStatePost(object __instance)
        {
            try
            {
                if (__instance == null) return;
                var t = __instance.GetType();
                if (t != _stType)
                {
                    _stType = t;
                    _stSweeping = t.GetProperty("Sweeping", AnyInst);
                    _stVacuuming = t.GetProperty("Vacuuming", AnyInst);
                    if (!_stLogged) { _stLogged = true; Plugin.L.LogInfo($"Motion: tool state - sweeping flag {(_stSweeping != null ? "found" : "missing")}, vacuuming flag {(_stVacuuming != null ? "found" : "missing")}"); }
                }
                _toolSweeping = _stSweeping != null && _stSweeping.GetValue(__instance) is bool s && s;
                _toolVacuuming = _stVacuuming != null && _stVacuuming.GetValue(__instance) is bool v && v;
                _toolStateFrame = Time.frameCount;
            }
            catch { _toolSweeping = _toolVacuuming = false; }
        }

        private static bool ReticlePre(object __instance)
        {
            try
            {
                Brush = __instance;
                if (_sweepingProp == null) _sweepingProp = __instance.GetType().GetProperty("Sweeping", AnyInst);
                BrushSweeping = _sweepingProp != null && _sweepingProp.GetValue(__instance) is bool b && b;
                bool hide = Plugin.HideReticle.Value
                            || (Plugin.MotionControlsEnabled.Value && Plugin.HideReticleWhileSweeping.Value && SweepHeld());
                if (!hide)
                {
                    _reticleHidden = false;
                    return true;            // draw the reticle as normal
                }
                if (!_reticleHidden)
                {
                    _reticleHidden = true;
                    _hideReticle?.Invoke(__instance, null);
                }
                return false;               // skip drawing it while sweeping
            }
            catch (Exception e)
            {
                if (!_loggedReticleErr) { _loggedReticleErr = true; Plugin.L.LogError("Motion: reticle hide error: " + (e.InnerException ?? e)); }
                return true;
            }
        }

        private static bool _reflected, _inputBroken;
        private static object _uTrigger, _uAxis;
        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags AnyInst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private static MethodInfo Find(Type t, string name, int paramCount)
        {
            foreach (var m in t.GetMethods(AnyStatic))
                if (m.Name == name && m.GetParameters().Length == paramCount) return m;
            return null;
        }

        // Unity's string-taking functions are broken under this loader, so we call the raw
        // "_Injected" versions and hand them a pinned UTF-16 string wrapper ourselves.
        internal static unsafe object MakeSpan(Type wrapperType, string text)
        {
            var handle = System.Runtime.InteropServices.GCHandle.Alloc(text, System.Runtime.InteropServices.GCHandleType.Pinned);
            IntPtr ptr = handle.AddrOfPinnedObject();
            object boxed = Activator.CreateInstance(wrapperType);
            bool setPtr = false, setLen = false;
            foreach (var f in wrapperType.GetFields(AnyInst))
            {
                if (f.FieldType == typeof(int)) { f.SetValue(boxed, text.Length); setLen = true; }
                else if (f.FieldType == typeof(IntPtr)) { f.SetValue(boxed, ptr); setPtr = true; }
                else if (f.FieldType.IsPointer) { f.SetValue(boxed, Pointer.Box((void*)ptr, f.FieldType)); setPtr = true; }
            }
            if (!setPtr || !setLen)
            {
                var names = "";
                foreach (var f in wrapperType.GetFields(AnyInst)) names += f.FieldType.Name + " " + f.Name + "; ";
                foreach (var pr in wrapperType.GetProperties(AnyInst)) names += "[prop] " + pr.PropertyType.Name + " " + pr.Name + "; ";
                throw new Exception("span wrapper layout not understood: " + wrapperType.FullName + " { " + names + "}");
            }
            return boxed;
        }

        private static void EnsureReflection()
        {
            if (_reflected) return;
            _reflected = true;
            _mDeviceId = Find(typeof(InputTracking), "GetDeviceIdAtXRNode", 1);
            _mFloat = Find(typeof(InputDevices), "TryGetFeatureValue_float_Injected", 3);
            _mVec2 = Find(typeof(InputDevices), "TryGetFeatureValue_Vector2f_Injected", 3);
            _mBool = Find(typeof(InputDevices), "TryGetFeatureValue_bool_Injected", 3);
            Plugin.L.LogInfo($"Motion: input functions found: id={_mDeviceId != null} float={_mFloat != null} vec2={_mVec2 != null}");
            if (_mFloat != null)
            {
                var wt = _mFloat.GetParameters()[1].ParameterType;
                if (wt.IsByRef) wt = wt.GetElementType();
                _uTrigger = MakeSpan(wt, "Trigger");
                _uAxis = MakeSpan(wt, "Primary2DAxis");
                _uGrip = MakeSpan(wt, "Grip");
                _uPrimary = MakeSpan(wt, "PrimaryButton");
                _uSecondary = MakeSpan(wt, "SecondaryButton");
                _uStickClick = MakeSpan(wt, "Primary2DAxisClick");
                _uMenu = MakeSpan(wt, "MenuButton");
            }
        }

        private static ulong DeviceId(XRNode node)
        {
            if (_mDeviceId == null) return 0UL;
            return Convert.ToUInt64(_mDeviceId.Invoke(null, new object[] { node }));
        }

        private static float ReadFloat(ulong id, object usage)
        {
            if (_mFloat == null || usage == null) return 0f;
            var args = new object[] { id, usage, 0f };
            return (bool)_mFloat.Invoke(null, args) ? (float)args[2] : 0f;
        }

        private static bool ReadBool(ulong id, object usage)
        {
            if (_mBool == null || usage == null) return false;
            var args = new object[] { id, usage, false };
            return (bool)_mBool.Invoke(null, args) && (bool)args[2];
        }

        private static Vector2 ReadVec2(ulong id, object usage)
        {
            if (_mVec2 == null || usage == null) return Vector2.zero;
            var args = new object[] { id, usage, Vector2.zero };
            return (bool)_mVec2.Invoke(null, args) ? (Vector2)args[2] : Vector2.zero;
        }

        // While the brush runs its per-frame logic, temporarily put the game camera where the
        // right hand is (aimed along the controller), so aiming/cleaning follows the hand.
        private static Transform _swapped;
        private static Vector3 _savedPos; private static Quaternion _savedRot;

        private static int _depth;

        internal static float RawRightTrigger;
        private static bool _radioToggleHeld;
        private static float _restSince = -1f;
        private static bool _buildTrigHeld; private static int _buildTrigLogs;
        internal static void HandAimBegin() => BrushPre();
        internal static void HandAimEnd() => BrushPost();

        private static void BrushPre()
        {
            if (_depth++ > 0) return;   // already aiming from the hand (nested call)
            try
            {
                _swapped = null;
                if (!Plugin.MotionControlsEnabled.Value) return;
                // At the chess / air hockey table the game drives its own camera; moving it to the
                // hand there feeds back into the game's camera and flips the view.
                if (HeadTracking.ViewOverrideActive || HeadTracking.TableSessionActive) return;
                Poll();
                if (!_rightOk) return;
                Vector3 wp; Quaternion wr;
                if (!HeadTracking.TrackingToWorld(_rPos, _rRot, out wp, out wr)) return;
                var main = Camera.main;
                if (main == null) return;
                var aim = wr * Quaternion.Euler(Plugin.HandAimPitch.Value, 0f, 0f);
                var t = main.transform;
                _savedPos = t.position; _savedRot = t.rotation;
                t.SetPositionAndRotation(wp, aim);
                HandPos = wp; HandRot = aim; HandFrame = Time.frameCount;
                _swapped = t;
                if (!_loggedRay) { _loggedRay = true; Plugin.L.LogInfo($"Motion: aiming from hand at {wp}"); }
            }
            catch (Exception e)
            {
                if (!_loggedErr) { _loggedErr = true; Plugin.L.LogError("Motion: brush prefix error: " + e); }
            }
        }

        // Hand aiming for one type's Update, skipped while a property says it's busy
        // (bool property true, or object property set).
        private static readonly System.Collections.Generic.Dictionary<Type, PropertyInfo> _guards = new System.Collections.Generic.Dictionary<Type, PropertyInfo>();
        private static void HookGuarded(Harmony h, string typeName, string busyProp, bool isObject)
        {
            try
            {
                var t = AccessTools.TypeByName(typeName);
                var upd = t != null ? AccessTools.Method(t, "Update") : null;
                if (upd == null) { Plugin.L.LogWarning($"Motion: {typeName}.Update not found for hand aiming"); return; }
                _guards[t] = AccessTools.Property(t, busyProp);
                h.Patch(upd, prefix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(GuardPre), BindingFlags.Static | BindingFlags.NonPublic)),
                             postfix: new HarmonyMethod(typeof(MotionControls).GetMethod(nameof(GuardPost), BindingFlags.Static | BindingFlags.NonPublic)));
                Plugin.L.LogInfo($"Motion: hand-aimed prompts for {t.Name} (paused while {busyProp})");
            }
            catch (Exception e) { Plugin.L.LogWarning($"Motion: could not hook {typeName}: {e.Message}"); }
        }

        private static void GuardPre(object __instance, out bool __state)
        {
            __state = false;
            try
            {
                if (__instance != null && _guards.TryGetValue(__instance.GetType(), out var p) && p != null)
                {
                    var v = p.GetValue(__instance);
                    if (v is bool b ? b : v != null) return;   // busy: leave the game's own aiming alone
                }
                BrushPre();
                __state = true;
            }
            catch { }
        }

        private static void GuardPost(bool __state)
        {
            if (__state) BrushPost();
        }

        private static void BrushPost()
        {
            if (--_depth > 0) return;
            _depth = 0;
            try { if (_swapped != null) _swapped.SetPositionAndRotation(_savedPos, _savedRot); } catch { }
            _swapped = null;
        }

        // Coffee cup: keep the held mug in the right hand once the game has placed it for this frame.
        private static PropertyInfo _coffeeView, _coffeeHolding;
        private static bool _loggedCoffeeErr;

        private static void CoffeePost(object __instance)
        {
            bool holding = false;
            try
            {
                var t = __instance.GetType();
                // Tracked even when the cup isn't moved for you: the laser hides while you hold coffee.
                if (_coffeeHolding == null || _coffeeHolding.DeclaringType != t) _coffeeHolding = AccessTools.Property(t, "Holding");
                holding = _coffeeHolding != null && _coffeeHolding.GetValue(__instance) is bool h && h;
            }
            catch { }
            Laser.CoffeeHeld(holding);
            if (!holding) return;
            try
            {
                if (!Plugin.CoffeeCupInHand.Value || !Plugin.MotionControlsEnabled.Value) return;
                var t = __instance.GetType();
                if (_coffeeView == null || _coffeeView.DeclaringType != t) _coffeeView = AccessTools.Property(t, "view");
                if (_coffeeView == null) return;
                var view = _coffeeView.GetValue(__instance) as Transform;
                if (view == null || !view.gameObject.activeSelf) return;
                if (!TryGetHandPose(false, out var hp, out var hr)) return;
                var offset = new Vector3(Plugin.CoffeeCupOffsetX.Value, Plugin.CoffeeCupOffsetY.Value, Plugin.CoffeeCupOffsetZ.Value);
                view.SetPositionAndRotation(hp + hr * offset, hr * Quaternion.Euler(0f, 0f, 0f));
            }
            catch (Exception e)
            {
                if (!_loggedCoffeeErr) { _loggedCoffeeErr = true; Plugin.L.LogError("Motion: coffee cup error: " + (e.InnerException ?? e)); }
            }
        }

    }
}
