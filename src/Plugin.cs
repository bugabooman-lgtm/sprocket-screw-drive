using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Sprocket;

namespace ScrewDrive
{
    /// <summary>
    /// Screw Drive for Sprocket: the tank keeps its tracks for ground contact and suspension, but drives like a screw
    /// (auger) vehicle: two counter-rotating screws push it forward, running them the same way rolls it sideways (crab),
    /// and how well it goes depends on the ground (best in snow and mud, poor on roads). Spinning screws are drawn over
    /// the running gear. Built on the Screw Drive Test mod (same hooks: Harmony on SprocketApplication.Update / FixedUpdate,
    /// no injected classes, which crash this Unity 6 build).
    /// </summary>
    [BepInPlugin(GUID, NAME, VERSION)]
    public class Plugin : BasePlugin
    {
        public const string GUID = "ScrewDrive";
        public const string NAME = "Screw Drive";
        public const string VERSION = "0.1.9";

        public static Plugin Instance;

        // keys
        public static ConfigEntry<string> ToggleKey, HideBoxKey, NotesKey, TrackModeKey, ForwardKey, BackKey, LeftKey, RightKey, CrabLeftKey, CrabRightKey, GroundKey, HandlingKey;
        // drive
        public static ConfigEntry<string> InputSource, Handling, StartGround;
        public static ConfigEntry<float> MaxSpeed, MaxReverseSpeed, MaxCrabSpeed, Acceleration, SpeedGain, MaxTurnRate, TurnAcceleration, TurnGain, CrabAcceleration, SideGain, ScrewSpinUp, Coupling;
        public static ConfigEntry<bool> ForceAtGround;
        public static ConfigEntry<float> PushHeightOffset, PitchRollDamping, TipAngle;
        public static ConfigEntry<bool> InvertSteer, CutTrackDrive, ReleaseTrackBrakes, NeedGroundContact, DragCompensation;
        public static ConfigEntry<float> MaxPushAcceleration, MaxTurnPush;
        public static ConfigEntry<string> AutoOnNames;
        // ground
        public static ConfigEntry<string> SoftWords, HardWords;
        public static ConfigEntry<float> SoftThrust, SoftRoll, SoftGrip, FirmThrust, FirmRoll, FirmGrip, HardThrust, HardRoll, HardGrip;
        // screws
        public static ConfigEntry<bool> ShowScrews, HideTracks;
        public static ConfigEntry<float> DiameterMetres, LengthMetres, DiameterScale, LengthScale, PitchToDiameter, CoreToDiameter, SideOffset, HeightOffset, VisualMaxRevPerSecond;
        public static ConfigEntry<string> ScrewColour;
        // debug
        public static ConfigEntry<float> LogInterval;
        public static ConfigEntry<bool> ShowOverlay, NotesEnabled;

