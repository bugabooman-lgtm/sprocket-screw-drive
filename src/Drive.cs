using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sprocket.ContinuousTracks;
using Sprocket.VehicleControl;
using Sprocket.Vehicles;
using Sprocket.Vehicles.CrewSystems;
using Sprocket.Vehicles.Tracks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrewDrive
{
    /// <summary>
    /// The screw drive. While ON:
    ///  1. the game's track drive gets zero throttle and steer (Driver.Solution) in Cut mode, and the track brakes are released,
    ///  2. your keys set the two screws' spin: W / S both forward or back (counter-rotating), A / D one faster than the other,
    ///     Q / E both the same way (rolls the tank sideways),
    ///  3. every physics step the hull's forward speed, sideways speed and turn rate are pushed toward what those screw
    ///     speeds would give on the ground under the tank (only while a track touches the ground).
    /// Left screw is right-handed, right screw left-handed (a mirrored pair), so counter-rotation pushes forward and the
    /// sideways forces cancel; same-way rotation cancels the push and adds the sideways roll.
    /// </summary>
    public static class Drive
    {
        const float RadToDeg = 57.29578f;
        const int ControlPlayer = 1;   // Sprocket.Vehicles.Control.ControlType.Player

        public static bool On;
        public static VehicleBehaviour Vehicle;
        public static Rigidbody Body;
        public static Driver Driver;
        public static string VehicleName = "";
        static IntPtr _vehPtr;
        static float _nextScan;
        static bool _autoTried;

        public class TrackInfo { public TrackAssembly TA; public TrackBehaviour TB; public string Name; public bool Left; public float OrigBrake; }
        public static readonly List<TrackInfo> Tracks = new List<TrackInfo>();

        // input and screw state
        public static float Throttle, Steer, Crab;
        public static float SpinL, SpinR;            // screw spin, -1..1 (+ = the way that pushes forward for the left screw)
        public static float TurnCmd, CrabCmd;        // how much of the same-way spin is for turning (A / D) and how much for crabbing (Q / E), smoothed like the screws
        public static bool Simple;
        // last physics step (overlay / log)
        public static float TargetSpeed, FwdSpeed, SideSpeed, TargetSide, PushAccel, SideAccel, PushForceN, TargetTurn, TurnRate, TurnAccel;
        public static bool Grounded, PushLimited, Tipped, TrackCut = true;
        static float _pitchK = 0.3f, _rollK = 0.6f;   // 1 / (radius of gyration)^2 about the hull's side and length axes, from its size
        public static float ResistAccel, ResistForceN, ResistSide, ResistTurn;
        static float _expFwd, _expSide, _expTurn; static bool _haveExp;
        public static int Contacts, LeakSteps, Steps;
        static float _nextLog, _nextSummary, _onSince, _topSpeed, _topForce;

        // =====================================================================  per frame
        public static void Update()
        {
            if (Time.realtimeSinceStartup >= _nextScan || (Vehicle != null && Vehicle.WasCollected)) { _nextScan = Time.realtimeSinceStartup + 1f; Scan(); }
            if (!Overlay.Typing)
            {
                if (Pressed(Plugin.ToggleKey.Value)) Toggle();
                if (Pressed(Plugin.TrackModeKey.Value)) { TrackCut = !TrackCut; ModLog.Info($"Track mode: {(TrackCut ? "Cut" : "Follow")}"); Overlay.Flash($"Tracks: {(TrackCut ? "Cut (screws push alone)" : "Follow (tracks get your throttle too)")}"); }
                if (Pressed(Plugin.GroundKey.Value)) { Ground.Cycle(); }
                if (Pressed(Plugin.HandlingKey.Value)) { Simple = !Simple; ModLog.Info($"Handling: {HandlingName}"); Overlay.Flash(Simple ? $"Handling: Simple (A / D only turn, {Plugin.K(Plugin.CrabLeftKey.Value)} / {Plugin.K(Plugin.CrabRightKey.Value)} only crab)" : "Handling: Realistic (ground matters more, turn and crab mix a little)"); }
            }
            ReadInput();
            Ground.Update();
            if (On)
            {
                CutDrive();
                float k = Mathf.Clamp01(Time.deltaTime * Mathf.Max(0.1f, Plugin.ScrewSpinUp.Value));
                ScrewCommand(out float wl, out float wr, out float tc, out float cc);
                SpinL += (wl - SpinL) * k; SpinR += (wr - SpinR) * k;
                TurnCmd += (tc - TurnCmd) * k; CrabCmd += (cc - CrabCmd) * k;
            }
            else { SpinL = 0f; SpinR = 0f; TurnCmd = 0f; CrabCmd = 0f; }
            Screws.Update();
        }

        public static string HandlingName => Simple ? "Simple" : "Realistic";

        public static void FixedPre()
        {
            if (!On) return;
            try
            {
                if (TrackCut && Driver != null && !Driver.WasCollected)
                {
                    var s = Driver.Solution;
                    if (Math.Abs(s.Throttle) > 0.01f || Math.Abs(s.Steer) > 0.01f) LeakSteps++;
                }
            }
            catch { }
            CutDrive();
        }

        public static void FixedPost()
        {
            if (!On) return;
            Apply(Time.fixedDeltaTime);
            CutDrive();
        }

        // =====================================================================  vehicle
        static void Scan()
        {
            VehicleBehaviour player = null;
            try
            {
                var all = UnityEngine.Object.FindObjectsOfType<VehicleBehaviour>();
                if (all != null)
                    foreach (var vb in all)
                    {
                        if (vb == null) continue;
                        try { if ((int)vb.ControlType == ControlPlayer) { player = vb; break; } } catch { }
                    }
            }
            catch (Exception e) { ModLog.Warn("vehicle scan: " + e.Message); return; }

            IntPtr p = player != null ? player.Pointer : IntPtr.Zero;
            if (p != _vehPtr)
            {
                if (On) { ModLog.Info("Your tank changed: screw drive off"); SetOn(false); }
                Screws.Forget();
                _vehPtr = p; Vehicle = player; Body = null; Driver = null; Tracks.Clear(); VehicleName = ""; _autoTried = false;
                if (player != null)
                {
                    try { VehicleName = player.name; } catch { }
                    Resolve();
                    ModLog.Info($"Your tank: '{VehicleName}', mass {Mass():0} kg, tracks {Tracks.Count}, driver {(Driver != null ? "found" : "not found yet")}");
                }
            }
            else if (Vehicle != null && (Driver == null || Body == null || Tracks.Count == 0)) Resolve();

            if (Vehicle != null && !On && !_autoTried && Body != null && Tracks.Count > 0) { _autoTried = true; AutoOn(); }
        }

        static void AutoOn()
        {
            var words = (Plugin.AutoOnNames.Value ?? "").Split(',');
            string name = (VehicleName ?? "").ToLowerInvariant();
            foreach (var w in words)
            {
                var t = w.Trim().ToLowerInvariant();
                if (t.Length > 0 && name.Contains(t)) { ModLog.Info($"'{VehicleName}' has '{t}' in its name: screw drive on by itself"); SetOn(true); return; }
            }
        }

        static float Mass() { try { return Body != null ? Body.mass : 0f; } catch { return 0f; } }

        static void Resolve()
        {
            if (Vehicle == null) return;
            try { Body = Vehicle.Rigidbody; } catch { }
            if (Driver == null)
            {
                try
                {
                    var modules = Vehicle.modules;
                    for (int i = 0; modules != null && i < modules.Count && Driver == null; i++)
                    {
                        var crew = modules[i]?.TryCast<VehicleCrewWorkspaceModule>();
                        if (crew == null) continue;
                        var tasks = crew.tasks;
                        if (tasks == null) continue;
                        for (int t = 0; t < tasks.Length; t++)
                        {
                            var d = tasks[t]?.internalTask?.TryCast<Driver>();
                            if (d != null) { Driver = d; break; }
                        }
                    }
                }
                catch (Exception e) { ModLog.Warn("driver lookup: " + e.Message); }
            }
            if (Tracks.Count == 0)
            {
                try
                {
                    foreach (var t in Vehicle.GetComponentsInChildren<TrackAssembly>(true))
                    {
                        if (t == null) continue;
                        var tb = t.Controller?.TryCast<TrackBehaviour>();
                        if (tb == null) continue;
                        var ti = new TrackInfo { TA = t, TB = tb, Name = "track" };
                        try { ti.Name = t.name; } catch { }
                        try { ti.Left = t.LeftSide; } catch { }
                        try { ti.OrigBrake = tb.maxBrake; } catch { }
                        Tracks.Add(ti);
                    }
                }
                catch (Exception e) { ModLog.Warn("track lookup: " + e.Message); }
            }
        }

        // =====================================================================  on / off
        public static void Toggle() => SetOn(!On);

        static void SetOn(bool on)
        {
            if (on == On) return;
            if (on)
            {
                if (Vehicle == null || Vehicle.WasCollected) { Scan(); }
                if (Vehicle == null) { ModLog.Warn("No tank of yours found: start a test drive first"); Overlay.Flash("No tank found: start a test drive first"); return; }
                Resolve();
                if (Body == null) { ModLog.Warn("Your tank has no physics body yet"); Overlay.Flash("Tank not ready yet"); return; }
                On = true; TrackCut = Plugin.CutTrackDrive.Value; _haveExp = false; ResistAccel = 0f; ResistSide = 0f; ResistTurn = 0f;
                _onSince = Time.time; LeakSteps = 0; Steps = 0; _topSpeed = 0f; _topForce = 0f; _nextLog = 0f; _nextSummary = Time.time + 5f;
                foreach (var ti in Tracks)
                {
                    try { ti.OrigBrake = ti.TB.maxBrake; if (Plugin.ReleaseTrackBrakes.Value) ti.TB.maxBrake = 0f; } catch (Exception e) { ModLog.Warn($"brake release {ti.Name}: {e.Message}"); }
                }
                Gyration();
                ModLog.CsvStart();
                ModLog.Info($"Screw drive ON for '{VehicleName}': mass {Mass():0} kg, {Tracks.Count} tracks, driver {(Driver != null ? "found" : "NOT found: the track drive can't be cut")}, input {Plugin.InputSource.Value}, handling {HandlingName}, ground {Ground.Describe()}, tracks {(TrackCut ? "Cut" : "Follow")}");
                Screws.Show(true);
                Overlay.Flash("Screw drive ON");
            }
            else
            {
                On = false;
                foreach (var ti in Tracks) { try { if (ti.TB != null && !ti.TB.WasCollected) ti.TB.maxBrake = ti.OrigBrake; } catch { } }
                Screws.Show(false);
                ModLog.Info($"Screw drive OFF after {Time.time - _onSince:0.0} s: top speed {_topSpeed:0.0} m/s, top push {_topForce / 1000f:0.0} kN, drive leak {LeakSteps}/{Steps} physics steps. Track brakes put back");
                ModLog.CsvEnd();
                Overlay.Flash("Screw drive OFF");
            }
        }

        // the hull treated as a solid box of its own size: how easily a push at the ground tips it
        static void Gyration()
        {
            try
            {
                var b = Vehicle.WorldBounds; var sz = b.size;
                float l = Mathf.Max(sz.x, sz.z), wd = Mathf.Min(sz.x, sz.z), h = sz.y;
                l = Mathf.Clamp(l, 2f, 20f); wd = Mathf.Clamp(wd, 1.5f, 8f); h = Mathf.Clamp(h, 1f, 6f);
                _pitchK = 12f / (l * l + h * h); _rollK = 12f / (wd * wd + h * h);
                ModLog.Info($"Hull size {l:0.0} x {wd:0.0} x {h:0.0} m: pitch factor {_pitchK:0.000}, roll factor {_rollK:0.000}, push height {Ground.OriginHeight + Plugin.PushHeightOffset.Value:0.00} m");
            }
            catch (Exception e) { ModLog.Warn("hull size: " + e.Message); }
        }

        // =====================================================================  input
        static readonly Dictionary<string, Key> _keys = new Dictionary<string, Key>();
        public static bool KeyOf(string name, out Key k)
        {
            k = default;
            if (string.IsNullOrEmpty(name)) return false;
            if (_keys.TryGetValue(name, out k)) return (int)k != 0;
            if (!Enum.TryParse(name, true, out k)) k = default;
            _keys[name] = k;
            return (int)k != 0;
        }
        // a key setting can list more than one key, separated by commas ("Semicolon, Numpad4"): any of them works
        static readonly Dictionary<string, string[]> _lists = new Dictionary<string, string[]>();
        static string[] Names(string setting)
        {
            setting ??= "";
            if (!_lists.TryGetValue(setting, out var l)) { l = setting.Split(','); for (int i = 0; i < l.Length; i++) l[i] = l[i].Trim(); _lists[setting] = l; }
            return l;
        }
        public static bool Pressed(string setting)
        {
            try { var kb = Keyboard.current; if (kb == null) return false; foreach (var n in Names(setting)) if (KeyOf(n, out var k) && kb[k].wasPressedThisFrame) return true; } catch { }
            return false;
        }
        static bool Held(Keyboard kb, string setting)
        {
            try { foreach (var n in Names(setting)) if (KeyOf(n, out var k) && kb[k].isPressed) return true; } catch { }
            return false;
        }

        static void ReadInput()
        {
            if (Overlay.Typing) { Throttle = 0f; Steer = 0f; Crab = 0f; return; }
            var kb = Keyboard.current;
            if (kb != null) Crab = (Held(kb, Plugin.CrabRightKey.Value) ? 1f : 0f) - (Held(kb, Plugin.CrabLeftKey.Value) ? 1f : 0f);
            else Crab = 0f;
            if (Plugin.InputSource.Value == "Game")
            {
                try { if (Driver != null && !Driver.WasCollected) { var s = Driver.Solution; Throttle = Mathf.Clamp(s.Throttle, -1f, 1f); Steer = Mathf.Clamp(s.Steer, -1f, 1f); } } catch { }
                return;
            }
            if (kb == null) { Throttle = 0f; Steer = 0f; return; }
            Throttle = (Held(kb, Plugin.ForwardKey.Value) ? 1f : 0f) - (Held(kb, Plugin.BackKey.Value) ? 1f : 0f);
            Steer = (Held(kb, Plugin.RightKey.Value) ? 1f : 0f) - (Held(kb, Plugin.LeftKey.Value) ? 1f : 0f);
        }

        /// <summary>The two screws' spin from the keys, -1..1 each (scaled together so neither goes past 1).</summary>
        static void ScrewCommand(out float wl, out float wr, out float turn, out float crab)
        {
            float steer = Plugin.InvertSteer.Value ? -Steer : Steer;
            wl = Throttle + steer + Crab;     // left screw (right-handed): + pushes forward
            wr = -Throttle + steer + Crab;    // right screw (left-handed): - pushes forward
            float m = Mathf.Max(1f, Mathf.Max(Mathf.Abs(wl), Mathf.Abs(wr)));
            wl /= m; wr /= m; turn = steer / m; crab = Crab / m;
        }

        static void CutDrive()
        {
            if (!TrackCut || Driver == null) return;
            try { if (!Driver.WasCollected) Driver.Solution = new DriveSolution(0f, 0f); } catch { }
        }

        // =====================================================================  the push
        static void Apply(float dt)
        {
            var rb = Body;
            if (rb == null || rb.WasCollected || Vehicle == null || Vehicle.WasCollected) return;
            if (rb.isKinematic) return;
            Steps++;

            Quaternion rot = rb.rotation;
            Vector3 fwd = rot * Vector3.forward, up = rot * Vector3.up, right = rot * Vector3.right;
            Vector3 v = rb.linearVelocity, w = rb.angularVelocity;
            FwdSpeed = Vector3.Dot(v, fwd);
            SideSpeed = Vector3.Dot(v, right);
            TurnRate = Vector3.Dot(w, up) * RadToDeg;

            Contacts = 0;
            foreach (var ti in Tracks)
            {
                try
                {
                    if (ti.TB.inContact) Contacts++;
                    if (Plugin.ReleaseTrackBrakes.Value && ti.TB.maxBrake != 0f) { ti.TB.maxBrake = 0f; }
                }
                catch { }
            }
            Grounded = !Plugin.NeedGroundContact.Value || Tracks.Count == 0 || Contacts > 0;

            // what the last physics step did to the speeds we left the hull with (tracks, ground, slope, collisions)
            if (_haveExp && dt > 0f)
            {
                float k = Mathf.Clamp01(dt / 0.3f);   // about 0.3 s smoothing
                ResistAccel += ((FwdSpeed - _expFwd) / dt - ResistAccel) * k;
                ResistSide += ((SideSpeed - _expSide) / dt - ResistSide) * k;
                ResistTurn += ((TurnRate - _expTurn) / dt - ResistTurn) * k;
            }

            // what the screws ask for, on this ground
            float thrust = Mathf.Clamp01(Ground.Thrust), roll = Mathf.Clamp01(Ground.Roll), grip = Mathf.Clamp01(Ground.Grip);
            float push = (SpinL - SpinR) * 0.5f;        // counter-rotating part: along the screws
                        // Same-way spin both turns the tank and rolls it sideways. A / D is meant as a turn and Q / E as a slide, so each
            // gets its own effect; Realistic adds a share of the other one (RealisticCoupling), Simple adds none.
            float couple = Simple ? 0f : Mathf.Clamp01(Plugin.Coupling.Value);
            float turnMul = Simple ? Mathf.Max(thrust, 0.6f) : thrust, sideMul = Simple ? Mathf.Max(roll, 0.6f) : roll;
            TargetTurn = (TurnCmd + couple * CrabCmd) * Plugin.MaxTurnRate.Value * turnMul;
            TargetSide = (CrabCmd + couple * TurnCmd) * Plugin.MaxCrabSpeed.Value * sideMul;
            TargetSpeed = (push >= 0f ? push * Plugin.MaxSpeed.Value : push * Plugin.MaxReverseSpeed.Value) * thrust;

            if (Grounded)
            {
                float acc = Mathf.Max(0f, Plugin.Acceleration.Value) * Mathf.Max(thrust, 0.2f), tacc = Mathf.Max(0f, Plugin.TurnAcceleration.Value);
                float sacc = Mathf.Max(0f, Plugin.CrabAcceleration.Value);
                PushAccel = Mathf.Clamp((TargetSpeed - FwdSpeed) * Plugin.SpeedGain.Value, -acc, acc);
                TurnAccel = Mathf.Clamp((TargetTurn - TurnRate) * Plugin.TurnGain.Value, -tacc, tacc);
                bool crabbing = Mathf.Abs(TargetSide) > 0.05f;
                SideAccel = Mathf.Clamp((TargetSide - SideSpeed) * Plugin.SideGain.Value, -sacc, sacc);
                if (!crabbing) SideAccel *= grip;       // not crabbing: the screws hold the tank against sliding as well as the ground lets them
                if (Plugin.DragCompensation.Value)
                {
                    // push through what holds the hull back, but only against the way you're asking it to go
                    // (when you let go, drag helps it stop and is left alone)
                    if (TargetSpeed > 0.01f && ResistAccel < 0f) PushAccel -= ResistAccel;
                    else if (TargetSpeed < -0.01f && ResistAccel > 0f) PushAccel -= ResistAccel;
                    if (TargetTurn > 0.1f && ResistTurn < 0f) TurnAccel -= ResistTurn;
                    else if (TargetTurn < -0.1f && ResistTurn > 0f) TurnAccel -= ResistTurn;
                    if (TargetSide > 0.05f && ResistSide < 0f) SideAccel -= ResistSide;
                    else if (TargetSide < -0.05f && ResistSide > 0f) SideAccel -= ResistSide;
                }
                float maxPush = Mathf.Max(acc, Plugin.MaxPushAcceleration.Value), maxTurn = Mathf.Max(tacc, Plugin.MaxTurnPush.Value);
                PushLimited = PushAccel > maxPush || PushAccel < -maxPush || TurnAccel > maxTurn || TurnAccel < -maxTurn || SideAccel > maxPush || SideAccel < -maxPush;
                PushAccel = Mathf.Clamp(PushAccel, -maxPush, maxPush);
                SideAccel = Mathf.Clamp(SideAccel, -maxPush, maxPush);
                TurnAccel = Mathf.Clamp(TurnAccel, -maxTurn, maxTurn);
                // too far over (nose down, on its side): the screws stop pushing until it's back on its tracks
                float tilt = Mathf.Clamp(Vector3.Dot(up, Vector3.up), -1f, 1f);
                Tipped = tilt < Mathf.Cos(Mathf.Clamp(Plugin.TipAngle.Value, 5f, 89f) / RadToDeg);
                if (Tipped) { PushAccel = 0f; SideAccel = 0f; TurnAccel = 0f; }
                v = v + fwd * (PushAccel * dt) + right * (SideAccel * dt);
                w = w + up * (TurnAccel * dt / RadToDeg);
                // Screws push where they touch the ground, not at the middle of the hull. Changing the hull's speed directly is a push
                // at its centre, while the tracks' drag acts at the ground, and the two together tip the tank forward when it speeds up.
                // So add the turn a push at ground level makes: speeding up lifts the nose a little, braking dips it, as on a real tank.
                if (Plugin.ForceAtGround.Value && !Tipped)
                {
                    float h = Mathf.Clamp(Ground.OriginHeight + Plugin.PushHeightOffset.Value, 0f, 3f);
                    w = w + right * (-PushAccel * h * _pitchK * dt) + fwd * (SideAccel * h * _rollK * dt);
                }
                // the screws' long footprint resists rocking: damp pitch and roll a little
                float damp = Mathf.Clamp01(Mathf.Max(0f, Plugin.PitchRollDamping.Value) * dt);
                if (damp > 0f && Contacts > 0) { float wp = Vector3.Dot(w, right), wr = Vector3.Dot(w, fwd); w = w - right * (wp * damp) - fwd * (wr * damp); }
                rb.linearVelocity = v;
                rb.angularVelocity = w;
                _expFwd = Vector3.Dot(v, fwd); _expSide = Vector3.Dot(v, right); _expTurn = Vector3.Dot(w, up) * RadToDeg; _haveExp = true;
            }
            else { PushAccel = 0f; SideAccel = 0f; TurnAccel = 0f; PushLimited = false; _expFwd = FwdSpeed; _expSide = SideSpeed; _expTurn = TurnRate; _haveExp = true; }

            float mass = 0f; try { mass = rb.mass; } catch { }
            PushForceN = mass * Mathf.Sqrt(PushAccel * PushAccel + SideAccel * SideAccel);
            ResistForceN = mass * ResistAccel;
            if (Math.Abs(FwdSpeed) > _topSpeed) _topSpeed = Math.Abs(FwdSpeed);
            if (Math.Abs(PushForceN) > _topForce) _topForce = Math.Abs(PushForceN);

            float now = Time.time;
            if (now >= _nextLog)
            {
                _nextLog = now + Mathf.Max(0.05f, Plugin.LogInterval.Value);
                ModLog.Csv(CsvLine(now - _onSince));
            }
            if (now >= _nextSummary)
            {
                _nextSummary = now + 5f;
                ModLog.Info($"Screw drive: speed {FwdSpeed:0.0}/{TargetSpeed:0.0} m/s, sideways {SideSpeed:0.0}/{TargetSide:0.0}, turn {TurnRate:0}/{TargetTurn:0} deg/s, screws L {SpinL:0.00} R {SpinR:0.00}, ground {Ground.Describe()}, push {PushForceN / 1000f:0.0} kN{(PushLimited ? " (at limit)" : "")}, drag {ResistForceN / 1000f:0.0} kN, tracks {(TrackCut ? "Cut" : "Follow")}, contact {Contacts}/{Tracks.Count}, leak {LeakSteps}/{Steps}");
            }
        }

        static string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);

        static string CsvLine(float t)
        {
            return string.Join(",", F(t), F(Throttle), F(Steer), F(Crab), F(SpinL), F(SpinR), Ground.Effective.ToString(), F(TargetSpeed), F(FwdSpeed), F(TargetSide), F(SideSpeed),
                F(TargetTurn), F(TurnRate), F(PushAccel), F(SideAccel), F(TurnAccel), F(PushForceN / 1000f), F(ResistAccel), F(ResistSide), F(ResistTurn),
                PushLimited ? "1" : "0", TrackCut ? "cut" : "follow", HandlingName, Grounded ? "1" : "0", Contacts.ToString(CultureInfo.InvariantCulture), LeakSteps.ToString(CultureInfo.InvariantCulture));
        }
        public const string CsvHeader = "time_s,throttle,steer,crab,screw_left,screw_right,ground,target_speed_ms,fwd_speed_ms,target_side_ms,side_speed_ms,target_turn_dps,turn_rate_dps,push_accel_ms2,side_accel_ms2,turn_accel_dps2,push_force_kN,drag_fwd_ms2,drag_side_ms2,drag_turn_dps2,push_at_limit,track_mode,handling,grounded,tracks_in_contact,drive_leak";

        /// <summary>Everything about the drive right now, for a debug note snapshot.</summary>
        public static string Describe()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Screw drive: {(On ? "ON" : "OFF")}, handling {HandlingName}, input {Plugin.InputSource.Value}, throttle {F(Throttle)}, steer {F(Steer)}, crab {F(Crab)}, screws L {F(SpinL)} R {F(SpinR)}, turn part {F(TurnCmd)}, crab part {F(CrabCmd)}");
            sb.AppendLine($"Ground: {Ground.Describe()} (thrust {F(Ground.Thrust)}, roll {F(Ground.Roll)}, grip {F(Ground.Grip)})");
            sb.AppendLine($"Tank: '{VehicleName}' {(Vehicle != null ? "" : "(none found)")}, driver {(Driver != null ? "found" : "not found")}, tracks {Tracks.Count}");
            try
            {
                if (Body != null && !Body.WasCollected)
                {
                    sb.AppendLine($"Mass {F(Body.mass)} kg, position {Body.position}, rotation {Body.rotation.eulerAngles}");
                    sb.AppendLine($"Velocity {Body.linearVelocity} (forward {F(FwdSpeed)} m/s, sideways {F(SideSpeed)} m/s), angular {Body.angularVelocity}");
                }
            }
            catch (Exception e) { sb.AppendLine("Body: " + e.Message); }
            sb.AppendLine($"Target speed {F(TargetSpeed)} m/s, sideways {F(TargetSide)} m/s, turn {F(TurnRate)}/{F(TargetTurn)} deg/s, push {F(PushAccel)} / side {F(SideAccel)} m/s2 = {F(PushForceN / 1000f)} kN, grounded {Grounded}, contact {Contacts}/{Tracks.Count}");
            sb.AppendLine($"Drag: forward {F(ResistAccel)} m/s2 = {F(ResistForceN / 1000f)} kN, sideways {F(ResistSide)} m/s2, turn {F(ResistTurn)} deg/s2, push at limit {PushLimited}, tracks {(TrackCut ? "Cut" : "Follow")}");
            sb.AppendLine($"Drive leak {LeakSteps}/{Steps} physics steps since ON, tipped {Tipped}, push height {F(Ground.OriginHeight + Plugin.PushHeightOffset.Value)} m, pitch factor {F(_pitchK)}, roll factor {F(_rollK)}");
            try { if (Driver != null && !Driver.WasCollected) { var s = Driver.Solution; sb.AppendLine($"Game driver input now: throttle {F(s.Throttle)}, steer {F(s.Steer)}"); } } catch { }
            foreach (var ti in Tracks)
            {
                try { sb.AppendLine($"  {ti.Name} ({(ti.Left ? "left" : "right")}): contact {ti.TB.inContact}, speed {F(ti.TB.trackVelocity)} m/s, brake {F(ti.TB.maxBrake)} (was {F(ti.OrigBrake)}), broken {ti.TB.broken}"); }
                catch (Exception e) { sb.AppendLine($"  {ti.Name}: {e.Message}"); }
            }
            sb.Append(Screws.Describe());
            return sb.ToString();
        }
    }
}
