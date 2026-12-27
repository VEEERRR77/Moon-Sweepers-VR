// Moon XR Starter: starts Unity 6's XR display/input subsystems (OpenVR) so UUVR's
// VR camera actually renders to the headset. UUVR's legacy XRSettings.enabled path
// does nothing on Unity 6, so this does the modern equivalent directly.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace MoonXrStarter
{
    [BepInPlugin("claude.moonxrstarter", "Moon XR Starter", Version)]
    public class Plugin : BasePlugin
    {
        /// <summary>The mod's version; keep in step with the GitHub release tag (v1.5.3 etc.).</summary>
        internal const string Version = "1.7.2";
        internal static BepInEx.Configuration.ConfigEntry<bool> CheckForUpdates;
        internal static BepInEx.Configuration.ConfigEntry<float> BuildMenuWidth, GarageMenuDistance, GarageMenuSize;
        internal static BepInEx.Configuration.ConfigEntry<float> ResearchMenuSize, ResearchMenuDistance, RobotMenuSize, RobotMenuDistance;
        internal static BepInEx.Configuration.ConfigEntry<bool> RightStickLook, VehicleDriverView, DisableFlickerEffects;
        internal static BepInEx.Configuration.ConfigEntry<string> FlickerEffects;
        internal static BepInEx.Configuration.ConfigEntry<float> VacuumPullIn;
        internal static BepInEx.Configuration.ConfigEntry<float> VehicleEyeHeight, VehicleEyeForward, VehicleViewTurn, VrNearClip, PinballNearClip;
        internal static BepInEx.Configuration.ConfigEntry<bool> DisableBloom, VehicleHideHead, PauseCinema, VacuumStraightInUse, StartSteamVr;
        internal static BepInEx.Configuration.ConfigEntry<float> CinemaDistance, CinemaWidth, VacuumRoll, ResearchAimAssist, AimAssistRadius, VacuumUseTurn;
        internal static BepInEx.Configuration.ConfigEntry<string> AimAssistVehicles;
        internal static BepInEx.Configuration.ConfigEntry<string> VehicleThirdPerson, LaserClickMenus;
        internal static BepInEx.Configuration.ConfigEntry<float> VacuumRaise, VacuumCloser, TabletOffsetX, TabletOffsetY, TabletOffsetZ;
        internal static BepInEx.Configuration.ConfigEntry<bool> PerfLog, NameTagsEnabled;
        internal static BepInEx.Configuration.ConfigEntry<float> NameTagsDistance, NameTagsSize;
        internal static BepInEx.Configuration.ConfigEntry<bool> RadioEnabled, RadioShown;
        internal static BepInEx.Configuration.ConfigEntry<string> RadioStations;
        internal static BepInEx.Configuration.ConfigEntry<int> RadioStation;
        internal static BepInEx.Configuration.ConfigEntry<float> RadioVolume, RadioHeight, RadioWidth;
        internal static ManualLogSource L;
        internal static BepInEx.Configuration.ConfigEntry<float> UiDistance;
        internal static BepInEx.Configuration.ConfigEntry<bool> HeadTrackingEnabled;
        internal static BepInEx.Configuration.ConfigEntry<bool> MinigameDiagnostics;
        internal static BepInEx.Configuration.ConfigEntry<bool> HockeyKeepView;
        internal static BepInEx.Configuration.ConfigEntry<float> HockeyEyeHeight;
        internal static BepInEx.Configuration.ConfigEntry<float> HockeyEndGap;
        internal static BepInEx.Configuration.ConfigEntry<float> HockeySideOffset;
        internal static BepInEx.Configuration.ConfigEntry<string> HockeyPlayerEnd;
        internal static BepInEx.Configuration.ConfigEntry<bool> ChessSeatedView;
        internal static BepInEx.Configuration.ConfigEntry<float> ChessEyeHeight;
        internal static BepInEx.Configuration.ConfigEntry<float> ChessLean;
        internal static BepInEx.Configuration.ConfigEntry<bool> ChessLightOdd;
        internal static BepInEx.Configuration.ConfigEntry<bool> PositionTracking;
        internal static BepInEx.Configuration.ConfigEntry<float> HeadHeightOffset;
        internal static BepInEx.Configuration.ConfigEntry<float> ToolHeightOffset;
        internal static BepInEx.Configuration.ConfigEntry<float> BrushPullIn, BrushLower, BrushOffsetFade, BrushCloser, HammerOffsetX, HammerOffsetY, HammerOffsetZ;
        internal static BepInEx.Configuration.ConfigEntry<float> UiWidth;
        internal static BepInEx.Configuration.ConfigEntry<float> UiHeightOffset;
        internal static BepInEx.Configuration.ConfigEntry<float> ManualWidth;
        internal static BepInEx.Configuration.ConfigEntry<bool> ManualFaceOn;
        internal static BepInEx.Configuration.ConfigEntry<float> MainMenuDistance;
        internal static BepInEx.Configuration.ConfigEntry<float> ManualMargin;
        internal static BepInEx.Configuration.ConfigEntry<float> CompassScale, CompassRaise, ToolbarScale, ToolbarLower;
        internal static BepInEx.Configuration.ConfigEntry<bool> HideHud, ThumbRestDpad, FullViewLoading, BuildMenuLaser;
        internal static BepInEx.Configuration.ConfigEntry<float> ThumbRestHold;
        internal static BepInEx.Configuration.ConfigEntry<float> MapWidth, TeleportScale, ToolsScreenWidth, LoadingLogoSize, IntroLower, StudioIntroLogoSize, StudioIntroSpeed;
        internal static BepInEx.Configuration.ConfigEntry<string> HudScreens;
        internal static BepInEx.Configuration.ConfigEntry<string> HandHud, HudMode;
        internal static BepInEx.Configuration.ConfigEntry<string> HandHudCanvases;
        internal static BepInEx.Configuration.ConfigEntry<float> HandHudWidth;
        internal static BepInEx.Configuration.ConfigEntry<float> HandHudHeight;
        internal static BepInEx.Configuration.ConfigEntry<bool> CoffeeCupInHand;
        internal static BepInEx.Configuration.ConfigEntry<float> CoffeeCupOffsetX, CoffeeCupOffsetY, CoffeeCupOffsetZ;
        internal static BepInEx.Configuration.ConfigEntry<float> UiSmoothing;
        internal static BepInEx.Configuration.ConfigEntry<bool> UiRenderTimePlacement;
        internal static BepInEx.Configuration.ConfigEntry<bool> MotionControlsEnabled;
        internal static BepInEx.Configuration.ConfigEntry<float> HandAimPitch;
        internal static BepInEx.Configuration.ConfigEntry<bool> HideReticleWhileSweeping;
        internal static BepInEx.Configuration.ConfigEntry<bool> HideReticle;
        internal static BepInEx.Configuration.ConfigEntry<float> LaserBrightness;
        internal static BepInEx.Configuration.ConfigEntry<string> LaserColour;
        internal static BepInEx.Configuration.ConfigEntry<bool> DisableVignette;
        internal static BepInEx.Configuration.ConfigEntry<string> UiHideElements;
        internal static BepInEx.Configuration.ConfigEntry<bool> UiLogElements;
        internal static BepInEx.Configuration.ConfigEntry<bool> LaserPointer;
        internal static BepInEx.Configuration.ConfigEntry<float> LaserLength;
        internal static BepInEx.Configuration.ConfigEntry<bool> MotionHandAim;
        internal static BepInEx.Configuration.ConfigEntry<bool> MotionInput;
        internal static BepInEx.Configuration.ConfigEntry<bool> HandInteraction;
        internal static BepInEx.Configuration.ConfigEntry<bool> DisableMotionBlur;
        internal static BepInEx.Configuration.ConfigEntry<bool> HideBrokenPink;

        public override void Load()
        {
            L = Log;
            HockeyKeepView = Config.Bind("Air Hockey VR", "Keep Normal View", true, "Use an upright VR viewpoint at the local player's air hockey goal. Keeps vanilla thumbstick paddle and puck collision logic.");
            HockeyEyeHeight = Config.Bind("Air Hockey VR", "Eye Height Above Table Base", 1.85f, "Eye anchor metres above the Air hockey parent origin (before the existing global headset height offset). Try 1.65 to 2.05 if needed.");
            HockeyEndGap = Config.Bind("Air Hockey VR", "Distance Behind End", 0.35f, "Distance in metres behind the player's end of the table; higher moves farther away.");
            HockeySideOffset = Config.Bind("Air Hockey VR", "Side Offset", 0f, "Offset sideways across the table in metres, relative to the goal you play from.");
            HockeyPlayerEnd = Config.Bind("Air Hockey VR", "Player End", "Auto", "Auto picks the goal closest to the local game's camera when hockey starts. For opposite-side multiplayer or incorrect automatic selection, set Left or Right (the names are game object labels, not colors). Each player's PC can use a different setting.");
            ChessSeatedView = Config.Bind("Chess VR", "Seated View", true, "Sit in the chair at a chess table instead of the game's high top-down camera. Off: leave the game's chess camera alone.");
            ChessEyeHeight = Config.Bind("Chess VR", "Eye Height Above Seat", 0.75f, "Eye height above the seat, in metres (before the existing global headset height offset). Try 0.6 to 0.9.");
            ChessLightOdd = Config.Bind("Chess VR", "Flip Move Dot Colours", false, "Move dots are drawn black on the light squares so you can see them. If they come out black on the dark squares instead, set this to true.");
            ChessLean = Config.Bind("Chess VR", "Lean Toward Table", 0.1f, "Lean this many metres toward the table from the seat. 0 = exactly above the seat.");
            RadioEnabled = Config.Bind("Radio", "Enabled", true, "Internet radio on your left wrist. Show / hide the panel with both grips + Y; point the laser at its buttons and pull the right trigger.");
            RadioShown = Config.Bind("Radio", "Panel Shown", false, "Whether the radio panel is showing (both grips + Y toggles it).");
            RadioStations = Config.Bind("Radio", "Stations", "SomaFM Space Station|https://ice1.somafm.com/spacestation-128-mp3; SomaFM Deep Space One|https://ice1.somafm.com/deepspaceone-128-mp3; SomaFM Groove Salad|https://ice1.somafm.com/groovesalad-128-mp3; SomaFM Secret Agent|https://ice1.somafm.com/secretagent-128-mp3; SomaFM DEF CON Radio|https://ice1.somafm.com/defcon-128-mp3; Radio Paradise|https://stream.radioparadise.com/mp3-128", "Radio stations as Name|stream URL, separated by semicolons. Most MP3 / AAC internet radio streams work (the direct stream address, not a web page).");
            RadioStation = Config.Bind("Radio", "Station", 0, "Which station in the list was last chosen (0 = first).");
            RadioVolume = Config.Bind("Radio", "Volume", 0.5f, "Radio volume, 0 to 1 (separate from the game's own volume).");
            RadioHeight = Config.Bind("Radio", "Height Above Hand", 0.2f, "How far above your left hand the radio panel floats, in metres.");
            RadioWidth = Config.Bind("Radio", "Width", 0.3f, "Width of the radio panel, in metres.");
            NameTagsEnabled = Config.Bind("Name Tags", "Enabled", true, "Show other players' names floating above their heads in VR (instead of the game's flat on-screen tags).");
            NameTagsDistance = Config.Bind("Name Tags", "Max Distance", 100f, "Hide name tags of players further away than this, in metres.");
            NameTagsSize = Config.Bind("Name Tags", "Size", 1f, "Size of the name tags (1 = normal).");
            CheckForUpdates = Config.Bind("Updates", "Check For Updates", true, "At start-up, check GitHub for a newer Moon Sweepers VR release and show a notice above the main menu if there is one. Nothing is downloaded or installed.");
            PerfLog = Config.Bind("Diagnostics", "Performance Log", false, "Log how long the mod's own work takes, any slow pieces, and frames under 20 fps (to find stutters). Only writes to the log.");
            MinigameDiagnostics = Config.Bind("Diagnostics", "Table Camera Probe", false, "Log camera poses and nearby named chess/air-hockey objects about once per second. Disable after testing.");
            HeadTrackingEnabled = Config.Bind("Head Tracking", "Enabled", true, "Apply headset rotation/position to the game camera.");
            PositionTracking = Config.Bind("Head Tracking", "Position Tracking", true, "Also apply head position (lean). Turn off for rotation only.");
            HeadHeightOffset = Config.Bind("Head Tracking", "Height Offset", -0.2f, "Raises (+) or lowers (-) your view, in metres. Adjust in-game with LB+RB + D-pad up/down, or F11/F10.");
            ToolHeightOffset = Config.Bind("Head Tracking", "Tool Height Offset", -0.25f, "Moves your held tool up (+) or down (-) without moving your view, in metres. Adjust in-game with LB+RB + D-pad right/left.");
            BrushPullIn = Config.Bind("Motion Controls", "Brush Pull In", 0.5f, "Motion controls: how far a held brush is pulled in toward your hand when you're not sweeping (0 = as before, 1 = right in your hand). The brush on the floor while sweeping is not affected.");
            BrushLower = Config.Bind("Motion Controls", "Brush Lower", 0.15f, "Motion controls: how far a held brush is lowered when you're not sweeping, in metres. The brush on the floor while sweeping is not affected.");
            BrushCloser = Config.Bind("Motion Controls", "Brush Closer To Body", 0.5f, "Motion controls: how far a held brush is moved back toward your body when you're not sweeping, in metres. The brush on the floor while sweeping is not affected.");
            HammerOffsetX = Config.Bind("Motion Controls", "Hammer Offset X", 0f, "Motion controls: the hammer sits in your right hand; nudge it right (+) / left (-), in metres, relative to the controller.");
            HammerOffsetY = Config.Bind("Motion Controls", "Hammer Offset Y", 0f, "Motion controls: nudge the hammer up (+) / down (-) relative to the controller, in metres.");
            HammerOffsetZ = Config.Bind("Motion Controls", "Hammer Offset Z", 0f, "Motion controls: nudge the hammer forward (+) / back (-) along the controller, in metres.");
            VacuumRaise = Config.Bind("Motion Controls", "Vacuum Raise", 0f, "Motion controls: a held handheld vacuum sits in your right hand when you're not using it; nudge it up (+) / down (-) relative to the controller, in metres. Not used while vacuuming.");
            VacuumCloser = Config.Bind("Motion Controls", "Vacuum Closer To Body", 0f, "Motion controls: nudge the idle handheld vacuum back towards you (+) / away (-) along the controller, in metres. Not used while vacuuming.");
            VacuumPullIn = Config.Bind("Motion Controls", "Vacuum Pull In", 0.85f, "Motion controls: how far an idle handheld vacuum is pulled from the game's spot towards your hand (0 = the game's spot, 1 = right in your hand). Not used while vacuuming.");
            var vacVer = Config.Bind("Motion Controls", "Vacuum Version", 0, "Internal: used to update old vacuum defaults. Leave alone.");
            if (vacVer.Value < 1) { VacuumRaise.Value = 0f; VacuumCloser.Value = 0f; vacVer.Value = 1; }   // now in the hand, not a nudge from the brush spot
            if (vacVer.Value < 2) { VacuumPullIn.Value = 0.7f; vacVer.Value = 2; }
            if (vacVer.Value < 3) { VacuumPullIn.Value = 0.85f; vacVer.Value = 3; }   // a bit closer in than 0.7, not right in the hand
            TabletOffsetX = Config.Bind("Motion Controls", "Robot Tablet Offset X", 0f, "Motion controls: the robot tablet sits in your right hand; nudge it right (+) / left (-), in metres, relative to the controller.");
            TabletOffsetY = Config.Bind("Motion Controls", "Robot Tablet Offset Y", 0f, "Motion controls: nudge the robot tablet up (+) / down (-) relative to the controller, in metres.");
            TabletOffsetZ = Config.Bind("Motion Controls", "Robot Tablet Offset Z", 0f, "Motion controls: nudge the robot tablet forward (+) / back (-) along the controller, in metres.");
            BrushOffsetFade = Config.Bind("Motion Controls", "Brush Offset Fade", 0.15f, "Seconds the brush takes to move between its held position and the sweeping position when you press or release the trigger.");
            UiDistance = Config.Bind("VR UI", "Distance", 1.5f, "How far in front of you the menu/HUD panel floats, in metres.");
            UiWidth = Config.Bind("VR UI", "Width", 2.4f, "Width of the menu/HUD panel, in metres.");
            UiHeightOffset = Config.Bind("VR UI", "Height Offset", 0f, "Moves the panel up (+) or down (-), in metres.");
            ManualWidth = Config.Bind("VR UI", "Field Manual Width", 1.6f, "Width of the field manual panel, in metres.");
            if (Mathf.Approximately(ManualWidth.Value, 1.3f) || Mathf.Approximately(ManualWidth.Value, 2.2f)) ManualWidth.Value = 1.6f;   // old defaults
            ManualFaceOn = Config.Bind("VR UI", "Field Manual Face On", true, "Show the field manual binder face-on (straight at you) instead of lying on a desk.");
            MainMenuDistance = Config.Bind("VR UI", "Main Menu Distance", 3.5f, "How far away the main menu floats, in metres.");
            if (MainMenuDistance.Value < 3f) MainMenuDistance.Value = 3.5f;   // older, too-close defaults
            ManualMargin = Config.Bind("VR UI", "Field Manual Zoom Out", 0.85f, "How much space to leave around the field manual binder (1 = edge to edge, higher = smaller binder).");
            if (Mathf.Approximately(ManualMargin.Value, 1.15f) || Mathf.Approximately(ManualMargin.Value, 1.03f)) ManualMargin.Value = 0.85f;   // old defaults
            CompassScale = Config.Bind("VR UI", "Compass Size", 0.8f, "Size of the compass / scanner at the top (1 = normal).");
            CompassRaise = Config.Bind("VR UI", "Compass Raise", -0.2f, "Moves the compass up (+) or down (-), in metres. 0 = the game's normal spot at the top of your view.");
            ToolbarScale = Config.Bind("VR UI", "Tool Belt Size", 0.7f, "Size of the tool belt at the bottom (1 = normal).");
            ToolbarLower = Config.Bind("VR UI", "Tool Belt Lower", 0.2f, "Moves the tool belt down (+) or up (-), in metres. 0 = the game's normal spot at the bottom of your view.");
            var hudLayoutVer = Config.Bind("VR UI", "HUD Layout Version", 0, "Internal: used to update old HUD position defaults. Leave alone.");
            if (hudLayoutVer.Value < 2)
            {
                CompassRaise.Value = -0.2f; ToolbarLower.Value = 0.2f;   // both 20 cm lower than the game's spot
                hudLayoutVer.Value = 2;
            }
            MapWidth = Config.Bind("VR UI", "Map Width", 2.0f, "Width of the moon map panel, in metres.");
            if (Mathf.Approximately(MapWidth.Value, 1.4f) || Mathf.Approximately(MapWidth.Value, 1.7f)) MapWidth.Value = 2.0f;   // old defaults
            FullViewLoading = Config.Bind("VR UI", "Full View Loading Screens", true, "Loading, teleport and studio intro screens fill your whole view instead of floating in a window.");
            LoadingLogoSize = Config.Bind("VR UI", "Loading Logo Size", 0.25f, "Size of the logo and text on full-view loading screens (1 = stretched with the background).");
            IntroLower = Config.Bind("VR UI", "Studio Intro Lower", 0.35f, "Moves the studio intro (developer's name) down (+) or up (-) in your view, in metres.");
            StudioIntroLogoSize = Config.Bind("VR UI", "Studio Intro Logo Size", 0.25f, "Size of the logo video on the studio intro screen (1 = stretched with the background).");
            StudioIntroSpeed = Config.Bind("VR UI", "Studio Intro Speed", 0.6f, "Playback speed of the studio intro video (1 = normal). Lower makes the intro last longer.");
            BuildMenuLaser = Config.Bind("Motion Controls", "Build Menu Laser", true, "Choose build menu cards with the laser + right trigger. Off: use the left stick to move and the right trigger (or A) to choose.");
            var buildVer = Config.Bind("Motion Controls", "Build Menu Version", 0, "Internal: used to update old build menu defaults. Leave alone.");
            if (buildVer.Value < 1) { BuildMenuLaser.Value = true; buildVer.Value = 1; }
            ToolsScreenWidth = Config.Bind("VR UI", "Tools Screen Width", 1.9f, "Width of the supply wall / tools screen and the upgrade matrix, in metres.");
            GarageMenuDistance = Config.Bind("VR UI", "Garage Menu Distance", 0.9f, "How far in front of you the garage menu appears, in metres (close, so the garage walls don't hide it).");
            GarageMenuSize = Config.Bind("VR UI", "Garage Menu Size", 1.3f, "Size of the garage menu (1 = same apparent size as the upgrade matrix).");
            BuildMenuWidth = Config.Bind("VR UI", "Build Menu Width", 2.6f, "Width of the build menu, in metres (it sits as far back as the upgrade matrix).");
            ResearchMenuSize = Config.Bind("VR UI", "Research Menu Size", 1.15f, "Size of the research lab menu (1 = as wide as the upgrade matrix).");
            ResearchMenuDistance = Config.Bind("VR UI", "Research Menu Distance", 0f, "How much further back (+) or closer (-) than the other menus the research lab menu sits, in metres.");
            var researchVer = Config.Bind("VR UI", "Research Menu Version", 0, "Internal: used to update old defaults. Leave alone.");
            if (researchVer.Value < 1) { ResearchMenuSize.Value = 1.15f; ResearchMenuDistance.Value = 0f; researchVer.Value = 1; }   // closer and larger
            RobotMenuSize = Config.Bind("VR UI", "Robot Control Menu Size", 0.85f, "How big the Robot Control menu looks compared with the game's other menus (1 = same size in your view, even though it sits further back).");
            var robotVer = Config.Bind("VR UI", "Robot Control Menu Version", 0, "Internal: used to update old defaults. Leave alone.");
            if (robotVer.Value < 1) { RobotMenuSize.Value = 0.85f; robotVer.Value = 1; }   // the size now means apparent size
            RobotMenuDistance = Config.Bind("VR UI", "Robot Control Menu Distance", 0.7f, "How much further back than the other menus the Robot Control menu sits, in metres.");
            VehicleDriverView = Config.Bind("VR UI", "Vehicle Driver View", true, "While you're in a vehicle, your view sits in the driver's seat inside the vehicle instead of the chase camera behind it.");
            VehicleEyeHeight = Config.Bind("VR UI", "Vehicle Eye Height", 0.7f, "Driver's seat view: how far above the seat your eyes are, in metres.");
            VehicleEyeForward = Config.Bind("VR UI", "Vehicle Eye Forward", 0.3f, "Driver's seat view: move your eyes forward (+) / back (-) from the seat, in metres.");
            var vehVer = Config.Bind("VR UI", "Vehicle View Version", 0, "Internal: used to update old defaults. Leave alone.");
            if (vehVer.Value < 1) { VehicleEyeForward.Value = 0.3f; vehVer.Value = 1; }   // about a foot forward, clear of your own head
            LaserClickMenus = Config.Bind("Motion Controls", "Laser Click Menus", "Main menu, Pause menu, Leviathan cargo, Research lab, Robot menus", "Menus (canvas names, comma-separated; 'Robot menus' = all the robot screens) you can point at with the laser and press with the right trigger.");
            // The new-hire contract must stay on the game's own controls (signing it needs them).
            if (LaserClickMenus.Value.IndexOf("New hire", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var parts = new System.Collections.Generic.List<string>();
                foreach (var x in LaserClickMenus.Value.Split(',')) { var y = x.Trim(); if (y.Length > 0 && y.IndexOf("New hire", StringComparison.OrdinalIgnoreCase) < 0) parts.Add(y); }
                LaserClickMenus.Value = string.Join(", ", parts);
            }
            var laserVer = Config.Bind("Motion Controls", "Laser Menus Version", 0, "Internal: used to update old defaults. Leave alone.");
            if (laserVer.Value < 1)
            {
                if (LaserClickMenus.Value.IndexOf("Research lab", StringComparison.OrdinalIgnoreCase) < 0)
                    LaserClickMenus.Value = LaserClickMenus.Value.Trim().Length == 0 ? "Research lab" : LaserClickMenus.Value.TrimEnd(' ', ',') + ", Research lab";
                laserVer.Value = 1;
            }
            if (laserVer.Value < 2)
            {
                if (LaserClickMenus.Value.IndexOf("Pause menu", StringComparison.OrdinalIgnoreCase) < 0)
                    LaserClickMenus.Value = LaserClickMenus.Value.Trim().Length == 0 ? "Pause menu" : LaserClickMenus.Value.TrimEnd(' ', ',') + ", Pause menu";
                laserVer.Value = 2;
            }
            if (laserVer.Value < 3)
            {
                if (LaserClickMenus.Value.IndexOf("Robot menus", StringComparison.OrdinalIgnoreCase) < 0)
                    LaserClickMenus.Value = LaserClickMenus.Value.Trim().Length == 0 ? "Robot menus" : LaserClickMenus.Value.TrimEnd(' ', ',') + ", Robot menus";
                laserVer.Value = 3;
            }
            ResearchAimAssist = Config.Bind("Motion Controls", "Research Aim Assist", 8f, "Research machine: how many degrees off its intake you can point and still hit it (0 = off).");
            AimAssistVehicles = Config.Bind("Motion Controls", "Aim Assist Vehicles", "dirt bike", "Vehicles (part of the name, comma-separated) that are easier to point at to get on.");
            AimAssistRadius = Config.Bind("Motion Controls", "Aim Assist Radius", 0.8f, "How close to the middle of those vehicles your laser or view has to pass to count as pointing at them, in metres (0 = off).");
            VacuumStraightInUse = Config.Bind("Motion Controls", "Vacuum Straight In Use", true, "Handheld vacuums: while vacuuming, point straight out away from you (no sideways twist from your hand). Only how it looks - it stays where the game puts it.");
            VacuumUseTurn = Config.Bind("Motion Controls", "Vacuum Use Turn", 25f, "Handheld vacuums while vacuuming (with Vacuum Straight In Use): turn them this many degrees to the right so they point straight ahead (negative = to the left).");
            if (vacVer.Value < 4) { VacuumUseTurn.Value = 45f; vacVer.Value = 4; }   // 0 pointed left, 90 pointed right: halfway
            if (vacVer.Value < 5) { VacuumUseTurn.Value = 40f; vacVer.Value = 5; }   // 45 was still slightly right
            if (vacVer.Value < 6) { VacuumUseTurn.Value = 25f; vacVer.Value = 6; }   // set in the headset: straight
            VacuumRoll = Config.Bind("Motion Controls", "Vacuum Tilt Left", 20f, "Handheld vacuums (MK1 / MK2), when not in use: tilt them this many degrees to the left so they sit upright in your hand (negative = to the right). Not changed while in use.");
            PauseCinema = Config.Bind("VR UI", "Pause Menu Cinema", true, "The pause menu fills a big screen in a dark room (like a cinema) instead of floating over the game world.");
            CinemaDistance = Config.Bind("VR UI", "Pause Cinema Distance", 3f, "Pause menu cinema: how far away the screen is, in metres.");
            CinemaWidth = Config.Bind("VR UI", "Pause Cinema Width", 4.2f, "Pause menu cinema: how wide the screen is, in metres.");
            VehicleHideHead = Config.Bind("VR UI", "Vehicle Hide Own Head", true, "Driver's seat view: hide your own character's head (it still casts a shadow), so it isn't in your face.");
            VehicleThirdPerson = Config.Bind("VR UI", "Vehicle Third Person", "Leviathan, Lunar sweeper, Mega vacuum", "Vehicles (part of the name, comma-separated) that keep the game's third-person chase view, e.g. ones without a proper cab.");
            if (vehVer.Value < 2)
            {
                // Lunar sweeper and Mega vacuum rover: no proper cab, chase view by default
                if (VehicleThirdPerson.Value.Trim() == "Leviathan") VehicleThirdPerson.Value = "Leviathan, Lunar sweeper, Mega vacuum";
                vehVer.Value = 2;
            }
            VehicleViewTurn = Config.Bind("VR UI", "Vehicle View Turn", 0f, "Driver's seat view: turn the view by this many degrees if it faces the wrong way in a vehicle (e.g. 180).");
            VrNearClip = Config.Bind("Comfort", "Near Clip Distance", 0f, "Diagnostics: closest distance the VR camera draws, in metres (0 = the game's own). A little higher (e.g. 0.05) can stop surfaces that lie on top of each other flickering, but things closer than this are cut off.");
            PinballNearClip = Config.Bind("Comfort", "Pinball Near Clip", 0.08f, "While playing pinball: closest distance the VR camera draws, in metres. Higher stops the table's lights and decals flickering (they lie on top of each other); 0 = leave the game's own.");
            DisableBloom = Config.Bind("Comfort", "Disable Bloom", false, "Switch off the glow around bright lights (bloom). Can stop small bright lights shimmering in VR. Takes effect straight away.");
            RightStickLook = Config.Bind("Comfort", "Right Stick Look Up Down", true, "Right stick up/down tilts your view up and down (as in the flat game). Off: only your head looks up and down; the right stick just turns you. Menus still get the right stick either way.");
            TeleportScale = Config.Bind("VR UI", "Teleport Panel Size", 0f, "0 = the map's teleport list stays inside the map (normal). Above 0: shown as its own panel to the right of the map, this many times its normal size.");
            if (Mathf.Approximately(TeleportScale.Value, 1.6f)) TeleportScale.Value = 0f;   // old default
            ThumbRestDpad = Config.Bind("Motion Controls", "Thumb Rest D-pad", true, "While your right thumb rests on the right controller's thumb rest, the left stick works as the D-pad.");
            ThumbRestHold = Config.Bind("Motion Controls", "Thumb Rest Hold Seconds", 2f, "How long your thumb has to rest on the thumb rest before the left stick becomes the D-pad, in seconds.");
            var restVer = Config.Bind("Motion Controls", "Thumb Rest Version", 0, "Internal: used to update old thumb rest defaults. Leave alone.");
            if (restVer.Value < 3) { ThumbRestHold.Value = 2f; restVer.Value = 3; }
            HideHud = Config.Bind("VR UI", "Hide HUD", false, "Old setting, replaced by HUD Mode (kept so older configs carry over).");
            HudMode = Config.Bind("VR UI", "HUD Mode", HideHud.Value ? "None" : "Full", new BepInEx.Configuration.ConfigDescription("Which HUD you see: Full (wrist HUD, tool belt and compass), Hand Only (just the wrist HUD) or None. Step through them in game with both grips + click the left stick (gamepad: LB + RB + click the left stick).", new BepInEx.Configuration.AcceptableValueList<string>("Full", "Hand Only", "None")));
            HudScreens = Config.Bind("VR UI", "HUD Screens", "Region scanner HUD, Equipment HUD - five slots, Save indicator HUD, Money popups", "Which of the game's screens count as the HUD for Hide HUD.");
            HandHud = Config.Bind("Hand HUD", "Hand", "Left", "Show the in-game HUD (tool slots, money etc.) on a hand instead of in front of you: Left, Right or Off.");
            HandHudCanvases = Config.Bind("Hand HUD", "Screens", "Save indicator HUD, Money popups", "Comma-separated names of the game's HUD screens to put on the hand. The first one also receives the dust panel, money and notices from the main HUD (the tool belt and compass stay in front of you).");
            if (HandHudCanvases.Value == "Equipment HUD - five slots, Region scanner HUD, Save indicator HUD, Money popups") HandHudCanvases.Value = "Save indicator HUD, Money popups";   // old default
            HandHudWidth = Config.Bind("Hand HUD", "Width", 0.4f, "Width of the hand HUD panel, in metres.");
            HandHudHeight = Config.Bind("Hand HUD", "Height Above Hand", 0.05f, "How far above the controller the hand HUD floats, in metres.");
            if (Mathf.Approximately(HandHudHeight.Value, 0.2f)) HandHudHeight.Value = 0.12f;   // old default
            var handHudVer = Config.Bind("Hand HUD", "Hand HUD Version", 0, "Internal: used to update old hand HUD defaults. Leave alone.");
            if (handHudVer.Value < 1)
            {
                HandHudHeight.Value = 0.05f; HandHudWidth.Value = 0.4f;   // lower and closer to the hand
                handHudVer.Value = 1;
            }
            UiSmoothing = Config.Bind("VR UI", "Smoothing", 15f, "How tightly the panel follows you. Higher = snappier, lower = smoother. 0 = locked to the camera.");
            UiRenderTimePlacement = Config.Bind("VR UI", "Render Time Placement", true, "Re-position the panel just before drawing to remove stutter. Turn off if menus disappear.");
            MotionControlsEnabled = Config.Bind("Motion Controls", "Enabled", true, "EXPERIMENTAL: sweep where the right controller points, and use Quest sticks/triggers.");
            MotionHandAim = Config.Bind("Motion Controls", "Hand Aim", true, "Aim/clean from the right controller.");
            MotionInput = Config.Bind("Motion Controls", "Controller Input", true, "Feed Quest sticks/triggers into the game.");
            HandInteraction = Config.Bind("Motion Controls", "Hand Interaction", true, "Point your right hand at things to highlight / pick up / use them (instead of looking at them).");
            CoffeeCupInHand = Config.Bind("Motion Controls", "Coffee Cup In Hand", true, "When you pick up the coffee cup, hold the mug in your right hand instead of having it float away.");
            CoffeeCupOffsetX = Config.Bind("Motion Controls", "Coffee Cup Offset X", 0f, "Sideways offset of the held coffee cup from the controller, in metres. 0 = in the middle of your hand.");
            CoffeeCupOffsetY = Config.Bind("Motion Controls", "Coffee Cup Offset Y", -0.03f, "Up (+) or down (-) offset of the held coffee cup from the controller, in metres.");
            CoffeeCupOffsetZ = Config.Bind("Motion Controls", "Coffee Cup Offset Z", 0.08f, "Forward offset of the held coffee cup from the controller, in metres.");
            DisableMotionBlur = Config.Bind("Comfort", "Disable Motion Blur", true, "Turn the game's motion blur off while in VR (it is uncomfortable in a headset).");
            HandAimPitch = Config.Bind("Motion Controls", "Hand Aim Pitch", 35f, "How far below the controller's pointing direction the sweep ray aims, in degrees.");
            HideReticleWhileSweeping = Config.Bind("Motion Controls", "Hide Reticle While Sweeping", true, "Hide the brush aiming reticle while the sweep trigger is held (cleaning still works).");
            LaserPointer = Config.Bind("Motion Controls", "Laser Pointer", true, "Show a laser from the right hand when you're not sweeping, to make pointing at buttons and items easier.");
            LaserLength = Config.Bind("Motion Controls", "Laser Length", 5f, "Maximum laser length in metres (it stops at whatever it hits).");
            HideReticle = Config.Bind("Motion Controls", "Hide Reticle", true, "Never show the brush aiming reticle (cleaning still works).");
            LaserBrightness = Config.Bind("Motion Controls", "Laser Brightness", 0.03f, "Laser brightness, 0 (black) to 1 (full).");
            if (Mathf.Approximately(LaserBrightness.Value, 0.08f)) LaserBrightness.Value = 0.03f;   // old default
            LaserColour = Config.Bind("Motion Controls", "Laser Colour", "White", "Laser colour: " + string.Join(", ", Laser.ColourNames) + ". Change in game with both grips + right stick left/right.");
            DisableVignette = Config.Bind("Comfort", "Disable Vignette", true, "Remove the dark shaded edges the game draws around the screen.");
            DisableFlickerEffects = Config.Bind("Comfort", "Disable Flickering Effects", true, "Switch off flat-screen camera effects that flash or shimmer in a headset (lens flare from bright lights such as the pinball table, film grain, chromatic aberration, lens distortion).");
            FlickerEffects = Config.Bind("Comfort", "Flickering Effects", "ScreenSpaceLensFlare, FilmGrain, ChromaticAberration, LensDistortion, PaniniProjection", "Which screen effects Disable Flickering Effects switches off (names as in the log's 'active screen effects' line). Add Bloom here if bright lights still flash.");
            HideBrokenPink = Config.Bind("Comfort", "Hide Broken Pink Objects", true, "Hide objects whose material/shader failed in VR (they show up as bright pink boxes, e.g. at the character's feet on the main menu).");
            UiHideElements = Config.Bind("VR UI", "Hide Elements", "HUD shade", "Comma-separated names of UI pieces to hide in VR (e.g. screen borders). The log lists candidates.");
            if (string.IsNullOrWhiteSpace(UiHideElements.Value)) UiHideElements.Value = "HUD shade";   // the dark band around the HUD
            UiLogElements = Config.Bind("VR UI", "Log Large Elements", false, "Diagnostics: write full-screen UI pieces and edge strips to the log, to find borders to hide (slows down opening new menus).");
            var logElVer = Config.Bind("VR UI", "Log Large Elements Version", 0, "Internal: used to update old defaults. Leave alone.");
            if (logElVer.Value < 1) { UiLogElements.Value = false; logElVer.Value = 1; }
            var disableUuvrUi = Config.Bind("Comfort", "Disable UUVR UI", true, "Switch off UUVR's own VR UI, which this mod doesn't use (it puts the menus into VR itself). Its setup could crash the game on startup now and then.");
            if (disableUuvrUi.Value) UuvrUiGuard.Install();
            StartSteamVr = Config.Bind("VR Start", "Start SteamVR", true, "Start SteamVR with the game if it isn't running. VR comes on once SteamVR has found your headset.");
            AddComponent<XrStarterBehaviour>();
            AddComponent<UiToWorld>();
            AddComponent<HeadTracking>();
            L.LogInfo($"Moon XR Starter {Version} loaded from {typeof(Plugin).Assembly.Location}; will start XR shortly after boot");
            UpdateCheck.Start();
        }
    }

    public class XrStarterBehaviour : MonoBehaviour
    {
        public XrStarterBehaviour(IntPtr ptr) : base(ptr) { }

        private int _frames;
        private int _attempts;
        private float _nextTry;
        private bool _done;

        private void Update()
        {
            IntroFix.Tick();
            if (_done) return;
            _frames++;
            if (_frames < 90) return;   // let the game boot first
            if (_frames == 90) VrWait.Begin();
            VrWait.TickNotice(_attempts > 0);
            // Start VR once SteamVR has the headset; if that fails, keep trying (waiting longer each
            // time, up to 30 s, as a failed try can hold the game up for a few seconds).
            if (VrWait.Now != VrWait.State.Ready || Time.unscaledTime < _nextTry) return;
            _attempts++;
            if (XrStarter.TryStart())
            {
                _done = true;
                VrWait.End();
                VrWait.RemoveNotice();
                return;
            }
            float wait = Mathf.Min(30f, 10f * _attempts);
            _nextTry = Time.unscaledTime + wait;
            Plugin.L.LogWarning($"VR start: try {_attempts} failed, trying again in {wait:0} s");
        }
    }

    internal static class XrStarter
    {
        private static ManualLogSource L => Plugin.L;
        internal static bool Started;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct UserDefinedSettings
        {
            public ushort stereoRenderingMode;   // 0 = MultiPass, 1 = SinglePassInstanced
            public ushort initializationType;    // 1 = Scene, 2 = Overlay
            public ushort mirrorViewMode;        // 0 = None, 1 = Left, 2 = Right, 3 = OpenVR
            [MarshalAs(UnmanagedType.LPStr)] public string editorAppKey;
            [MarshalAs(UnmanagedType.LPStr)] public string actionManifestPath;
            [MarshalAs(UnmanagedType.LPStr)] public string applicationName;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private delegate void SetUserDefinedSettingsFn(UserDefinedSettings settings);

        private static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                try { t = asm.GetType(fullName, false); } catch { }
                if (t != null) return t;
            }
            return null;
        }

        public static bool TryStart()
        {
            try
            {
                ApplyOpenVrSettings();
                bool display = StartSubsystem("UnityEngine.XR.XRDisplaySubsystemDescriptor");
                bool input = display && StartSubsystem("UnityEngine.XR.XRInputSubsystemDescriptor");
                L.LogMessage($"XR display started: {display}, XR input started: {input}");
                Started = display;
                return display;
            }
            catch (Exception e)
            {
                L.LogError("XR start failed: " + e);
                return false;
            }
        }

        private static void ApplyOpenVrSettings()
        {
            try
            {
                string dataDir = Path.Combine(Paths.GameRootPath, "MoonSweepers_Data");
                IntPtr handle;
                if (!NativeLibrary.TryLoad("XRSDKOpenVR", out handle))
                    handle = NativeLibrary.Load(Path.Combine(dataDir, "Plugins", "XRSDKOpenVR.dll"));
                var fn = Marshal.GetDelegateForFunctionPointer<SetUserDefinedSettingsFn>(
                    NativeLibrary.GetExport(handle, "SetUserDefinedSettings"));
                var s = new UserDefinedSettings
                {
                    stereoRenderingMode = 0,
                    initializationType = 1,
                    mirrorViewMode = 1,
                    editorAppKey = "application.generated.unity.moonsweepers.exe",
                    actionManifestPath = Path.Combine(dataDir, "StreamingAssets", "SteamVR", "actions.json"),
                    applicationName = "Moon Sweepers",
                };
                fn(s);
                L.LogInfo("OpenVR settings applied (multi-pass, scene app)");
            }
            catch (Exception e)
            {
                L.LogWarning("Could not apply OpenVR settings (continuing anyway): " + e.Message);
            }
        }

        private static bool StartSubsystem(string descriptorTypeName)
        {
            var descType = FindType(descriptorTypeName);
            var mgrType = FindType("UnityEngine.SubsystemManager");
            var listOpen = FindType("Il2CppSystem.Collections.Generic.List`1");
            if (descType == null || mgrType == null || listOpen == null)
            {
                L.LogError($"Missing types: desc={descType != null} mgr={mgrType != null} list={listOpen != null}");
                return false;
            }

            var list = Activator.CreateInstance(listOpen.MakeGenericType(descType));
            var getDescs = mgrType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "GetSubsystemDescriptors" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
            if (getDescs == null)
            {
                L.LogError("SubsystemManager.GetSubsystemDescriptors<T> not found");
                return false;
            }
            getDescs.MakeGenericMethod(descType).Invoke(null, new[] { list });

            var listType = list.GetType();
            int count = (int)listType.GetProperty("Count").GetValue(list);
            L.LogInfo($"{descType.Name}: {count} descriptor(s)");
            var itemProp = listType.GetProperty("Item");

            object chosen = null;
            string chosenId = null;
            for (int i = 0; i < count; i++)
            {
                var d = itemProp.GetValue(list, new object[] { i });
                string id = null;
                try { id = descType.GetProperty("id")?.GetValue(d) as string; } catch { }
                id ??= d?.ToString();
                L.LogInfo("  - " + id);
                bool isOpenVr = id != null && id.IndexOf("OpenVR", StringComparison.OrdinalIgnoreCase) >= 0;
                if (chosen == null || isOpenVr)
                {
                    chosen = d;
                    chosenId = id;
                    if (isOpenVr) break;
                }
            }
            if (chosen == null) return false;

            var create = descType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "Create" && m.GetParameters().Length == 0);
            if (create == null)
            {
                L.LogError(descType.Name + ".Create() not found");
                return false;
            }
            var subsystem = create.Invoke(chosen, null);
            if (subsystem == null)
            {
                L.LogError("Create() returned null for " + chosenId);
                return false;
            }
            subsystem.GetType().GetMethod("Start", Type.EmptyTypes)?.Invoke(subsystem, null);

            bool running = false;
            try { running = (bool)subsystem.GetType().GetProperty("running").GetValue(subsystem); } catch { }
            L.LogMessage($"Started {chosenId}: running={running}");
            if (!running)
            {
                // Throw the failed one away: Create() would hand the same one back next time, and it
                // only connects to SteamVR when it is first made.
                try { subsystem.GetType().GetMethod("Destroy", Type.EmptyTypes)?.Invoke(subsystem, null); }
                catch (Exception e) { L.LogWarning($"Could not discard {chosenId}: " + (e.InnerException ?? e).Message); }
            }
            return running;
        }
    }
}