        public override void Load()
        {
            Instance = this;
            Log.LogInfo($"{NAME} v{VERSION} loading");

            ToggleKey = Config.Bind("Keys", "ToggleKey", "Insert", "Turns screw drive on / off (Unity Input System key name, e.g. Insert, Delete, End)");
            if (ToggleKey.Value == "F11") { Log.LogInfo("ScrewDrive: toggle key moved from F11 (Mod Menu and SprocketLAN use it) to Insert"); ToggleKey.Value = "Insert"; }   // 0.1.0 / 0.1.1 default
            HideBoxKey = Config.Bind("Keys", "HideBoxKey", "Backquote", "Hides / shows the Screw Drive status box (the key left of 1). Screw drive keeps working while it's hidden");
            NotesKey = Config.Bind("Keys", "NotesKey", "End", "Opens the debug notes panel (a snapshot plus your notes)");
            TrackModeKey = Config.Bind("Keys", "TrackModeKey", "RightBracket", "Switches the tracks between Cut (the game's track drive gets nothing, the screws alone push) and Follow (the game's track drive also gets your throttle)");
            ForwardKey = Config.Bind("Keys", "Forward", "W", "Both screws forward (InputSource = Keyboard)");
            BackKey = Config.Bind("Keys", "Back", "S", "Both screws back");
            LeftKey = Config.Bind("Keys", "Left", "A", "Steer left (right screw faster than the left)");
            RightKey = Config.Bind("Keys", "Right", "D", "Steer right");
            CrabLeftKey = Config.Bind("Keys", "CrabLeft", "Semicolon, Numpad4", "Both screws turning the same way: rolls the tank sideways to the left (crab). Any key setting can list more than one key, separated by commas");
            CrabRightKey = Config.Bind("Keys", "CrabRight", "Quote, Numpad6", "Crab to the right");
            GroundKey = Config.Bind("Keys", "GroundKey", "LeftBracket", "Cycles the ground type: Auto, Soft (snow, mud), Firm, Hard (road, rock)");
            HandlingKey = Config.Bind("Keys", "HandlingKey", "Backslash", "Switches the handling between Realistic and Simple");

            InputSource = Config.Bind("Drive", "InputSource", "Keyboard", new ConfigDescription(
                "Keyboard: read the keys above. Game: read the game's own driver input (throttle / steer) before the mod cancels it (no crab then)",
                new AcceptableValueList<string>("Keyboard", "Game")));
            Handling = Config.Bind("Drive", "Handling", "Realistic", new ConfigDescription(
                "Realistic: A / D turn and Q / E crab, each also doing a little of the other (RealisticCoupling), and the ground sets how well each works (crabbing is weak in soft ground, turning is weak on hard ground). Simple: A / D only turn, Q / E only crab, working fairly well on any ground. The handling key switches it while driving",
                new AcceptableValueList<string>("Realistic", "Simple")));
            StartGround = Config.Bind("Drive", "Ground", "Auto", new ConfigDescription(
                "Ground type at start. Auto: read from what's under the tank (see [Ground]). The ground key cycles it while driving",
                new AcceptableValueList<string>("Auto", "Soft", "Firm", "Hard")));
            MaxSpeed = Config.Bind("Drive", "MaxSpeedMetresPerSecond", 9f, "Top speed forward on the best ground (9 m/s is about 20 mph). Lower on firm and hard ground");
            MaxReverseSpeed = Config.Bind("Drive", "MaxReverseMetresPerSecond", 6f, "Top speed backward on the best ground");
            MaxCrabSpeed = Config.Bind("Drive", "MaxCrabMetresPerSecond", 3f, "Top sideways (crab) speed where the screws roll best");
            Acceleration = Config.Bind("Drive", "MaxAccelerationMetresPerSecond2", 3f, "Most the screws can speed the hull up or slow it down, per second, on the best ground");
            SpeedGain = Config.Bind("Drive", "SpeedGain", 2f, "How hard the drive chases the target speed (1/s)");
            MaxTurnRate = Config.Bind("Drive", "MaxTurnDegreesPerSecond", 35f, "Fastest turn on the best ground");
            TurnAcceleration = Config.Bind("Drive", "TurnAccelerationDegreesPerSecond2", 60f, "Most the turn rate can change per second");
            TurnGain = Config.Bind("Drive", "TurnGain", 4f, "How hard the drive chases the target turn rate (1/s)");
            CrabAcceleration = Config.Bind("Drive", "CrabAccelerationMetresPerSecond2", 2.5f, "Most the sideways speed can change per second");
            SideGain = Config.Bind("Drive", "SideGain", 3f, "How hard the drive chases the target sideways speed (1/s). When you're not crabbing, the ground's grip setting scales it");
            Coupling = Config.Bind("Drive", "RealisticCoupling", 0.3f, "Realistic handling only (0..1): how much a turn also slides the tank sideways, and a crab also turns it. 0 = none (same as Simple apart from the ground), 1 = fully coupled like real screws");
            ScrewSpinUp = Config.Bind("Drive", "ScrewSpinUpPerSecond", 2.5f, "How fast the screws change speed (1/s): 2.5 = full speed in about 0.4 s");
            InvertSteer = Config.Bind("Drive", "InvertSteer", false, "Flip left / right (if InputSource = Game turns the wrong way)");
            CutTrackDrive = Config.Bind("Drive", "CutTrackDrive", true, "Track mode at start: true = Cut (zero throttle and steer to the game's track drive), false = Follow. The track mode key switches it while driving");
            DragCompensation = Config.Bind("Drive", "DragCompensation", true, "Measure what slows the hull each physics step (tracks, ground, slope) and push that much harder, up to the limits below");
            MaxPushAcceleration = Config.Bind("Drive", "MaxPushAccelerationMetresPerSecond2", 12f, "Hard limit on the push, drag compensation included (12 m/s2 is over 1 g)");
            MaxTurnPush = Config.Bind("Drive", "MaxTurnPushDegreesPerSecond2", 240f, "Hard limit on the turning push, drag compensation included");
            ReleaseTrackBrakes = Config.Bind("Drive", "ReleaseTrackBrakes", true, "While screw drive is on, set the track brakes to zero so the tracks roll freely");
            NeedGroundContact = Config.Bind("Drive", "NeedGroundContact", true, "Only push while at least one track touches the ground");
            ForceAtGround = Config.Bind("Drive", "PushAtGround", true, "Push the tank as if from where the screws touch the ground, not its middle: stops the push tipping it onto its nose");
            PushHeightOffset = Config.Bind("Drive", "PushHeightOffsetMetres", 0f, "Added to how high the hull sits above the ground for that push. More = more nose lift when speeding up, less = more nose dip");
            PitchRollDamping = Config.Bind("Drive", "PitchRollDamping", 1.5f, "How strongly rocking forward / back and side to side is calmed while a track touches the ground (1/s). 0 = off");
            TipAngle = Config.Bind("Drive", "TipAngleDegrees", 35f, "Past this tilt (nose down, nose up or on its side) the screws stop pushing until the tank is back on its tracks");
            AutoOnNames = Config.Bind("Drive", "AutoOnForNames", "screw", "Comma-separated words: a tank of yours whose design name contains one of them gets screw drive turned on by itself. Empty = never");

            SoftWords = Config.Bind("Ground", "SoftWords", "snow,mud,sand,swamp,marsh,bog,water,dune", "Ground under the tank whose object name contains one of these counts as Soft (Auto)");
            HardWords = Config.Bind("Ground", "HardWords", "road,asphalt,concrete,rock,stone,bridge,pavement,runway,building,cobble,brick", "Counts as Hard (Auto). Anything else counts as Firm");
            SoftThrust = Config.Bind("Ground", "SoftThrust", 1.0f, "How well the screws push along their length in soft ground (0..1): scales top speed, acceleration and turning");
            SoftRoll = Config.Bind("Ground", "SoftRoll", 0.4f, "How well the screws roll sideways in soft ground (0..1): scales crab speed");
            SoftGrip = Config.Bind("Ground", "SoftGrip", 1.0f, "How strongly the screws stop sideways sliding in soft ground (0..1)");
            FirmThrust = Config.Bind("Ground", "FirmThrust", 0.65f, "Firm ground (grass, dirt): push along the screws");
            FirmRoll = Config.Bind("Ground", "FirmRoll", 0.5f, "Firm ground: sideways roll");
            FirmGrip = Config.Bind("Ground", "FirmGrip", 0.5f, "Firm ground: sideways grip");
            HardThrust = Config.Bind("Ground", "HardThrust", 0.3f, "Hard ground (road, rock): push along the screws");
            HardRoll = Config.Bind("Ground", "HardRoll", 0.9f, "Hard ground: sideways roll");
            HardGrip = Config.Bind("Ground", "HardGrip", 0.15f, "Hard ground: sideways grip");

            ShowScrews = Config.Bind("Screws", "ShowScrews", true, "Draw a spinning screw over each side's running gear while screw drive is on");
            HideTracks = Config.Bind("Screws", "HideTracks", true, "Hide the running gear while screw drive is on: track links, road wheels, suspension arms and springs (the tracks still carry the tank; only their drawing is hidden)");
            DiameterScale = Config.Bind("Screws", "DiameterScale", 1.25f, "Screw diameter as a share of the running gear's height (top of the highest wheel to the bottom of the lowest). Over 1 makes the screws stand out around the wheels");
            if (Math.Abs(DiameterScale.Value - 1.0f) < 0.001f) DiameterScale.Value = 1.25f;   // 0.1.0 - 0.1.4 default: screws hid inside the wheels
            LengthScale = Config.Bind("Screws", "LengthScale", 1.0f, "Screw length as a share of the running gear's length (front of the first wheel to the back of the last)");
            DiameterMetres = Config.Bind("Screws", "DiameterMetres", 0f, "Fixed screw diameter in metres. 0 = from the running gear (DiameterScale)");
            LengthMetres = Config.Bind("Screws", "LengthMetres", 0f, "Fixed screw length in metres. 0 = from the running gear (LengthScale)");
            PitchToDiameter = Config.Bind("Screws", "PitchToDiameter", 0.9f, "Distance from one turn of the screw blade to the next, as a share of the diameter");
            CoreToDiameter = Config.Bind("Screws", "CoreToDiameter", 0.7f, "Diameter of the screw's drum (without the blade) as a share of the full diameter");
            if (Math.Abs(CoreToDiameter.Value - 0.6f) < 0.001f) CoreToDiameter.Value = 0.7f;   // 0.1.0 - 0.1.4 default
            SideOffset = Config.Bind("Screws", "SideOffsetMetres", 0f, "Moves both screws outward (+) or inward (-)");
            HeightOffset = Config.Bind("Screws", "HeightOffsetMetres", 0f, "Moves both screws up (+) or down (-)");
            VisualMaxRevPerSecond = Config.Bind("Screws", "VisualMaxRevPerSecond", 4f, "Fastest the drawn screws spin (turns per second), so they don't flicker at speed");
            ScrewColour = Config.Bind("Screws", "Colour", "#5E5F58", "Screw colour as #RRGGBB. Empty = leave the material's own colour");

            LogInterval = Config.Bind("Debug", "LogIntervalSeconds", 0.5f, "How often a line goes into the drive log while screw drive is on");
            ShowOverlay = Config.Bind("Debug", "ShowOverlay", true, "Show the status box (version, on / off, speed, ground, push). The hide key and the HIDE button switch this");
            NotesEnabled = Config.Bind("Debug", "NotesEnabled", true, "Debug notes tool (snapshot plus notes, saved for review). Set false to remove it");

            // 0.1.0 - 0.1.2 defaults that clash with the Modern Day mod (Q / E gear shift, G / H smoke) and the game (F4 weapon slot)
            Move(NotesKey, "F4", "End"); Move(CrabLeftKey, "Q", "Semicolon, Numpad4"); Move(CrabRightKey, "E", "Quote, Numpad6"); Move(CrabLeftKey, "Comma", "Semicolon, Numpad4"); Move(CrabRightKey, "Period", "Quote, Numpad6");   // comma / full stop switch vehicles in the game Move(GroundKey, "G", "LeftBracket"); Move(HandlingKey, "H", "Backslash");

            ModLog.Init(Log);
            new Harmony(GUID).PatchAll(Assembly.GetExecutingAssembly());
            ModLog.Info($"{NAME} v{VERSION} loaded. {K(ToggleKey.Value)} = screw drive on / off, {K(CrabLeftKey.Value)} / {K(CrabRightKey.Value)} = crab, {K(GroundKey.Value)} = ground, {K(HandlingKey.Value)} = handling, {K(TrackModeKey.Value)} = track mode, {K(NotesKey.Value)} = debug notes. Files: {ModLog.Folder}");
            try
            {
                if (Directory.Exists(Path.Combine(Paths.BepInExRootPath, "plugins", "ScrewDriveTest")))
                {
                    TestModInstalled = true;
                    ModLog.Warn("The Screw Drive Test mod is also installed: remove BepInEx/plugins/ScrewDriveTest (it takes over the same tank)");
                }
            }
            catch { }
        }

