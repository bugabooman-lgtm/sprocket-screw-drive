using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Sprocket.Vehicles.Tracks;
using UnityEngine;

namespace ScrewDrive
{
    /// <summary>
    /// The screws you see. While screw drive is on, the mod draws one screw per side over the running gear, sized from the
    /// game's wheel data (height of the running gear = screw diameter, its length = screw length), and spins each one with
    /// its screw's speed. The left one is a right-hand screw, the right one a left-hand screw. The track links are hidden
    /// (the tracks still carry the tank); road wheels are drawn by the game in a way a mod can't hide, so the screws cover them.
    /// Everything here is drawing only: it has no physics and never touches the game's own parts beyond hiding the links.
    /// </summary>
    public static class Screws
    {
        class Side
        {
            public string Name; public bool Left;
            public GameObject Go, Spin; public Mesh Mesh;
            public float Diameter, Length, Pitch; public Vector3 Centre;
            public float Angle; public int Wheels;
        }
        static readonly List<Side> _sides = new List<Side>();
        static bool _built, _shown, _failed;
        static string _material = "", _why = "";
        static float _nextHide;
        static IntPtr _builtFor;

        class Hidden { public Renderer R; public bool WasOn; }
        class Gear { public float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f, z0 = 1e9f, z1 = -1e9f, xs; public int n; }
        static readonly List<Hidden> _hiddenRenderers = new List<Hidden>();
        static readonly List<Sprocket.Vehicles.Tracks.Belts.TrackBelt> _hiddenBelts = new List<Sprocket.Vehicles.Tracks.Belts.TrackBelt>();


        // =====================================================================  on / off
        public static void Show(bool on)
        {
            _shown = on;
            if (on)
            {
                if (Plugin.ShowScrews.Value && (!_built || _builtFor != (Drive.Body != null ? Drive.Body.Pointer : IntPtr.Zero))) Build();
                SetVisible(Plugin.ShowScrews.Value);
                if (Plugin.HideTracks.Value) HideTracks();
            }
            else
            {
                SetVisible(false);
                RestoreTracks();
            }
        }

        /// <summary>Your tank changed or went away: drop everything (the old objects went with the old tank).</summary>
        public static void Forget()
        {
            try { foreach (var s in _sides) { try { if (s.Go != null && !s.Go.WasCollected) UnityEngine.Object.Destroy(s.Go); } catch { } } } catch { }
            _sides.Clear(); _built = false; _failed = false; _builtFor = IntPtr.Zero;
            _hiddenRenderers.Clear(); _hiddenBelts.Clear(); _collected = false; _rehidden = 0; _links = 0; _collectLog = ""; _mutedBelts.Clear(); _beltKinds = "";
        }

        public static void Update()
        {
            if (!_shown || !Drive.On) return;
            float dt = Time.deltaTime;
            if (_built)
            {
                foreach (var s in _sides)
                {
                    try
                    {
                        if (s.Spin == null || s.Spin.WasCollected) continue;
                        float revFull = Mathf.Min(Plugin.MaxSpeed.Value / Mathf.Max(0.05f, s.Pitch), Mathf.Max(0.1f, Plugin.VisualMaxRevPerSecond.Value));
                        float spin = s.Left ? Drive.SpinL : Drive.SpinR;
                        s.Angle = Mathf.Repeat(s.Angle + 360f * revFull * spin * dt, 360f);
                        s.Spin.transform.localRotation = Quaternion.AngleAxis(s.Angle, Vector3.forward);
                    }
                    catch { }
                }
            }
            if (Plugin.HideTracks.Value && Time.realtimeSinceStartup >= _nextHide) { _nextHide = Time.realtimeSinceStartup + 0.05f; HideTracks(); }
        }

        static void SetVisible(bool v)
        {
            foreach (var s in _sides) { try { if (s.Go != null && !s.Go.WasCollected) s.Go.SetActive(v); } catch { } }
        }

