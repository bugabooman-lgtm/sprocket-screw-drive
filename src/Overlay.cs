using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ScrewDrive
{
    /// <summary>
    /// The on-screen part: a small status box (version, on / off, speed, push force) that doubles as the mod's menu
    /// (click SCREW DRIVE or NOTES, or use the keys), and the debug notes panel.
    /// uGUI + TextMeshPro built in code; no IMGUI (stripped in this build) and no injected classes. Keys are polled.
    /// </summary>
    public static class Overlay
    {
        static GameObject _root, _box, _notes;
        static TextMeshProUGUI _status, _notesText;
        static RectTransform _btnDrive, _btnNotes, _btnHide;
        static Image _btnDriveImg, _btnNotesImg;
        static TMP_FontAsset _font;
        static bool _built;
        static float _nextBuildTry, _flashUntil;
        static string _flash = "";

        public static bool Typing => _notes != null && _notes.activeSelf;

        static readonly Color BoxCol = new Color(0.06f, 0.07f, 0.08f, 0.78f);
        static readonly Color BtnOff = new Color(0.30f, 0.30f, 0.30f, 1f);
        static readonly Color BtnOn = new Color(0.20f, 0.55f, 0.25f, 1f);
        static readonly Color BtnNotes = new Color(0.22f, 0.30f, 0.45f, 1f);

        public static void Flash(string msg, float seconds = 3f) { _flash = msg; _flashUntil = Time.unscaledTime + seconds; }

        public static void Update()
        {
            if (!_built)
            {
                if (Time.realtimeSinceStartup < _nextBuildTry) return;
                _nextBuildTry = Time.realtimeSinceStartup + 2f;
                Build();
                if (!_built) return;
            }
            if (_root == null || _root.WasCollected) { _built = false; return; }

            bool notesOn = Plugin.NotesEnabled.Value;
            if (notesOn && !Typing && Drive.Pressed(Plugin.NotesKey.Value)) OpenNotes();
            else if (Typing) TypeNotes();
            Notes.Tick();

            if (!Typing && Drive.Pressed(Plugin.HideBoxKey.Value)) ToggleBox();
            _box.SetActive(Plugin.ShowOverlay.Value);
            if (_box.activeSelf) DrawStatus(notesOn);
            if (_btnNotes != null) _btnNotes.gameObject.SetActive(notesOn);
            HandleMouse(notesOn);
        }

        // ------------------------------------------------------------------ status box
        static void DrawStatus(bool notesOn)
        {
            var sb = new StringBuilder();
            sb.Append($"<b>Screw Drive</b> <size=80%>v{Plugin.VERSION}</size>\n");
            if (Drive.On)
            {
                sb.Append($"Speed {Drive.FwdSpeed:0.0} / {Drive.TargetSpeed:0.0} m/s   sideways {Drive.SideSpeed:0.0} / {Drive.TargetSide:0.0}   turn {Drive.TurnRate:0} / {Drive.TargetTurn:0}\n");
                sb.Append($"Screws L {Pct(Drive.SpinL)}  R {Pct(Drive.SpinR)}   push {Drive.PushForceN / 1000f:0.0} kN{(Drive.PushLimited ? " <color=#fb6>(limit)</color>" : "")}   drag {Drive.ResistForceN / 1000f:0.0} kN\n");
                sb.Append($"[{Plugin.K(Plugin.GroundKey.Value)}] Ground {Ground.Describe()}\n");
                string leak = !Drive.TrackCut ? "tracks Follow" : Drive.LeakSteps == 0 ? "tracks Cut" : $"tracks Cut, leak <color=#fb6>{Drive.LeakSteps}</color>";
                sb.Append($"[{Plugin.K(Plugin.HandlingKey.Value)}] {Drive.HandlingName}   [{Plugin.K(Plugin.TrackModeKey.Value)}] {leak}   [{Plugin.K(Plugin.CrabLeftKey.Value)} / {Plugin.K(Plugin.CrabRightKey.Value)}] crab{(Drive.Tipped ? "   <color=#fb6>tipped: screws stopped</color>" : Drive.Grounded ? "" : "   <color=#fb6>not touching ground</color>")}\n");
            }
            else sb.Append(Drive.Vehicle != null ? $"Tank: {Drive.VehicleName}\n" : "No tank yet: start a test drive\n");
            if (Time.unscaledTime < _flashUntil) sb.Append($"<color=#ff8>{_flash}</color>\n");
            _status.text = sb.ToString();
            _btnDriveImg.color = Drive.On ? BtnOn : BtnOff;
            SetLabel(_btnDrive, $"SCREW DRIVE {(Drive.On ? "ON" : "OFF")}  [{Plugin.K(Plugin.ToggleKey.Value)}]");
            if (notesOn) SetLabel(_btnNotes, $"NOTES  [{Plugin.K(Plugin.NotesKey.Value)}]");
            SetLabel(_btnHide, $"HIDE  [{Plugin.K(Plugin.HideBoxKey.Value)}]");
        }

        static void ToggleBox()
        {
            Plugin.ShowOverlay.Value = !Plugin.ShowOverlay.Value;
            ModLog.Info($"Status box {(Plugin.ShowOverlay.Value ? "shown" : "hidden")} ({Plugin.K(Plugin.HideBoxKey.Value)})");
            if (Plugin.ShowOverlay.Value) Flash($"Status box back. {Plugin.K(Plugin.HideBoxKey.Value)} hides it again");
        }

        static string Pct(float v) => (v >= 0f ? "+" : "-") + Mathf.Abs(v * 100f).ToString("0") + "%";

        static void SetLabel(RectTransform btn, string text)
        {
            try { var t = btn.GetComponentInChildren<TextMeshProUGUI>(true); if (t != null && t.text != text) t.text = text; } catch { }
        }

        static void HandleMouse(bool notesOn)
        {
            try
            {
                if (!Cursor.visible || !_box.activeSelf) return;
                var mouse = Mouse.current; if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
                Vector2 mp = mouse.position.ReadValue();
                if (RectTransformUtility.RectangleContainsScreenPoint(_btnDrive, mp, null) && !Typing) Drive.Toggle();
                else if (notesOn && RectTransformUtility.RectangleContainsScreenPoint(_btnNotes, mp, null) && !Typing) OpenNotes();
                else if (_btnHide != null && RectTransformUtility.RectangleContainsScreenPoint(_btnHide, mp, null) && !Typing) ToggleBox();
            }
            catch { }
        }

        // ------------------------------------------------------------------ notes panel
        static readonly StringBuilder _typed = new StringBuilder();

        static void OpenNotes()
        {
            Notes.Begin();
            _typed.Clear();
            _notes.SetActive(true);
            RedrawNotes();
        }

        static void CloseNotes(bool save)
        {
            if (save) { var where = Notes.Save(_typed.ToString()); Flash(where != null ? "Note saved" : "Note could not be saved (see log)"); }
            else { Notes.Cancel(); Flash("Note cancelled"); }
            _notes.SetActive(false);
        }

        static void RedrawNotes()
        {
            var sb = new StringBuilder();
            sb.Append($"<b>Debug note</b>  <size=80%>Screw Drive v{Plugin.VERSION}, snapshot taken {Notes.TakenAt:HH:mm:ss}{(Notes.ShotRequested ? " with a screenshot" : "")}</size>\n");
            sb.Append("<size=80%>Type what you see or changed. Enter saves, Esc or ").Append(Plugin.K(Plugin.NotesKey.Value)).Append(" cancels. Stop the tank first: the game still reads your keys.</size>\n\n");
            sb.Append("<color=#fff>").Append(Escape(_typed.ToString())).Append("<color=#8cf>|</color></color>\n\n");
            var list = Notes.Recent(5);
            sb.Append($"<size=80%><color=#aaa>Saved notes ({Notes.Count()}), newest first, in BepInEx/ScrewDrive/notes:</color>\n");
            foreach (var n in list) sb.Append("<color=#aaa>- ").Append(Escape(n)).Append("</color>\n");
            sb.Append("</size>");
            _notesText.text = sb.ToString();
        }

        static string Escape(string s) => s.Replace("<", "<noparse><</noparse>");

        static List<(Key key, char lower, char upper)> _typeKeys;
        static Key _back, _enter, _numEnter, _esc;

        static void BuildTypeKeys()
        {
            _typeKeys = new List<(Key, char, char)>();
            void Add(string name, char lo, char up) { if (Enum.TryParse(name, true, out Key k) && (int)k != 0) _typeKeys.Add((k, lo, up)); }
            for (char c = 'a'; c <= 'z'; c++) Add(c.ToString(), c, char.ToUpperInvariant(c));
            const string shifted = ")!@#$%^&*(";
            for (int d = 0; d <= 9; d++) { Add("Digit" + d, (char)('0' + d), shifted[d]); Add("Numpad" + d, (char)('0' + d), (char)('0' + d)); }
            Add("Space", ' ', ' '); Add("Period", '.', '>'); Add("Comma", ',', '<'); Add("Minus", '-', '_'); Add("Equals", '=', '+');
            Add("Slash", '/', '?'); Add("Semicolon", ';', ':'); Add("Quote", '\'', '"'); Add("LeftBracket", '[', '{'); Add("RightBracket", ']', '}');
            Add("NumpadPeriod", '.', '.'); Add("NumpadPlus", '+', '+'); Add("NumpadMinus", '-', '-');
            Enum.TryParse("Backspace", true, out _back); Enum.TryParse("Enter", true, out _enter); Enum.TryParse("NumpadEnter", true, out _numEnter); Enum.TryParse("Escape", true, out _esc);
        }

        static bool Down(Keyboard kb, Key k) { try { return (int)k != 0 && kb[k].wasPressedThisFrame; } catch { return false; } }
        static bool Hold(Keyboard kb, string n) { try { return Drive.KeyOf(n, out var k) && kb[k].isPressed; } catch { return false; } }

        static void TypeNotes()
        {
            var kb = Keyboard.current; if (kb == null) return;
            if (_typeKeys == null) BuildTypeKeys();
            if (Down(kb, _enter) || Down(kb, _numEnter)) { CloseNotes(true); return; }
            if (Down(kb, _esc) || Drive.Pressed(Plugin.NotesKey.Value)) { CloseNotes(false); return; }
            bool changed = false;
            if (Down(kb, _back) && _typed.Length > 0) { _typed.Length--; changed = true; }
            bool shift = Hold(kb, "LeftShift") || Hold(kb, "RightShift");
            foreach (var (key, lo, up) in _typeKeys)
                if (Down(kb, key) && _typed.Length < 2000) { _typed.Append(shift ? up : lo); changed = true; }
            if (changed) RedrawNotes();
        }

        // ------------------------------------------------------------------ building the UI
        static void Build()
        {
            try
            {
                _font = FindFont();
                if (_font == null) return;
                _root = new GameObject("ScrewDrive_UI");
                UnityEngine.Object.DontDestroyOnLoad(_root);
                var canvas = _root.AddComponent<Canvas>();
                canvas.renderMode = (RenderMode)0;            // ScreenSpaceOverlay
                canvas.sortingOrder = 31990;
                var scaler = _root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = (CanvasScaler.ScaleMode)1;   // ScaleWithScreenSize
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                // status box, top left (below where the game puts its own top-left text)
                _box = Panel(_root.transform, "Status", new Vector2(12, -150), new Vector2(560, 196), BoxCol);
                _status = Label(_box.transform, new Vector2(10, -6), new Vector2(540, 140), 17, (TextAlignmentOptions)257);
                var bd = Button(_box.transform, new Vector2(10, -154), new Vector2(260, 34), BtnOff); _btnDrive = bd.Item1; _btnDriveImg = bd.Item2;
                var bn = Button(_box.transform, new Vector2(278, -154), new Vector2(150, 34), BtnNotes); _btnNotes = bn.Item1; _btnNotesImg = bn.Item2;
                var bh = Button(_box.transform, new Vector2(436, -154), new Vector2(114, 34), BtnOff); _btnHide = bh.Item1;

                // notes panel, centre
                _notes = Panel(_root.transform, "Notes", new Vector2(460, -200), new Vector2(1000, 560), new Color(0.05f, 0.06f, 0.08f, 0.94f));
                _notesText = Label(_notes.transform, new Vector2(16, -12), new Vector2(968, 536), 20, (TextAlignmentOptions)257);
                _notes.SetActive(false);

                _built = true;
                ModLog.Info("Overlay ready");
            }
            catch (Exception e) { ModLog.Warn("overlay: " + e.Message); }
        }

        static GameObject Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color c)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            return go;
        }

        static TextMeshProUGUI Label(Transform parent, Vector2 pos, Vector2 size, float fs, TextAlignmentOptions align)
        {
            var go = new GameObject("Text"); go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = _font; t.fontSize = fs; t.alignment = align; t.color = Color.white; t.richText = true; t.raycastTarget = false;
            t.enableWordWrapping = true;
            t.text = "";
            return t;
        }

        static (RectTransform, Image) Button(Transform parent, Vector2 pos, Vector2 size, Color c)
        {
            var go = Panel(parent, "Button", pos, size, c);
            var t = Label(go.transform, new Vector2(8, -6), new Vector2(size.x - 16, size.y - 8), 16, (TextAlignmentOptions)257);
            return (go.GetComponent<RectTransform>(), go.GetComponent<Image>());
        }

        static TMP_FontAsset FindFont()
        {
            try { var f = TMP_Settings.defaultFontAsset; if (f != null) return f; } catch { }
            try { var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>(); if (all != null) foreach (var f in all) if (f != null) return f; } catch { }
            return null;
        }
    }

    /// <summary>
    /// Debug notes: opening the panel takes a snapshot (the test's state, settings, recent log lines and, if the game allows,
    /// a screenshot); Enter saves it with your text in BepInEx/ScrewDrive/notes/[date_time]/ for review later.
    /// Remove it by setting [Debug] NotesEnabled = false (the notes folder can be deleted any time).
    /// </summary>
    public static class Notes
    {
        public static DateTime TakenAt;
        public static bool ShotRequested;
        static string _dir, _snapshot;
        static string _deleteDir; static float _deleteAt;

        static string Root => Path.Combine(ModLog.Folder, "notes");

        public static void Begin()
        {
            TakenAt = DateTime.Now;
            _dir = Path.Combine(Root, TakenAt.ToString("yyyyMMdd_HHmmss"));
            var sb = new StringBuilder();
            sb.AppendLine($"{Plugin.NAME} v{Plugin.VERSION}, snapshot {TakenAt:yyyy-MM-dd HH:mm:ss}, game time {Time.time:0.0} s");
            sb.AppendLine();
            try { sb.AppendLine(Drive.Describe()); } catch (Exception e) { sb.AppendLine("state: " + e.Message); }
            sb.AppendLine("Settings: " + Settings());
            sb.AppendLine("Drive log: " + (string.IsNullOrEmpty(ModLog.CsvPath) ? "(none yet)" : Path.GetFileName(ModLog.CsvPath)));
            sb.AppendLine();
            sb.AppendLine("Recent log lines:");
            foreach (var l in ModLog.Recent()) sb.AppendLine("  " + l);
            _snapshot = sb.ToString();
            ShotRequested = false;
            try { Directory.CreateDirectory(_dir); ShotRequested = Screenshot(Path.Combine(_dir, "screenshot.png")); }
            catch (Exception e) { ModLog.Warn("screenshot not available: " + e.Message); }
            ModLog.Info("Debug note started");
        }

        // in its own method: if this game build has no screen capture module, only this call fails
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool Screenshot(string path) => TryCapture(path);
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool TryCapture(string path)
        {
#if NO_SCREENSHOT
            return false;
#else
            try { ScreenCapture.CaptureScreenshot(path); return true; }
            catch (Exception e) { ModLog.Warn("screenshot: " + e.Message); return false; }
#endif
        }

        static string Settings()
        {
            return $"input {Plugin.InputSource.Value}, handling {Drive.HandlingName} (coupling {Plugin.Coupling.Value}), max {Plugin.MaxSpeed.Value} m/s fwd / {Plugin.MaxReverseSpeed.Value} back / {Plugin.MaxCrabSpeed.Value} crab, accel {Plugin.Acceleration.Value}, gain {Plugin.SpeedGain.Value}, " +
                   $"turn {Plugin.MaxTurnRate.Value} deg/s (accel {Plugin.TurnAcceleration.Value}, gain {Plugin.TurnGain.Value}), crab accel {Plugin.CrabAcceleration.Value}, side gain {Plugin.SideGain.Value}, spin-up {Plugin.ScrewSpinUp.Value}, " +
                   $"ground soft {Plugin.SoftThrust.Value}/{Plugin.SoftRoll.Value}/{Plugin.SoftGrip.Value}, firm {Plugin.FirmThrust.Value}/{Plugin.FirmRoll.Value}/{Plugin.FirmGrip.Value}, hard {Plugin.HardThrust.Value}/{Plugin.HardRoll.Value}/{Plugin.HardGrip.Value} (thrust/roll/grip), " +
                   $"screws show {Plugin.ShowScrews.Value}, hide tracks {Plugin.HideTracks.Value}, diameter x{Plugin.DiameterScale.Value} ({Plugin.DiameterMetres.Value} m), length x{Plugin.LengthScale.Value} ({Plugin.LengthMetres.Value} m), pitch {Plugin.PitchToDiameter.Value}, core {Plugin.CoreToDiameter.Value}, " +
                   $"push at ground {Plugin.PushAtGroundText()}, pitch/roll damping {Plugin.PitchRollDamping.Value}, tip angle {Plugin.TipAngle.Value}, cut track drive {Plugin.CutTrackDrive.Value}, release brakes {Plugin.ReleaseTrackBrakes.Value}, need ground {Plugin.NeedGroundContact.Value}, drag comp {Plugin.DragCompensation.Value}, invert steer {Plugin.InvertSteer.Value}";
        }

        public static string Save(string text)
        {
            try
            {
                Directory.CreateDirectory(_dir);
                File.WriteAllText(Path.Combine(_dir, "note.txt"), (string.IsNullOrWhiteSpace(text) ? "(no text)" : text.Trim()) + Environment.NewLine);
                File.WriteAllText(Path.Combine(_dir, "snapshot.txt"), _snapshot ?? "");
                ModLog.Info("Debug note saved: " + _dir + (string.IsNullOrWhiteSpace(text) ? "" : " : " + text.Trim()));
                return _dir;
            }
            catch (Exception e) { ModLog.Warn("note save: " + e.Message); return null; }
        }

        public static void Cancel()
        {
            _deleteDir = _dir; _deleteAt = Time.unscaledTime + 3f;   // the screenshot is written at the end of a frame: remove it a moment later
        }

        public static void Tick()
        {
            if (_deleteDir == null || Time.unscaledTime < _deleteAt) return;
            try { if (Directory.Exists(_deleteDir) && !File.Exists(Path.Combine(_deleteDir, "note.txt"))) Directory.Delete(_deleteDir, true); } catch { }
            _deleteDir = null;
        }

        public static int Count()
        {
            try { int n = 0; if (Directory.Exists(Root)) foreach (var d in Directory.GetDirectories(Root)) if (File.Exists(Path.Combine(d, "note.txt"))) n++; return n; } catch { return 0; }
        }

        public static List<string> Recent(int max)
        {
            var res = new List<string>();
            try
            {
                if (!Directory.Exists(Root)) return res;
                var dirs = Directory.GetDirectories(Root); Array.Sort(dirs); Array.Reverse(dirs);
                foreach (var d in dirs)
                {
                    var f = Path.Combine(d, "note.txt"); if (!File.Exists(f)) continue;
                    var first = File.ReadAllText(f).Trim().Replace('\n', ' ').Replace('\r', ' ');
                    if (first.Length > 90) first = first.Substring(0, 90) + "...";
                    res.Add($"{Path.GetFileName(d)}: {first}");
                    if (res.Count >= max) break;
                }
            }
            catch { }
            return res;
        }
    }
}