        public static bool TestModInstalled;
        public static string PushAtGroundText() => $"{ForceAtGround.Value} (+{PushHeightOffset.Value} m)";

        void Move(ConfigEntry<string> e, string from, string to)
        {
            if (e.Value == from) { Log.LogInfo($"ScrewDrive: key moved from {from} to {to} (clash with another mod or the game)"); e.Value = to; }
        }

        /// <summary>A key as it reads on the keyboard, for the status box ("Comma" -> ",").</summary>
        public static string K(string setting)
        {
            var parts = (setting ?? "").Split(',');
            if (parts.Length > 1) { var o = new System.Collections.Generic.List<string>(); foreach (var p in parts) if (p.Trim().Length > 0) o.Add(K1(p.Trim())); return string.Join(" or ", o); }
            return K1((setting ?? "").Trim());
        }
        static string K1(string name)
        {
            if (name.StartsWith("Numpad", StringComparison.OrdinalIgnoreCase) && name.Length == 7) return "Num" + name.Substring(6);
            switch ((name ?? "").ToLowerInvariant())
            {
                case "comma": return ",";
                case "period": return ".";
                case "leftbracket": return "[";
                case "rightbracket": return "]";
                case "backslash": return "\\";
                case "slash": return "/";
                case "semicolon": return ";";
                case "quote": return "'";
                case "minus": return "-";
                case "equals": return "=";
                case "backquote": return "`";
                case "pageup": return "PgUp";
                default: return name;
            }
        }
    }

    public static class Loop
    {
        static bool _started;
        public static void Update()
        {
            try
            {
                if (!_started) { _started = true; ModLog.Info("Loop started"); if (Plugin.TestModInstalled) Overlay.Flash("Remove the Screw Drive Test mod: both drive the same tank", 12f); }
                Drive.Update();
                Overlay.Update();
            }
            catch (Exception e) { ModLog.Error("Update: " + e); }
        }
        public static void FixedPre() { try { Drive.FixedPre(); } catch (Exception e) { ModLog.Error("FixedPre: " + e); } }
        public static void FixedPost() { try { Drive.FixedPost(); } catch (Exception e) { ModLog.Error("FixedPost: " + e); } }
    }

    [HarmonyPatch(typeof(SprocketApplication), "Update")]
    static class AppUpdatePatch { static void Postfix() { Loop.Update(); } }

    [HarmonyPatch(typeof(SprocketApplication), "FixedUpdate")]
    static class AppFixedUpdatePatch
    {
        static void Prefix() { Loop.FixedPre(); }
        static void Postfix() { Loop.FixedPost(); }
    }
}
