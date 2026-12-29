using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace NeonInfernoHighFPS
{
    /// Right before each picture is drawn, objects that the game moves only on its 60 Hz ticks are put at the in-between place;
    /// right after drawing they go back exactly where the game left them. Game code and physics never see the difference.
    /// Objects that already move on every frame (Unity's own rigidbody interpolation, Update-driven ones, the camera) are left alone.
    internal static class Smooth
    {
        private sealed class E
        {
            public Transform T, Parent;
            public Vector3 P0, P1, S0, S1;
            public Quaternion R0, R1;
            public float LastStep;
            public bool Moving, Live, Checked, NoTickMove, Seen, Applied, IsCam, Held;
            public int Clean;
        }

        private sealed class L
        {
            public ParallaxLayer Layer;
            public Transform T;
            public float X0, X1, Y0, Y1, StepX;
            public bool Seen, Live, Applied, ParentsApplied;
            public Vector3 Pos;
        }

        private static readonly Dictionary<int, E> map = new Dictionary<int, E>();
        private static readonly List<E> list = new List<E>();
        private static readonly List<L> layers = new List<L>();
        private static readonly HashSet<int> layerIds = new HashSet<int>();
        private static readonly HashSet<int> known = new HashSet<int>();
        private static readonly List<E> moving = new List<E>();
        private static CopyParentTexScroll[] copies = Array.Empty<CopyParentTexScroll>();
        private static float lastFixed = -1f;
        private static int ticks = 1, scan, fails;
        private static float slow; // smoothed real frame time
        private static readonly bool Verbose = Environment.GetEnvironmentVariable("NIHF_VERBOSE") == "1";
        private static readonly HashSet<string> held = new HashSet<string>();
        internal static int Shown, LayersShown;

        // ---- hooking into Unity's frame ----
        private struct ApplyStep { }
        private struct RestoreStep { }

        public static void Install()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(PostLateUpdate)) continue;
                var subs = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList);
                if (subs.Exists(s => s.type == typeof(ApplyStep))) return;
                subs.Insert(0, new PlayerLoopSystem { type = typeof(ApplyStep), updateDelegate = Apply });
                int f = subs.FindIndex(s => s.type == typeof(PostLateUpdate.FinishFrameRendering));
                if (f < 0) { Plugin.Log.LogError("FinishFrameRendering not found: smooth motion is off"); return; }
                subs.Insert(f + 1, new PlayerLoopSystem { type = typeof(RestoreStep), updateDelegate = Restore });
                loop.subSystemList[i].subSystemList = subs.ToArray();
                PlayerLoop.SetPlayerLoop(loop);
                return;
            }
        }

        public static void Reset()
        {
            Restore();
            map.Clear(); list.Clear(); layers.Clear(); layerIds.Clear(); known.Clear(); moving.Clear(); copies = Array.Empty<CopyParentTexScroll>();
            scan = 0;
        }

        private static void Fail(Exception e)
        {
            if (fails++ < 5) Plugin.Log.LogError(e);
            if (fails == 50) { Plugin.Log.LogError("Too many errors: smooth motion turned off for this session"); }
        }

        private static bool Wanted()
        {
            if (!Plugin.CfgSmooth.Value || fails >= 50) return false;
            // at 60 Hz and below there is nothing in between to show
            float dt = Time.deltaTime > 0f && Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            slow = slow == 0f ? dt : Mathf.Lerp(slow, Mathf.Min(dt, 0.1f), 0.05f);
            return slow < 1f / 63f;
        }

        // ---- finding things to show ----
        private static void Add(Transform t)
        {
            while (t != null)
            {
                int id = t.GetInstanceID();
                if (map.ContainsKey(id)) return;
                var e = new E { T = t };
                // these normally move by themselves between ticks already
                if (t.TryGetComponent<Rigidbody>(out var rb) && rb.interpolation != RigidbodyInterpolation.None) e.Live = true;
                if (t.TryGetComponent<Camera>(out _)) { e.IsCam = true; e.Live = true; }
                map[id] = e; list.Add(e);
                t = t.parent;
            }
        }

        private static void Discover()
        {
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (known.Add(r.GetInstanceID()) && !r.TryGetComponent<TrailParticle>(out _)) Add(r.transform);
            if (scan++ % 6 != 0) return;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (known.Add(l.GetInstanceID())) Add(l.transform);
            foreach (var c in Camera.allCameras) if (known.Add(c.GetInstanceID())) Add(c.transform);
            foreach (var p in UnityEngine.Object.FindObjectsByType<ParallaxLayer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (layerIds.Add(p.GetInstanceID())) layers.Add(new L { Layer = p, T = p.transform });
            copies = UnityEngine.Object.FindObjectsByType<CopyParentTexScroll>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        // ---- every frame ----
        private static bool Jump(float step, float before) => step > 1.5f || (step > 0.2f && step > 3f * before + 0.1f);

        private static void Tick()
        {
            Discover();
            moving.Clear();
            int dead = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e.T == null) { dead++; continue; }
                if (!e.T.gameObject.activeInHierarchy) { e.Seen = false; e.Moving = false; continue; }
                e.T.GetLocalPositionAndRotation(out var p, out var r);
                var s = e.T.localScale;
                var par = e.T.parent;
                if (!e.Seen || par != e.Parent)
                {
                    e.P0 = e.P1 = p; e.R0 = e.R1 = r; e.S0 = e.S1 = s; e.Parent = par; e.Seen = true; e.Moving = false; e.LastStep = 0f; e.Checked = e.NoTickMove = false;
                    continue;
                }
                // what did the last interval between ticks show about this object?
                if (e.Moving && e.Checked)
                {
                    if (e.NoTickMove) { e.Live = true; e.Clean = 0; }
                    else if (e.Live && ++e.Clean >= 2) { e.Live = false; e.Clean = 0; }
                }
                e.Checked = e.NoTickMove = false;
                e.P0 = e.P1; e.R0 = e.R1; e.S0 = e.S1; e.P1 = p; e.R1 = r; e.S1 = s;
                e.Moving = e.P0 != p || !Same(e.R0, r) || e.S0 != s;
                if (!e.Moving) { e.LastStep = 0f; continue; }
                float step = Mathf.Sqrt((p.x - e.P0.x) * (p.x - e.P0.x) + (p.y - e.P0.y) * (p.y - e.P0.y));
                if (Jump(step, e.LastStep)) e.P0 = p;
                e.LastStep = step;
                if (Quaternion.Dot(e.R0, r) is var d && Mathf.Abs(d) < 0.9848f) e.R0 = r;               // turned more than 20 degrees: a new pose, not a motion
                if (!Near(e.S0.x, s.x) || !Near(e.S0.y, s.y)) e.S0 = s;                                    // flipped or resized at once
                e.Held = !e.Live && HoldsBody(e);
                if (!e.Held && Verbose && !e.Live && e.T.TryGetComponent<Rigidbody>(out var vb) && vb.interpolation != 0 && held.Add("+" + e.T.name)) Plugin.Log.LogInfo("moved body " + e.T.name);
                if (e.Held && Verbose && held.Add(e.T.root.name + "/" + e.T.name)) Plugin.Log.LogInfo("held " + e.T.root.name + "/" + e.T.name + " self=" + e.T.TryGetComponent<Rigidbody>(out _));
                moving.Add(e);
            }
            if (dead > 64 || dead * 2 > list.Count) { list.RemoveAll(e => e.T == null); map.Clear(); foreach (var e in list) map[e.T.GetInstanceID()] = e; }
            layers.RemoveAll(l => l.Layer == null);
            foreach (var l in layers)
            {
                float x = l.Layer.XOffset, y = l.Layer.YOffset;
                if (!l.Seen) { l.X0 = x; l.Y0 = y; } else { l.X0 = l.X1; l.Y0 = l.Y1; }
                l.X1 = x; l.Y1 = y; l.Live = false;
                float step = Mathf.Max(Mathf.Abs(x - l.X0), Mathf.Abs(y - l.Y0));
                if (l.Seen && Jump(step, l.StepX)) { l.X0 = x; l.Y0 = y; }
                l.StepX = step; l.Seen = true;
            }
        }

        /// Unity interpolates some bodies itself. While it does, their picture and their real place differ, and touching the
        /// transform (or a parent's) would move the body for real. When both agree (the game placed it by hand) it is safe.
        private static readonly List<Rigidbody> bodies = new List<Rigidbody>();
        private static bool HoldsBody(E e)
        {
            e.T.GetComponentsInChildren(false, bodies);
            for (int i = 0; i < bodies.Count; i++)
            {
                var rb = bodies[i];
                if (rb.interpolation == RigidbodyInterpolation.None) continue;
                rb.transform.GetPositionAndRotation(out var p, out var r);
                if ((rb.position - p).sqrMagnitude > 1e-11f || Mathf.Abs(Quaternion.Dot(rb.rotation, r)) < 0.999999f) return true;
            }
            return false;
        }

        private static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
        private static bool Near(float a, float b) => a == b || (a * b > 0f && Mathf.Abs(a - b) <= 0.25f * Mathf.Abs(b));

        private static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        private static double worst; private static int frames;
        private static void Apply()
        {
            if (!Verbose) { ApplyNow(); return; }
            double t = watch.Elapsed.TotalMilliseconds; watch.Start(); ApplyNow(); watch.Stop();
            if (frames > 60) worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds - t);
            if (++frames == 1500) { Plugin.Log.LogInfo("cost ms avg=" + (watch.Elapsed.TotalMilliseconds / frames).ToString("F3") + " worst=" + worst.ToString("F2") + " tracked=" + list.Count + " layers=" + layers.Count + " shown=" + Shown); frames = 0; watch.Reset(); worst = 0; }
        }

        private static void ApplyNow()
        {
            Shown = 0; LayersShown = 0;
            try
            {
                if (!Wanted()) { if (list.Count > 0) Reset(); return; }
                float ft = Time.fixedTime, fd = Time.fixedDeltaTime;
                bool tick = ft != lastFixed;
                if (tick)
                {
                    ticks = lastFixed < 0f || fd <= 0f ? 1 : Mathf.Clamp(Mathf.RoundToInt((ft - lastFixed) / fd), 1, 20);
                    lastFixed = ft;
                    Tick();
                }
                else
                {
                    for (int i = 0; i < moving.Count; i++)
                    {
                        var e = moving[i];
                        if (e.T == null) continue;
                        e.T.GetLocalPositionAndRotation(out var p, out var r);
                        e.Checked = true;
                        if (p != e.P1 || !Same(r, e.R1) || e.T.localScale != e.S1) { e.NoTickMove = true; if (!e.Live) { e.Live = true; e.Clean = 0; } }
                    }
                    foreach (var l in layers) if (l.Seen && l.Layer != null && (l.Layer.XOffset != l.X1 || l.Layer.YOffset != l.Y1)) l.Live = true;
                }
                if (fd <= 0f) return;
                float a = Mathf.Clamp01((Time.time - ft) / fd);
                float u = 1f - (1f - a) / ticks;
                if (u < 1f) Poses(u);
                Layers(u);
            }
            catch (Exception ex) { Fail(ex); }
        }

        private static void Poses(float u)
        {
            // the camera stays on the game's pixel grid; what travels with it gets the same rounding, so nothing shivers
            Vector3 camStep = Vector3.zero, camFix = Vector3.zero; bool cam = false;
            for (int i = 0; i < moving.Count; i++)
            {
                var e = moving[i];
                if (!e.IsCam || e.Live || e.T == null || e.Parent != null) continue;
                var p = Vector3.LerpUnclamped(e.P0, e.P1, u);
                var q = new Vector3(Mathf.Round(p.x * 60f) / 60f, Mathf.Round(p.y * 60f) / 60f, p.z);
                if (Camera.main != null && Camera.main.transform == e.T || !cam) { camStep = e.P1 - e.P0; camFix = q - p; cam = true; }
            }
            for (int i = 0; i < moving.Count; i++)
            {
                var e = moving[i];
                if (e.Live || e.Held || e.T == null) continue;
                var p = Vector3.LerpUnclamped(e.P0, e.P1, u);
                if (cam && e.Parent == null)
                {
                    var d = e.P1 - e.P0 - camStep;
                    if (Mathf.Abs(d.x) < 1f / 60f && camStep.x != 0f) p.x += camFix.x;
                    if (Mathf.Abs(d.y) < 1f / 60f && camStep.y != 0f) p.y += camFix.y;
                }
                e.Applied = true;
                e.T.SetLocalPositionAndRotation(p, Same(e.R0, e.R1) ? e.R1 : Quaternion.SlerpUnclamped(e.R0, e.R1, u));
                if (e.S0 != e.S1) e.T.localScale = Vector3.LerpUnclamped(e.S0, e.S1, u);
                Shown++;
            }
        }

        /// Background layers are placed from the camera by the game's own formula: run it again for the camera that is being drawn.
        private static void Layers(float u)
        {
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                if (l.Layer == null || !l.Seen || l.Layer.cam == null || !l.Layer.isActiveAndEnabled) continue;
                l.Pos = l.T.localPosition; l.Applied = true;
                float x = l.Layer.XOffset, y = l.Layer.YOffset;
                if (!l.Live && u < 1f) { l.Layer.XOffset = Mathf.LerpUnclamped(l.X0, l.X1, u); l.Layer.YOffset = Mathf.LerpUnclamped(l.Y0, l.Y1, u); }
                try { l.Layer.Logic(); }
                finally { l.Layer.XOffset = x; l.Layer.YOffset = y; }
                LayersShown++;
            }
            for (int i = 0; i < copies.Length; i++) if (copies[i] != null && copies[i].isActiveAndEnabled) copies[i].LateUpdate();
        }

        private static void Restore()
        {
            if (Verbose) watch.Start();
            try
            {
                for (int i = 0; i < layers.Count; i++)
                {
                    var l = layers[i];
                    if (!l.Applied) continue;
                    l.Applied = false;
                    if (l.T != null && l.T.localPosition != l.Pos) l.T.localPosition = l.Pos;
                }
                for (int i = 0; i < moving.Count; i++)
                {
                    var e = moving[i];
                    if (!e.Applied) continue;
                    e.Applied = false;
                    if (e.T == null) continue;
                    e.T.SetLocalPositionAndRotation(e.P1, e.R1);
                    if (e.S0 != e.S1) e.T.localScale = e.S1;
                }
            }
            catch (Exception ex) { Fail(ex); }
            if (Verbose) watch.Stop();
        }
    }
}
