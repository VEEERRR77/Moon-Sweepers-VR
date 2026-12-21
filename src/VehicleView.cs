// In-vehicle driver view: while you're in a vehicle, your eyes sit in the driver's seat inside
// the vehicle instead of the game's third-person chase camera behind it.
//
// The game's own seated first-person view is tried first (MoonWalker.seatedFirstPerson), but the
// prototype vehicles don't use it, so the mod places the view itself, the same way the chess and
// air hockey seated views work: at render time the VR camera is put at the seat (plus an eye
// height), facing the way the vehicle faces, with your head tracking on top. Hands, laser and
// menus follow that view. The game's camera itself is not changed, so nothing in the game moves.
// Turned off with [VR UI] Vehicle Driver View = false (or VR Settings > Vehicle driver view).
using System;
using System.Reflection;
using UnityEngine;

namespace MoonXrStarter
{
    internal static class VehicleView
    {
        private const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static MoonCleaners.MoonWalker _walkerObj;
        private static PropertyInfo _riding, _mounted, _seat, _seatedFp, _seatedFpNow;
        private static (bool, bool, bool) _lastFlags;
        private static int _flagLogs;
        private static float _nextFind;
        private static bool _broken, _wasRiding, _changed, _origSeatedFp, _riding_now, _loggedPose;

        private static object Get(PropertyInfo p) { try { return p?.GetValue(_walkerObj); } catch { return null; } }
        private static bool GetBool(PropertyInfo p) => Get(p) is bool b && b;