        // =====================================================================  track links, wheels, suspension
        // Everything the running gear draws: each track part's own models (the game's VehicleRendererGroup / VehicleRenderer),
        // the wheels' baked models, the belt's links and its low-detail belt. Collected once when screw drive turns on, then
        // kept hidden every half second (the game may switch them back on). Only drawing changes: the parts and their physics stay.
        static void HideTracks()
        {
            var root = Drive.Body != null ? Drive.Body.transform : null;
            if (root == null || Drive.Vehicle == null) return;
            if (!_collected) { _collected = true; PatchBeltRenderer(); Collect(root); }
            // the game can rebuild a belt's links (level of detail, damage): pick up new ones about once a second
            if (Time.realtimeSinceStartup >= _nextLinks)
            {
                _nextLinks = Time.realtimeSinceStartup + 1f;
                int before = _hiddenRenderers.Count;
                _mutedBelts.Clear();
                foreach (var belt in _hiddenBelts) { var b = belt; Safe(() => AddBeltLinks(b, root)); Safe(() => MuteBelt(b)); }
                if (_hiddenRenderers.Count > before) { _links += _hiddenRenderers.Count - before; }
            }
            int again = 0;
            foreach (var h in _hiddenRenderers)
            {
                try { if (h.R != null && !h.R.WasCollected && h.R.enabled) { h.R.enabled = false; again++; } } catch { }
            }
            foreach (var belt in _hiddenBelts)
            {
                try { if (belt != null && !belt.WasCollected && belt.segmentsVisible) { belt.segmentsVisible = false; again++; } } catch { }
                try { if (belt != null && !belt.WasCollected && belt.segmentsVisibleInOverlay) belt.segmentsVisibleInOverlay = false; } catch { }
            }
            _rehidden += again;
        }

        static bool _collected; static int _rehidden, _links; static float _nextLinks; static string _collectLog = "";

        static void Collect(Transform root)
        {
            int parts = 0, models = 0, baked = 0, belts = 0, children = 0;
            Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<Sprocket.Vehicles.VehicleComponent> all = null;
            try { all = Drive.Vehicle.GetComponentsInChildren<Sprocket.Vehicles.VehicleComponent>(true); } catch (Exception e) { ModLog.Warn("running gear parts: " + e.Message); }
            if (all != null)
                foreach (var vc in all)
                {
                    if (vc == null || !IsRunningGear(vc)) continue;
                    parts++;
                    models += Safe(() => AddModels(vc));
                    var wa = vc.TryCast<WheelArray>();
                    if (wa != null) baked += Safe(() => AddBaked(wa));
                    var belt = vc.TryCast<Sprocket.Vehicles.Tracks.Belts.TrackBelt>();
                    if (belt != null) { belts++; _hiddenBelts.Add(belt); baked += Safe(() => AddBeltRenderer(belt)); }
                    children += Safe(() => AddChildren(vc, root));
                }
            // the belts the tracks point to, in case they aren't among the parts above
            foreach (var ti in Drive.Tracks)
            {
                try
                {
                    var b = ti.TA?.Belt; if (b == null) continue;
                    bool known = false; foreach (var hb in _hiddenBelts) if (hb.Pointer == b.Pointer) { known = true; break; }
                    if (!known) { _hiddenBelts.Add(b); belts++; baked += Safe(() => AddBeltRenderer(b)); }
                }
                catch { }
            }
            int links = 0, muted = 0; foreach (var b0 in _hiddenBelts) { var b = b0; links += Safe(() => AddBeltLinks(b, root)); muted += Safe(() => MuteBelt(b)); }
            _nextLinks = Time.realtimeSinceStartup + 1f;
            _collectLog = $"{parts} running gear parts: {models} model renderers, {baked} wheel / belt renderers, {children} more under their objects, {belts} belts with {links} link renderers, {muted} belt drawers muted ({_beltKinds}, {_patched} drawing steps hooked)";
            ModLog.Info("Hiding the running gear: " + _collectLog);
        }

        static int Safe(Func<int> f) { try { return f(); } catch (Exception e) { ModLog.Warn("hide running gear: " + e.Message); return 0; } }

        static bool IsRunningGear(Sprocket.Vehicles.VehicleComponent vc)
        {
            return vc.TryCast<TrackAssembly>() != null || vc.TryCast<WheelArray>() != null || vc.TryCast<WheelMount>() != null || vc.TryCast<WheelMountArray>() != null
                || vc.TryCast<SuspensionArm>() != null || vc.TryCast<Suspension>() != null || vc.TryCast<SuspensionSpring>() != null
                || vc.TryCast<Axle>() != null || vc.TryCast<AxleBogie>() != null || vc.TryCast<AxleRod>() != null
                || vc.TryCast<Sprocket.Vehicles.Tracks.Belts.TrackBelt>() != null || vc.TryCast<Sprocket.Vehicles.Tracks.Belts.TrackBeltSegmentArray>() != null;
        }

