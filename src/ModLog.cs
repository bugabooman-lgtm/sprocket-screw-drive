using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;

namespace ScrewDrive
{
    /// <summary>Logs to the BepInEx log, to BepInEx/ScrewDrive/ScrewDrive.log, and keeps the last lines for debug note snapshots.
    /// The drive log (one CSV line per interval while screw drive is on) goes to BepInEx/ScrewDrive/drive_[time].csv.</summary>
    public static class ModLog
    {
        static ManualLogSource _src;
        static StreamWriter _file, _csv;
        static readonly Queue<string> _recent = new Queue<string>();
        public static string Folder = "";
        public static string CsvPath = "";

        public static void Init(ManualLogSource src)
        {
            _src = src;
            try
            {
                Folder = Path.Combine(Paths.BepInExRootPath, "ScrewDrive");
                Directory.CreateDirectory(Folder);
                _file = new StreamWriter(new FileStream(Path.Combine(Folder, "ScrewDrive.log"), FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
                _file.WriteLine($"{Plugin.NAME} v{Plugin.VERSION}, started {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            }
            catch (Exception e) { src.LogWarning("ScrewDrive: could not open log file: " + e.Message); }
        }

        static void W(string lvl, string msg)
        {
            string line = $"{DateTime.Now:HH:mm:ss.fff} [{lvl}] {msg}";
            lock (_recent) { _recent.Enqueue(line); while (_recent.Count > 60) _recent.Dequeue(); }
            try { _file?.WriteLine(line); } catch { }
        }
        public static void Info(string m) { W("I", m); try { _src?.LogInfo(m); } catch { } }
        public static void Warn(string m) { W("W", m); try { _src?.LogWarning(m); } catch { } }
        public static void Error(string m) { W("E", m); try { _src?.LogError(m); } catch { } }
        public static string[] Recent() { lock (_recent) return _recent.ToArray(); }

        // ---- drive log
        
        public static void CsvStart()
        {
            try
            {
                CsvEnd();
                CsvPath = Path.Combine(Folder, $"drive_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
                _csv = new StreamWriter(new FileStream(CsvPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
                _csv.WriteLine("# " + Plugin.NAME + " v" + Plugin.VERSION);
                _csv.WriteLine(Drive.CsvHeader);
                Info("Drive log: " + CsvPath);
            }
            catch (Exception e) { Warn("drive log: " + e.Message); }
        }
        public static void Csv(string line) { try { _csv?.WriteLine(line); } catch { } }
        public static void CsvEnd() { try { _csv?.Dispose(); } catch { } _csv = null; }
    }
}