        private static bool Find()
        {
            if (_walkerObj != null)
            {
                try { if (!_walkerObj.WasCollected && _walkerObj.gameObject.activeInHierarchy) return true; } catch { }
                _walkerObj = null;
            }
            if (Time.unscaledTime < _nextFind) return false;
            _nextFind = Time.unscaledTime + 2f;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<MoonCleaners.MoonWalker>()))
            {
                var w = o.TryCast<MoonCleaners.MoonWalker>();
                if (w == null || !w.gameObject.scene.IsValid() || !w.gameObject.activeInHierarchy) continue;
                _walkerObj = w;
                break;
            }
            if (_walkerObj == null) return false;
            var t = _walkerObj.GetType();
            if (_mounted == null && _seat == null)
            {
                _riding = t.GetProperty("Riding", F);
                _mounted = t.GetProperty("mountedVehicle", F);
                _seat = t.GetProperty("vehicleSeat", F);
                _seatedFp = t.GetProperty("seatedFirstPerson", F);
                _seatedFpNow = t.GetProperty("SeatedFirstPerson", F);
                Plugin.L.LogInfo($"Vehicle view: ready (mounted vehicle {(_mounted != null ? "ok" : "missing")}, vehicle seat {(_seat != null ? "ok" : "missing")} {_seat?.PropertyType.Name}, game seated view {(_seatedFp != null ? "ok" : "missing")})");
                if (_mounted == null && _seat == null) { _broken = true; return false; }
            }
            return true;
        }

        // In a vehicle = the game has you mounted on one. The game's "Riding" flag is something
        // else (it stayed off while driving), so it's only logged.
        private static bool Riding()
        {
            bool mounted = _mounted != null && IsSet(Get(_mounted));
            bool seat = _seat != null && IsSet(Get(_seat));
            bool riding = _riding != null && GetBool(_riding);
            if ((mounted, seat, riding) != _lastFlags && _flagLogs < 20)
            {
                _flagLogs++;
                Plugin.L.LogInfo($"Vehicle view: mounted vehicle {mounted}, vehicle seat {seat}, riding {riding}");
            }
            _lastFlags = (mounted, seat, riding);
            return _mounted != null ? mounted : seat;
        }

        private static bool IsSet(object v)
        {
            if (v == null) return false;
            if (v is int i) return i >= 0;
            if (v is bool b) return b;
            if (v is UnityEngine.Object uo) { try { return uo != null && !uo.WasCollected; } catch { return false; } }
            return true;
        }

        private static string _tpRaw; private static string[] _tpNames = new string[0];
        private static bool ThirdPerson(string vehicleName)
        {
            string raw = Plugin.VehicleThirdPerson.Value ?? "";
            if (raw != _tpRaw)
            {
                _tpRaw = raw;
                var l = new System.Collections.Generic.List<string>();
                foreach (var p in raw.Split(',')) { var x = p.Trim(); if (x.Length > 0) l.Add(x); }
                _tpNames = l.ToArray();
            }
            foreach (var n in _tpNames)
                if (vehicleName.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // Your own head (helmet, visor, hair...) right in front of the seat view: drawn as shadow
        // only while you're in the driver's seat view, put back when you get out. Picked by name,
        // or as any small part of your own player model close to where your eyes are.
        private static readonly System.Collections.Generic.List<Renderer> _hidden = new System.Collections.Generic.List<Renderer>();
        private static readonly System.Collections.Generic.List<UnityEngine.Rendering.ShadowCastingMode> _hiddenMode = new System.Collections.Generic.List<UnityEngine.Rendering.ShadowCastingMode>();
        private static bool _headDone, _loggedParts;
        private static int _headFrame;
        private static readonly string[] HeadWords = { "head", "helmet", "visor", "face", "hair", "neck", "eye", "glass", "hat", "cap" };
        private static void HideHead(Vector3 eye, Transform veh)
        {
            _headFrame = Time.frameCount;
            if (_headDone || !Plugin.VehicleHideHead.Value || _walkerObj == null) return;
            _headDone = true;
            try
            {
                var names = new System.Collections.Generic.List<string>();
                foreach (var r in _walkerObj.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled) continue;
                    if (veh != null && r.transform.IsChildOf(veh)) continue;   // never the vehicle itself
                    string n = r.gameObject.name;
                    bool byName = false;
                    foreach (var w in HeadWords) if (n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) { byName = true; break; }
                    var b = r.bounds;
                    bool near = b.extents.magnitude < 0.45f && (b.center - eye).magnitude < Plugin.VehicleEyeForward.Value + 0.35f;
                    if (!_loggedParts) names.Add($"{n} ({(b.center - eye).magnitude:F2} m, size {b.extents.magnitude:F2})");
                    if (!byName && !near) continue;
                    _hidden.Add(r); _hiddenMode.Add(r.shadowCastingMode);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
                if (!_loggedParts) { _loggedParts = true; Plugin.L.LogInfo("Vehicle view: your model's parts: " + string.Join(", ", names)); }
                Plugin.L.LogInfo($"Vehicle view: hid {_hidden.Count} head part(s)");
            }
            catch (Exception e) { Plugin.L.LogInfo("Vehicle view: could not hide your head: " + e.Message); }
        }

        private static void ShowHead()
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                try { var r = _hidden[i]; if (r != null && !r.WasCollected) r.shadowCastingMode = _hiddenMode[i]; } catch { }
            }
            _hidden.Clear(); _hiddenMode.Clear(); _headDone = false;
        }

        // Right stick click (on release, and not when both sticks were clicked together - that
        // recenters the view) swaps first / third person for the rest of the ride. Read from every
        // gamepad, so it works with the motion controllers (sent as a virtual gamepad) and a real pad.
        private static bool _swapped, _r3Held, _r3Spoiled;
        private static void CheckSwap()
        {
            bool r3 = false, l3 = false, bumpers = false;
            try
            {
                foreach (var pad in UnityEngine.InputSystem.Gamepad.all)
                {
                    if (pad == null) continue;
                    if (pad.rightStickButton.isPressed) r3 = true;
                    if (pad.leftStickButton.isPressed) l3 = true;
                    if (pad.leftShoulder.isPressed && pad.rightShoulder.isPressed) bumpers = true;
                }
            }
            catch { return; }
            if (r3)
            {
                if (!_r3Held) { _r3Held = true; _r3Spoiled = false; }
                if (l3 || bumpers) _r3Spoiled = true;
            }
            else if (_r3Held)
            {
                _r3Held = false;
                if (_r3Spoiled) return;
                _swapped = !_swapped; _loggedPose = false;
                Plugin.L.LogInfo("Vehicle view: right stick click - view swapped");
            }
        }

        /// <summary>True while you're in (or on) a vehicle.</summary>
        internal static bool InVehicle => _riding_now;

        internal static void Tick()
        {
            // Out of the seat view (got out, chase-view vehicle, setting off): head back.
            if (_headDone && Time.frameCount - _headFrame > 3) ShowHead();
            if (_broken || Plugin.VehicleDriverView == null || !Plugin.VehicleDriverView.Value || !XrStarter.Started) { _riding_now = false; return; }
            try
            {
                if (!Find()) { _riding_now = false; return; }
                bool riding = Riding();
                if (riding && !_wasRiding)
                {
                    _loggedPose = false; _swapped = false;
                    // Ask the game for its own seated view too (used by vehicles that have one).
                    if (_seatedFp != null && _seatedFp.PropertyType == typeof(bool))
                    {
                        _origSeatedFp = GetBool(_seatedFp);
                        if (!_origSeatedFp) { _seatedFp.SetValue(_walkerObj, true); _changed = true; }
                    }
                    Plugin.L.LogInfo("Vehicle view: got in");
                }
                else if (!riding && _wasRiding)
                {
                    if (_changed && _seatedFp != null) { try { _seatedFp.SetValue(_walkerObj, _origSeatedFp); } catch { } }
                    _changed = false;
                    Plugin.L.LogInfo("Vehicle view: got out");
                }
                _wasRiding = riding;
                _riding_now = riding;
                if (riding) CheckSwap();
                else _r3Held = false;
            }
            catch (Exception e)
            {
                _broken = true; _riding_now = false;
                Plugin.L.LogWarning("Vehicle view: switched off after an error: " + (e.InnerException ?? e).Message);
            }
        }

        /// <summary>
        /// Called at render time: where your eyes go while driving (seat + eye height, facing the
        /// way the vehicle faces). False when not in a vehicle, or the game's own seated view is on.
        /// </summary>
        internal static bool TryGetSeatPose(out Vector3 pos, out Quaternion rot)
        {
            pos = default; rot = Quaternion.identity;
            if (!_riding_now || _broken || !Plugin.VehicleDriverView.Value) return false;
            try
            {
                if (_seatedFpNow != null && GetBool(_seatedFpNow)) return false;   // the game's own seated view is showing
                var seat = Get(_seat) as Transform;
                Transform veh = null;
                var mv = Get(_mounted);
                if (mv is Component c) veh = c.transform;
                if (seat == null && veh == null) return false;
                // Vehicles without a usable cab (Leviathan: black windscreen) keep the game's chase view.
                // Vehicles on the Vehicle Third Person list are always in the chase view. In the
                // others, clicking the right stick swaps to the chase view and back.
                bool locked = veh != null && ThirdPerson(veh.name);
                bool chase = locked || _swapped;
                if (chase)
                {
                    if (!_loggedPose) { _loggedPose = true; Plugin.L.LogInfo($"Vehicle view: '{(veh != null ? veh.name : "-")}' in the game's third-person view{(locked ? " (Vehicle Third Person list)" : " (swapped with the right stick)")}"); }
                    return false;
                }
                var basis = veh != null ? veh : seat;
                Vector3 up = basis.up;
                Vector3 fwd = Vector3.ProjectOnPlane(basis.forward, up);
                if (fwd.sqrMagnitude < 1e-6f) return false;
                fwd.Normalize();
                fwd = Quaternion.AngleAxis(Plugin.VehicleViewTurn.Value, up) * fwd;
                Vector3 at = seat != null ? seat.position : veh.position;
                pos = at + up * Plugin.VehicleEyeHeight.Value + fwd * Plugin.VehicleEyeForward.Value;
                rot = Quaternion.LookRotation(fwd, up);
                HideHead(pos, veh);
                if (!_loggedPose)
                {
                    _loggedPose = true;
                    float dot = seat != null && veh != null ? Vector3.Dot(seat.forward, veh.forward) : 1f;
                    Plugin.L.LogInfo($"Vehicle view: driver's seat view on (seat '{(seat != null ? seat.name : "-")}', vehicle '{(veh != null ? veh.name : "-")}', seat faces the vehicle's way {dot:F2})");
                }
                return true;
            }
            catch { return false; }
        }
    }
}