        static void Add(Renderer r)
        {
            if (r == null || Ours(r.transform)) return;
            foreach (var h in _hiddenRenderers) if (h.R.Pointer == r.Pointer) return;
            _hiddenRenderers.Add(new Hidden { R = r, WasOn = r.enabled });
            r.enabled = false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int AddModels(Sprocket.Vehicles.VehicleComponent vc)
        {
            int n = 0; var groups = vc.models; if (groups == null) return 0;
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i]; if (g == null) continue;
                var lods = g.lods; if (lods == null) continue;
                for (int l = 0; l < lods.Length; l++) { var r = lods[l]?.renderer; if (r != null) { Add(r); n++; } }
            }
            return n;
        }

        static Renderer RendererOf(Sprocket.Vehicles.VehicleMeshRenderer vmr)
        {
            if (vmr == null) return null;
            var r = vmr.TryCast<Renderer>(); if (r != null) return r;
            var c = vmr.TryCast<Component>(); if (c != null) return c.GetComponent<Renderer>();
            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int AddBaked(WheelArray wa)
        {
            int n = 0; var bm = wa.bakedModels;
            if (bm != null) for (int i = 0; i < bm.Length; i++) { var r = RendererOf(bm[i]); if (r != null) { Add(r); n++; } }
            var sp = RendererOf(wa.bakedShadowProxyRenderer); if (sp != null) { Add(sp); n++; }
            return n;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int AddBeltRenderer(Sprocket.Vehicles.Tracks.Belts.TrackBelt b)
        {
            var r = RendererOf(b.minDetailBeltRenderer); if (r != null) { Add(r); return 1; }
            return 0;
        }

        // the track links: the belt's renderer keeps one MeshFilter per link, and they sit under the belt's own parent object
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int AddBeltLinks(Sprocket.Vehicles.Tracks.Belts.TrackBelt b, Transform root)
        {
            if (b == null || b.WasCollected) return 0;
            int n = 0;
            var br = b.beltRenderer?.TryCast<Sprocket.ContinuousTracks.TrackBeltRenderer>();
            var models = br?.models;
            if (models != null)
                for (int i = 0; i < models.Length; i++)
                {
                    var mf = models[i]; if (mf == null) continue;
                    var r = mf.GetComponent<Renderer>(); if (r != null) { Add(r); n++; }
                }
            var bp = b.beltParent;
            if (bp != null && bp.Pointer != root.Pointer && !root.IsChildOf(bp))
            {
                var rs = bp.GetComponentsInChildren<Renderer>(true);
                if (rs != null) foreach (var r in rs) { if (r != null) { Add(r); n++; } }
            }
            return n;
        }

        // The links of these belts are drawn all at once by the game's instanced belt renderer
        // (Sprocket.ContinuousTracks.Instanced.TrackBeltInstancedRenderer), with no objects to switch off. While screw drive is on,
        // its Update / LateUpdate are skipped for your own tank's belts only, so it draws nothing; the belt itself, its physics and
        // the renderer object are left exactly as they are (0.1.8 swapped the renderer object, which broke rebuilding the tank).
        static readonly HashSet<IntPtr> _mutedBelts = new HashSet<IntPtr>();
        static bool _patchTried; static int _patched; static string _beltKinds = "";

        static void PatchBeltRenderer()
        {
            if (_patchTried) return; _patchTried = true;
            try
            {
                Type t = null;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try { t = asm.GetType("Sprocket.ContinuousTracks.Instanced.TrackBeltInstancedRenderer", false); } catch { }
                    if (t != null) break;
                }
                if (t == null) { ModLog.Warn("Track links: the game's instanced belt renderer type wasn't found, links stay visible"); return; }
                var h = new HarmonyLib.Harmony(Plugin.GUID + ".belts");
                foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "Update" && m.Name != "LateUpdate") continue;
                    try { h.Patch(m, new HarmonyLib.HarmonyMethod(typeof(Screws), nameof(SkipIfMuted), null)); _patched++; }
                    catch (Exception e) { ModLog.Warn($"Track links: couldn't hook {m.Name}: {e.Message}"); }
                }
                ModLog.Info($"Track links: hooked {_patched} drawing steps of {t.FullName}");
            }
            catch (Exception e) { ModLog.Warn("Track links: " + e.Message); }
        }

        // runs before the game's belt drawing; false = skip it this frame (only for belts in the muted list)
        static bool SkipIfMuted(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase __instance)
        {
            try { return __instance == null || _mutedBelts.Count == 0 || !_mutedBelts.Contains(__instance.Pointer); } catch { return true; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int MuteBelt(Sprocket.Vehicles.Tracks.Belts.TrackBelt b)
        {
            if (b == null || b.WasCollected) return 0;
            var cur = b.beltRenderer; if (cur == null) return 0;
            string kind = KindOf(cur);
            if (!_beltKinds.Contains(kind)) _beltKinds = _beltKinds.Length == 0 ? kind : _beltKinds + ", " + kind;
            return _mutedBelts.Add(cur.Pointer) ? 1 : 0;
        }

        static string KindOf(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase o)
        {
            try { return TypeName(o); } catch { return "?"; }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static string TypeName(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase o)
        {
            var so = o.TryCast<Il2CppSystem.Object>();
            return so?.GetIl2CppType()?.FullName ?? "?";
        }

        // renderers under a running gear part's own object (never when that object is the hull's, which would hide the whole tank)
        static int AddChildren(Sprocket.Vehicles.VehicleComponent vc, Transform root)
        {
            if (vc.transform.Pointer == root.Pointer) return 0;
            int n = 0; var rs = vc.GetComponentsInChildren<Renderer>(true); if (rs == null) return 0;
            foreach (var r in rs) { if (r == null) continue; Add(r); n++; }
            return n;
        }

        static bool Ours(Transform t)
        {
            foreach (var s in _sides) { try { if (s.Go != null && t.IsChildOf(s.Go.transform)) return true; } catch { } }
            return false;
        }

        static void RestoreTracks()
        {
            foreach (var b in _hiddenBelts) { try { if (b != null && !b.WasCollected) b.segmentsVisible = true; } catch { } }
            foreach (var h in _hiddenRenderers) { try { if (h.R != null && !h.R.WasCollected && h.WasOn) h.R.enabled = true; } catch { } }
            _mutedBelts.Clear();
            _hiddenBelts.Clear(); _hiddenRenderers.Clear(); _collected = false;
        }

        // =====================================================================  building
        static void Build()
        {
            Forget();
            var rb = Drive.Body; if (rb == null) return;
            _builtFor = rb.Pointer;
            try
            {
                Transform root = rb.transform;
                // the running gear, per side, in the hull's own space
                var gear = new Dictionary<bool, Gear>();
                foreach (var wa in Drive.Vehicle.GetComponentsInChildren<WheelArray>(true))
                {
                    if (wa == null) continue;
                    float r = 0f; try { r = wa.Radius; } catch { }
                    if (r <= 0.01f) continue;
                    var ts = wa.GetComponentsInChildren<Transform>(true);   // the array and, if the game makes them, one transform per wheel
                    if (ts == null) continue;
                    foreach (var t in ts)
                    {
                        if (t == null) continue;
                        var c = root.InverseTransformPoint(t.position);
                        bool left = c.x < 0f;
                        if (!gear.TryGetValue(left, out var g)) gear[left] = g = new Gear();
                        g.x0 = Math.Min(g.x0, c.x); g.x1 = Math.Max(g.x1, c.x);
                        g.y0 = Math.Min(g.y0, c.y - r); g.y1 = Math.Max(g.y1, c.y + r);
                        g.z0 = Math.Min(g.z0, c.z - r); g.z1 = Math.Max(g.z1, c.z + r);
                        g.xs += c.x; g.n++;
                    }
                }
                // where the track links run sideways, if the game says
                var beltX = new Dictionary<bool, float>();
                foreach (var ti in Drive.Tracks)
                {
                    try
                    {
                        var bp = ti.TA?.Belt?.beltParent;
                        if (bp == null) continue;
                        float x = root.InverseTransformPoint(bp.position).x;
                        if (Math.Abs(x) > 0.2f) beltX[x < 0f] = x;
                    }
                    catch { }
                }
                if (gear.Count == 0) { _why = "no wheel data found on this tank"; ModLog.Warn("Screws: " + _why); _built = true; return; }

                var mat = MakeMaterial(root);
                foreach (var kv in gear)
                {
                    var g = kv.Value; bool left = kv.Key;
                    float height = g.y1 - g.y0, length = g.z1 - g.z0;
                    float d = Plugin.DiameterMetres.Value > 0.05f ? Plugin.DiameterMetres.Value : height * Mathf.Max(0.1f, Plugin.DiameterScale.Value);
                    d = Mathf.Clamp(d, 0.2f, 5f);
                    float l = Plugin.LengthMetres.Value > 0.05f ? Plugin.LengthMetres.Value : length * Mathf.Max(0.1f, Plugin.LengthScale.Value);
                    l = Mathf.Clamp(l, d * 1.5f, 20f);
                    float x = beltX.TryGetValue(left, out var bx) ? bx : g.xs / Math.Max(1, g.n);
                    x += (left ? -1f : 1f) * Plugin.SideOffset.Value;
                    var centre = new Vector3 { x = x, y = (g.y0 + g.y1) * 0.5f + Plugin.HeightOffset.Value, z = (g.z0 + g.z1) * 0.5f };
                    var s = new Side { Name = left ? "left" : "right", Left = left, Diameter = d, Length = l, Pitch = d * Mathf.Clamp(Plugin.PitchToDiameter.Value, 0.2f, 3f), Centre = centre, Wheels = g.n };
                    s.Mesh = BuildMesh(s.Diameter * 0.5f, s.Length, s.Pitch, Mathf.Clamp(Plugin.CoreToDiameter.Value, 0.2f, 0.95f), left ? 1f : -1f);
                    s.Go = new GameObject("ScrewDrive screw " + s.Name);
                    s.Go.transform.SetParent(root, false);
                    s.Go.transform.localPosition = centre;
                    s.Go.transform.localRotation = Quaternion.identity;
                    try { s.Go.layer = root.gameObject.layer; } catch { }
                    s.Spin = new GameObject("spin");
                    s.Spin.transform.SetParent(s.Go.transform, false);
                    try { s.Spin.layer = root.gameObject.layer; } catch { }
                    var mf = s.Spin.AddComponent<MeshFilter>(); mf.sharedMesh = s.Mesh;
                    var mr = s.Spin.AddComponent<MeshRenderer>();
                    if (mat != null) mr.sharedMaterial = mat;
                    try { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows = true; } catch { }
                    Colour(mr);
                    s.Go.SetActive(false);
                    _sides.Add(s);
                    ModLog.Info($"Screw {s.Name}: diameter {d:0.00} m, length {l:0.00} m, pitch {s.Pitch:0.00} m, centre {centre.x:0.00} / {centre.y:0.00} / {centre.z:0.00} (from {g.n} wheel points, running gear {height:0.00} m high, {length:0.00} m long{(beltX.ContainsKey(left) ? ", track line from the belt" : "")})");
                }
                _built = true; _why = "";
            }
            catch (Exception e) { _failed = true; _built = true; _why = e.Message; ModLog.Warn("Screws could not be drawn (the drive still works): " + e); }
        }

        static void Colour(MeshRenderer mr)
        {
            var hex = (Plugin.ScrewColour.Value ?? "").Trim().TrimStart('#');
            if (hex.Length != 6) return;
            try
            {
                float R = int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber) / 255f, G = int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber) / 255f, B = int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber) / 255f;
                var c = new Color { r = R, g = G, b = B, a = 1f };
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c);
                mr.SetPropertyBlock(mpb);
            }
            catch (Exception e) { ModLog.Warn("screw colour: " + e.Message); }
        }

        // the game's own lit shader, or failing that the material of a part of your tank
        static Material MakeMaterial(Transform root)
        {
            Material m = null;
            try { m = LitMaterial(); if (m != null) { _material = "HDRP/Lit"; return m; } } catch (Exception e) { ModLog.Warn("screw material (shader): " + e.Message); }
            try
            {
                var rs = root.GetComponentsInChildren<Renderer>(true);
                if (rs != null) foreach (var r in rs) { if (r == null) continue; var sm = r.sharedMaterial; if (sm != null) { _material = "from your tank (" + sm.name + ")"; return sm; } }
            }
            catch (Exception e) { ModLog.Warn("screw material (tank): " + e.Message); }
            _material = "none found";
            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static Material LitMaterial()
        {
            var sh = Shader.Find("HDRP/Lit");
            if (sh == null) return null;
            var m = new Material(sh); m.name = "ScrewDrive screw";
            try { m.SetFloat("_Metallic", 0.55f); m.SetFloat("_Smoothness", 0.35f); } catch { }
            return m;
        }

        // =====================================================================  the mesh
        // own vector maths for building (no game calls per vertex)
        struct V { public float x, y, z; public V(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
            public static V operator -(V a, V b) => new V(a.x - b.x, a.y - b.y, a.z - b.z);
            public static V operator -(V a) => new V(-a.x, -a.y, -a.z);
            public static float Dot(V a, V b) => a.x * b.x + a.y * b.y + a.z * b.z;
            public static V Cross(V a, V b) => new V(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
            public V N { get { float m = (float)Math.Sqrt(x * x + y * y + z * z); return m > 1e-9f ? new V(x / m, y / m, z / m) : new V(0, 0, 1); } } }

        class MeshData
        {
            public readonly List<V> Pos = new List<V>(), Nrm = new List<V>(); public readonly List<int> Idx = new List<int>();
            /// <summary>A quad a-b-c-d (in order around it); the triangles face the way of <paramref name="face"/>.</summary>
            public void Quad(V a, V b, V c, V d, V na, V nb, V nc, V nd, V face)
            {
                int i = Pos.Count;
                Pos.Add(a); Pos.Add(b); Pos.Add(c); Pos.Add(d); Nrm.Add(na); Nrm.Add(nb); Nrm.Add(nc); Nrm.Add(nd);
                bool same = V.Dot(V.Cross(b - a, c - a), face) > 0f;
                if (same) { Idx.Add(i); Idx.Add(i + 1); Idx.Add(i + 2); Idx.Add(i); Idx.Add(i + 2); Idx.Add(i + 3); }
                else { Idx.Add(i); Idx.Add(i + 2); Idx.Add(i + 1); Idx.Add(i); Idx.Add(i + 3); Idx.Add(i + 2); }
            }
            public void Tri(V a, V b, V c, V na, V nb, V nc, V face)
            {
                int i = Pos.Count;
                Pos.Add(a); Pos.Add(b); Pos.Add(c); Nrm.Add(na); Nrm.Add(nb); Nrm.Add(nc);
                if (V.Dot(V.Cross(b - a, c - a), face) > 0f) { Idx.Add(i); Idx.Add(i + 1); Idx.Add(i + 2); } else { Idx.Add(i); Idx.Add(i + 2); Idx.Add(i + 1); }
            }
        }

        /// <summary>A screw along +z, centred on 0: a drum with cone ends and a helical blade. hand +1 = right-hand, -1 = left-hand.</summary>
        static Mesh BuildMesh(float R, float L, float pitch, float coreShare, float hand)
        {
            var md = BuildData(R, L, pitch, coreShare, hand);
            var pos = new Vector3[md.Pos.Count]; var nrm = new Vector3[md.Nrm.Count];
            for (int i = 0; i < pos.Length; i++) { var p = md.Pos[i]; pos[i] = new Vector3 { x = p.x, y = p.y, z = p.z }; var n = md.Nrm[i]; nrm[i] = new Vector3 { x = n.x, y = n.y, z = n.z }; }
            var mesh = new Mesh();
            mesh.name = "ScrewDrive screw";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = pos;
            mesh.normals = nrm;
            mesh.SetIndices(md.Idx.ToArray(), MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static MeshData BuildData(float R, float L, float pitch, float coreShare, float hand)
        {
            var md = new MeshData();
            const int seg = 24;
            float r0 = R * coreShare;
            float lc = Math.Min(R * 1.1f, L * 0.25f);           // cone length at each end
            float zA = -L * 0.5f + lc, zB = L * 0.5f - lc;      // drum
            float tip = r0 * 0.15f;
            float twoPi = (float)(Math.PI * 2.0);
            V Ring(float r, float a, float z) => new V(r * (float)Math.Cos(a), r * (float)Math.Sin(a), z);

            // drum
            for (int k = 0; k < seg; k++)
            {
                float a0 = twoPi * k / seg, a1 = twoPi * (k + 1) / seg, am = (a0 + a1) * 0.5f;
                V n0 = Ring(1f, a0, 0f), n1 = Ring(1f, a1, 0f);
                md.Quad(Ring(r0, a0, zA), Ring(r0, a1, zA), Ring(r0, a1, zB), Ring(r0, a0, zB), n0, n1, n1, n0, Ring(1f, am, 0f));
            }
            // cones and their blunt tips
            for (int end = 0; end < 2; end++)
            {
                float zBase = end == 0 ? zA : zB, zTip = end == 0 ? -L * 0.5f : L * 0.5f, dir = end == 0 ? -1f : 1f;
                float slope = (r0 - tip) / Math.Max(0.01f, lc);
                for (int k = 0; k < seg; k++)
                {
                    float a0 = twoPi * k / seg, a1 = twoPi * (k + 1) / seg, am = (a0 + a1) * 0.5f;
                    V n0 = new V((float)Math.Cos(a0), (float)Math.Sin(a0), dir * slope).N, n1 = new V((float)Math.Cos(a1), (float)Math.Sin(a1), dir * slope).N;
                    V nm = new V((float)Math.Cos(am), (float)Math.Sin(am), dir * slope).N;
                    md.Quad(Ring(r0, a0, zBase), Ring(r0, a1, zBase), Ring(tip, a1, zTip), Ring(tip, a0, zTip), n0, n1, n1, n0, nm);
                    V nc = new V(0, 0, dir);
                    md.Tri(new V(0, 0, zTip), Ring(tip, a0, zTip), Ring(tip, a1, zTip), nc, nc, nc, nc);
                }
            }
            // blade: a helicoid from the drum to the outside, with thickness, over the drum's length
            float t = Math.Max(0.02f, R * 0.12f), q = hand * pitch / twoPi;   // q: dz per radian
            float span = zB - zA;
            int steps = Math.Max(8, (int)Math.Ceiling(span / pitch * 40f));
            for (int i = 0; i < steps; i++)
            {
                float z0 = zA + span * i / steps, z1 = zA + span * (i + 1) / steps;
                float a0 = (z0 - zA) / q, a1 = (z1 - zA) / q;
                // surface normal of the helicoid at angle a: cross(d/da, d/dr), pointed toward -z for the front face
                V Nf(float a) { var dA = new V(-(float)Math.Sin(a), (float)Math.Cos(a), q / R); var dR = new V((float)Math.Cos(a), (float)Math.Sin(a), 0f); var n = V.Cross(dA, dR).N; return n.z > 0f ? -n : n; }
                V f0 = Nf(a0), f1 = Nf(a1);
                float zf0 = z0 - t * 0.5f, zf1 = z1 - t * 0.5f, zb0 = z0 + t * 0.5f, zb1 = z1 + t * 0.5f;
                // front and back faces
                md.Quad(Ring(r0, a0, zf0), Ring(R, a0, zf0), Ring(R, a1, zf1), Ring(r0, a1, zf1), f0, f0, f1, f1, f0);
                md.Quad(Ring(r0, a0, zb0), Ring(R, a0, zb0), Ring(R, a1, zb1), Ring(r0, a1, zb1), -f0, -f0, -f1, -f1, -f0);
                // outer rim
                V o0 = Ring(1f, a0, 0f), o1 = Ring(1f, a1, 0f);
                md.Quad(Ring(R, a0, zf0), Ring(R, a1, zf1), Ring(R, a1, zb1), Ring(R, a0, zb0), o0, o1, o1, o0, Ring(1f, (a0 + a1) * 0.5f, 0f));
            }
            return md;
        }

        public static string Describe()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Screws: {(Plugin.ShowScrews.Value ? (_built ? (_failed ? "failed: " + _why : _sides.Count == 0 ? "none (" + _why + ")" : $"{_sides.Count} drawn, material {_material}") : "not built yet") : "off in settings")}, shown {_shown}");
            foreach (var s in _sides)
                sb.AppendLine($"  {s.Name}: diameter {s.Diameter:0.00} m, length {s.Length:0.00} m, pitch {s.Pitch:0.00} m, centre {s.Centre.x:0.00} / {s.Centre.y:0.00} / {s.Centre.z:0.00}, from {s.Wheels} wheel points, angle {s.Angle:0}");
            sb.AppendLine($"Running gear hidden: {(Plugin.HideTracks.Value ? $"{_collectLog}; {_hiddenRenderers.Count} renderers held hidden, {_hiddenBelts.Count} belts, switched back on by the game and hidden again {_rehidden} times, {_links} links picked up later" : "off in settings")}");
            return sb.ToString();
        }
    }
}
