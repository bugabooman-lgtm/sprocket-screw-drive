using System;
using UnityEngine;

namespace ScrewDrive
{
    public enum GroundType { Soft, Firm, Hard }

    /// <summary>
    /// What the screws are working in. Auto looks straight down from the hull a few times a second, takes the nearest thing
    /// that isn't part of your tank, and sorts it by its object name (Soft / Hard words in the settings, anything else Firm).
    /// The ground key cycles Auto, Soft, Firm, Hard, so on a snow map you can set Soft yourself if Auto can't tell.
    /// </summary>
    public static class Ground
    {
        public static bool Auto = true;
        public static GroundType Manual = GroundType.Firm, Detected = GroundType.Firm;
        public static string Surface = "";          // name of what Auto found under the tank
        public static float OriginHeight = 0.8f;    // how high the hull's origin sits above the ground (for the push at ground level)
        static float _next;
        static bool _inited, _rayFailed;

        public static GroundType Effective => Auto ? Detected : Manual;
        public static float Thrust => Effective == GroundType.Soft ? Plugin.SoftThrust.Value : Effective == GroundType.Hard ? Plugin.HardThrust.Value : Plugin.FirmThrust.Value;
        public static float Roll => Effective == GroundType.Soft ? Plugin.SoftRoll.Value : Effective == GroundType.Hard ? Plugin.HardRoll.Value : Plugin.FirmRoll.Value;
        public static float Grip => Effective == GroundType.Soft ? Plugin.SoftGrip.Value : Effective == GroundType.Hard ? Plugin.HardGrip.Value : Plugin.FirmGrip.Value;

        static void Init()
        {
            _inited = true;
            switch (Plugin.StartGround.Value)
            {
                case "Soft": Auto = false; Manual = GroundType.Soft; break;
                case "Firm": Auto = false; Manual = GroundType.Firm; break;
                case "Hard": Auto = false; Manual = GroundType.Hard; break;
                default: Auto = true; break;
            }
        }

        public static string Describe() => Auto ? $"{Detected} (auto{(Surface.Length > 0 ? ": " + Surface : "")})" : $"{Manual} (set by you)";

        public static void Cycle()
        {
            if (!_inited) Init();
            if (Auto) { Auto = false; Manual = GroundType.Soft; }
            else if (Manual == GroundType.Soft) Manual = GroundType.Firm;
            else if (Manual == GroundType.Firm) Manual = GroundType.Hard;
            else Auto = true;
            ModLog.Info("Ground: " + Describe());
            Overlay.Flash("Ground: " + (Auto ? "Auto (from what's under the tank)" : Manual == GroundType.Soft ? "Soft (snow, mud, sand)" : Manual == GroundType.Firm ? "Firm (grass, dirt)" : "Hard (road, rock)"));
        }

        public static void Update()
        {
            if (!_inited) Init();
            if (_rayFailed || Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 0.25f;
            var rb = Drive.Body;
            if (rb == null || rb.WasCollected) return;
            try { Look(rb); }
            catch (Exception e) { _rayFailed = true; ModLog.Warn("ground check not available, using Firm (the ground key still works): " + e.Message); }
        }

        static void Look(Rigidbody rb)
        {
            Transform root = rb.transform;
            Vector3 up = rb.rotation * Vector3.up;
            Vector3 origin = rb.position + up * 1.5f;
            var hits = Physics.RaycastAll(origin, -up, 8f, ~0, QueryTriggerInteraction.Ignore);
            if (hits == null) return;
            float best = float.MaxValue; Collider bestC = null;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                var c = h.collider;
                if (c == null) continue;
                try { if (c.transform.IsChildOf(root)) continue; } catch { continue; }
                if (h.distance < best) { best = h.distance; bestC = c; }
            }
            if (bestC == null) return;
            OriginHeight = Mathf.Clamp(best - 1.5f, 0f, 4f);
            if (!Auto) return;
            string name = "";
            try { name = bestC.name ?? ""; } catch { }
            try { var p = bestC.transform.parent; if (p != null) name = name + " / " + p.name; } catch { }
            if (name != Surface) { Surface = name; }
            var t = Classify(name);
            if (t != Detected) { Detected = t; ModLog.Info($"Ground (auto): {t}, on '{name}'"); }
        }

        static GroundType Classify(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (Has(n, Plugin.SoftWords.Value)) return GroundType.Soft;
            if (Has(n, Plugin.HardWords.Value)) return GroundType.Hard;
            return GroundType.Firm;
        }

        static bool Has(string n, string words)
        {
            foreach (var w in (words ?? "").Split(','))
            {
                var t = w.Trim().ToLowerInvariant();
                if (t.Length > 0 && n.Contains(t)) return true;
            }
            return false;
        }
    }
}
