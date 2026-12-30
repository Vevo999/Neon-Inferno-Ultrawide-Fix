using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NeonInfernoUltrawide
{
    [BepInPlugin("community.neoninferno.ultrawide", "Neon Inferno Ultrawide", "1.4.1")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> CfgEnabled;
        internal static ConfigEntry<string> CfgAspect;
        internal static ConfigEntry<bool> CfgHudEdges;
        internal static ConfigEntry<KeyCode> CfgToggle;

        private void Awake()
        {
            Log = Logger;
            Backdrops.Verbose = Environment.GetEnvironmentVariable("NIUW_VERBOSE") == "1";
            gameObject.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(gameObject);
            CfgEnabled = Config.Bind("Ultrawide", "Enabled", true, "Liga/desliga o suporte ultrawide. / Turns ultrawide support on or off.");
            CfgAspect = Config.Bind("Ultrawide", "AspectRatio", "auto", "auto = usa a proporcao da tela. Ou force uma: 21:9, 32:9, 2.37 ... / auto = use the screen's ratio, or force one.");
            CfgHudEdges = Config.Bind("Ultrawide", "HudAtScreenEdges", true, "true = HUD nos cantos da tela; false = HUD na area central 16:9. / true = HUD at the screen edges; false = HUD inside the central 16:9 area.");
            CfgToggle = Config.Bind("Ultrawide", "ToggleKey", KeyCode.F10, "Tecla que liga/desliga o ultrawide durante o jogo. / Key that toggles ultrawide in game.");
            var h = new Harmony("community.neoninferno.ultrawide");
            foreach (var t in new[] { typeof(PatchScaling), typeof(PatchObjectUtil), typeof(PatchMisc) })
            {
                try { h.PatchAll(t); }
                catch (Exception e) { Log.LogError("Patch " + t.Name + ": " + e); }
            }
            Sites.Apply();
            try { SideArt.Load(); } catch (Exception e) { Log.LogError(e); }
            RenderPipelineManager.beginContextRendering += (c, l) => { try { View.Begin(); } catch (Exception e) { View.Fail(e); } };
            RenderPipelineManager.endContextRendering += (c, l) => { try { View.End(); } catch (Exception e) { View.Fail(e); } };
            SceneManager.sceneLoaded += (s, m) => View.SceneLoaded(s);
            Log.LogInfo("Neon Inferno Ultrawide 1.4.1 carregado / loaded");
        }

        private static bool alone;
        /// Two ultrawide mods at once fight over the camera and the levels stop. Take the other one's changes to the game's code back.
        private static void Others()
        {
            alone = true;
            foreach (var p in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
            {
                string n = p.Metadata.Name.ToLowerInvariant().Replace("-", "").Replace(" ", "");
                if (p.Metadata.GUID == "community.neoninferno.ultrawide" || !n.Contains("ultrawide") || p.Instance == null) continue;
                other = p.Metadata.Name + " " + p.Metadata.Version;
                var asm = p.Instance.GetType().Assembly; var h = new Harmony("community.neoninferno.ultrawide.others"); int k = 0;
                foreach (var m in new List<System.Reflection.MethodBase>(Harmony.GetAllPatchedMethods()))
                {
                    var i = Harmony.GetPatchInfo(m); if (i == null) continue;
                    foreach (var l in new[] { i.Prefixes, i.Postfixes, i.Transpilers, i.Finalizers })
                        foreach (var q in l) if (q.PatchMethod?.DeclaringType?.Assembly == asm) { h.Unpatch(m, q.PatchMethod); k++; }
                }
                p.Instance.enabled = false; until = Time.realtimeSinceStartup + 25f;
                Log.LogWarning("Outro mod de ultrawide encontrado e desligado; apague-o de BepInEx/plugins. / Another ultrawide mod found and turned off, please delete it: " + other + " (" + k + " patches)");
            }
        }
        private static string other; private static float until;
        private static Texture2D notice;
        /// a picture, so that it does not depend on the fonts of the PC
        private void OnGUI()
        {
            if (other == null || Time.realtimeSinceStartup > until || Event.current.type != EventType.Repaint) return;
            if (notice == null)
                using (var r = typeof(Plugin).Assembly.GetManifestResourceStream("aviso/dois-mods.png"))
                {
                    if (r == null) { other = null; return; }
                    var m = new System.IO.MemoryStream(); r.CopyTo(m);
                    notice = new Texture2D(2, 2); ImageConversion.LoadImage(notice, m.ToArray(), true); DontDestroyOnLoad(notice);
                }
            float w = Mathf.Min(Screen.width * 0.9f, Screen.height * 1.2f), h = w * notice.height / notice.width;
            GUI.depth = -1000; GUI.DrawTexture(new Rect((Screen.width - w) / 2f, h * 0.3f, w, h), notice);
        }

        private void Update()
        {
            if (!alone) try { Others(); } catch (Exception e) { alone = true; Log.LogError(e); }
            if (CfgToggle.Value != KeyCode.None && UnityInput.Current.GetKeyDown(CfgToggle.Value)) CfgEnabled.Value = !CfgEnabled.Value;
            View.Tick();
            SideFill.Tick();
        }
    }

    /// The game's own camera transform stays exactly where the original game puts it, so every level
    /// trigger keeps firing as designed. Only the lens is widened (off-centre when near a level edge).
    internal static class View
    {
        public const float BaseHalf = 212f / 60f;
        public const int BaseWidth = 424;

        /// current render width in game pixels (424 = original)
        public static int Width = BaseWidth;
        /// width that would fill the whole screen; when the scene has less art than that, SideFill covers the rest
        public static int Full = BaseWidth;

        /// How far each place was really drawn. Levels are drawn far to the sides and use the whole screen;
        /// menus, story pictures and one-screen rooms exist only in 16:9; SideArt continues the pictures, the rooms keep their original frame.
        private static int Drawn(string n)
        {
            switch (n)
            {
                case "S3_BossArena": case "S4_CMFogStage": case "S5_PSFloodRoom": case "S6_PoliceEscape": case "S6_PECheckpoint": case "S6_CTAscension": return SideArt.MaxWidth;
                case "S5_PSBossRoom": return 574;
                case "S3_BossTransition": return 636;
                case "S6_FinalBoss": return 640;
                case "S4_BossArena": return 664;
                case "S2_HPRooftop": return 750;
                case "Tutorial": case "Credits": return 1704;
            }
            bool level = n.Length > 3 && n[0] == 'S' && char.IsDigit(n[1]) && n[2] == '_' && !n.Contains("Cutscene") && !n.Contains("Route") && !n.Contains("IntroShot") && !n.Contains("Results");
            if (SideArt.Has(n)) return SideArt.MaxWidth;
            return level ? 1704 : BaseWidth;
        }

        public static bool Wide => Width > BaseWidth;
        /// half width of the visible area, world units
        public static float Half => Width / 120f;
        /// extra world units on each side
        public static float Extra => Half - BaseHalf;
        /// lens offset from the logical camera
        public static float Shift;

        private static readonly Dictionary<RenderTexture, Vector2Int> Targets = new Dictionary<RenderTexture, Vector2Int>();
        private static bool hasArt; private static float artMin, artMax; private static bool snap = true;
        private static int fails;

        public static void Fail(Exception e) { if (fails++ < 5) Plugin.Log.LogError(e); }

        public static float Aspect()
        {
            string s = (Plugin.CfgAspect.Value ?? "auto").Trim();
            var p = s.Split(':', '/');
            if (p.Length == 2 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var a) && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var b) && b > 0)
            {
                // nomes comerciais: 21:9 e' na verdade 64:27
                return a / b;
            }
            if (p.Length == 1 && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var r) && r > 1f) return r;
            return Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
        }

        private static int WantedWidth()
        {
            if (!Plugin.CfgEnabled.Value) return BaseWidth;
            float a = Aspect();
            if (a < 1.80f) return BaseWidth;               // 16:9, 16:10, 4:3: jogo original
            int w = Mathf.CeilToInt(240f * a - 0.01f);
            w += w & 1;
            return Mathf.Clamp(w, BaseWidth, 1704);
        }

        public static void SceneLoaded(Scene s) { hasArt = false; seenMin = float.MaxValue; seenMax = float.MinValue; snap = true; Shift = 0f; Overlay.Clear(); Backdrops.Clear(); SideArt.Clear(); Rooms.Clear(); PatchMisc.Forget(); }

        public static void Tick()
        {
            Full = WantedWidth();
            int w = Mathf.Min(Full, Drawn(SceneManager.GetActiveScene().name));
            if (w != Width) { Width = w; snap = true; Overlay.Clear(); Backdrops.Clear(); SideArt.Clear(); Rooms.Clear(); Plugin.Log.LogInfo("Largura / width: " + w + "x240 (" + Screen.width + "x" + Screen.height + ")"); }
        }

        private static Camera GameCam()
        {
            var c = Assets.Scripts.ObjectUtil.CachedCamera;
            if (c != null && c.isActiveAndEnabled) return c;
            var go = GameObject.FindWithTag("GameCamera");
            return go != null ? go.GetComponent<Camera>() : null;
        }

        private static void Resize(RenderTexture rt)
        {
            if (rt == null) return;
            if (!Targets.TryGetValue(rt, out var o))
            {
                o = new Vector2Int(rt.width, rt.height);
                // another ultrawide mod got here first and widened the game's own target: it is still that target, and its lens has to be ours,
                // or the camera itself becomes wide, stops short of the places where the levels wait for it and the game never goes on
                if (o.y == 240 && o.x > BaseWidth) o.x = BaseWidth;
                // only full-screen targets with the game's 424x240 shape
                if (Mathf.Abs((float)o.x / o.y - 424f / 240f) > 0.01f) o = Vector2Int.zero;
                Targets[rt] = o;
            }
            if (o.x == 0) return;
            int want = Mathf.RoundToInt(o.x * (Width / (float)BaseWidth));
            if (rt.width != want) { rt.Release(); rt.width = want; rt.Create(); }
        }

        private static readonly Dictionary<Camera, CameraClearFlags> Clear = new Dictionary<Camera, CameraClearFlags>();
        private static readonly List<Camera> cams = new List<Camera>();
        private static Camera[] buf = new Camera[8];

        public static void Begin()
        {
            var gc = GameCam();
            if (gc == null) return;
            if (buf.Length < Camera.allCamerasCount) buf = new Camera[Camera.allCamerasCount + 4];
            int n = Camera.GetAllCameras(buf);
            UpdateShift(gc);
            for (int i = 0; i < n; i++)
            {
                var c = buf[i];
                if (c.targetTexture == null || !c.orthographic) continue;
                Resize(c.targetTexture);
                if (!Targets.TryGetValue(c.targetTexture, out var o) || o.x == 0) continue;
                Lens(c);
            }
            Backdrops.Begin(gc);
            if (Wide) Meshes.Begin();
            Rooms.Begin();
            SideArt.Begin();
            Overlay.Begin(gc);
        }

        public static void End() { Overlay.End(); }

        private static void Black(Camera c)
        {
            if (c.clearFlags == CameraClearFlags.Skybox) { Clear[c] = c.clearFlags; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; }
        }

        private static void Lens(Camera c)
        {
            if (!Wide) { if (Mathf.Abs(c.aspect - BaseWidth / 240f) > 1e-3f) c.aspect = BaseWidth / 240f; if (cams.Remove(c)) c.ResetProjectionMatrix(); if (Full > BaseWidth) Black(c); else if (Clear.TryGetValue(c, out var f)) { c.clearFlags = f; Clear.Remove(c); } return; }
            if (!cams.Contains(c)) { cams.RemoveAll(x => x == null); cams.Add(c); }
            // the game's camera rig reads the aspect to keep the camera inside the level: keep it at the original value
            if (Mathf.Abs(c.aspect - BaseWidth / 240f) > 1e-4f) c.aspect = BaseWidth / 240f;
            // outside the art the original engine sky would show up: use plain black instead
            Black(c);
            float s = c.orthographicSize, z = s / 2f, hw = Half * z;
            c.projectionMatrix = Matrix4x4.Ortho(Shift - hw, Shift + hw, -s, s, c.nearClipPlane, c.farClipPlane);
        }

        private static float seenMin = float.MaxValue, seenMax = float.MinValue;  // art found before the camera limits of the scene were ready
        public static void AddArt(float a, float b) { if (!hasArt) { seenMin = Mathf.Min(seenMin, a); seenMax = Mathf.Max(seenMax, b); return; } if (a < artMin) artMin = a; if (b > artMax) artMax = b; }

        private static void UpdateShift(Camera gc)
        {
            if (!Wide || SideArt.Picture) { Shift = 0f; return; }
            float x = gc.transform.position.x, target = 0f;
            Bounds? b = CameraBounds();
            if (b.HasValue)
            {
                var v = b.Value;
                // everything that was ever inside the camera limits of this scene has level art in it
                if (!hasArt) { artMin = Mathf.Min(v.min.x, seenMin); artMax = Mathf.Max(v.max.x, seenMax); hasArt = true; }
                else { artMin = Mathf.Min(artMin, v.min.x); artMax = Mathf.Max(artMax, v.max.x); }
                target = Offset(x);
            }
            float d = Mathf.Abs(target - Shift);
            // the lens follows its target exactly in normal play; it only eases when the limits jump
            if (snap || d < 0.12f) Shift = target;
            else Shift = Mathf.MoveTowards(Shift, target, Mathf.Max(d * 4f, 1.5f) * Time.unscaledDeltaTime);
            Shift = Mathf.Round(Shift * 60f) / 60f;
            snap = false;
        }

        private static float Offset(float x)
        {
            float lo = artMin + Half, hi = artMax - Half;
            float want = lo <= hi ? Mathf.Clamp(x, lo, hi) : (artMin + artMax) * 0.5f;
            return Mathf.Clamp(want - x, -Extra, Extra);
        }

        /// the furthest x the player can ever bring into view on that side while the camera limits stay as they are now
        public static float LastView(float side)
        {
            var f = Assets.Scripts.ObjectUtil.GetCameraFollowPoint(); var b = CameraBounds(); float x = CamX;
            if (b.HasValue && f != null && f.Attached)
            {
                float end = side > 0f ? b.Value.max.x - BaseHalf : b.Value.min.x + BaseHalf;
                x = side > 0f ? Mathf.Max(x, end) : Mathf.Min(x, end);
            }
            return x + (Wide && hasArt ? Offset(x) : 0f) + side * (Wide ? Half : BaseHalf);
        }

        public static Bounds? CameraBounds()
        {
            var vc = Assets.Scripts.ObjectUtil.CachedVirtualCamera;
            if (vc == null) { vc = UnityEngine.Object.FindAnyObjectByType<Cinemachine.CinemachineVirtualCamera>(); if (vc == null) return null; Assets.Scripts.ObjectUtil.CachedVirtualCamera = vc; }
            var conf = Assets.Scripts.ObjectUtil.GetCameraConfiner();
            if (conf == null || conf.m_BoundingVolume == null) return null;
            return conf.m_BoundingVolume.bounds;
        }

        // ---- helpers called from patched game code ----
        private static float CamX => Assets.Scripts.ObjectUtil.GetCameraX();
        /// distance from the logical camera to the visible edge on that side
        public static float LeftReach() => Wide ? Half - Shift : BaseHalf;
        public static float RightReach() => Wide ? Half + Shift : BaseHalf;
        /// move an x that was meant to be just outside the 16:9 frame to just outside the wide one
        public static float Edge(float x)
        {
            if (!Wide || Rooms.Curtain) return x;
            float r = x - CamX;
            if (r > BaseHalf - 0.05f && r < 40f) return x + (RightReach() - BaseHalf);
            if (r < -(BaseHalf - 0.05f) && r > -40f) return x - (LeftReach() - BaseHalf);
            return x;
        }
        /// a place inside the 16:9 frame, measured from its middle, opened out to the same place in the wide frame
        public static float Spread(float k) => Wide ? k * Mathf.Min(LeftReach(), RightReach()) / BaseHalf : k;
        public static float SpreadX(float x) { float r = x - CamX; return Wide && Mathf.Abs(r) < 5f ? CamX + Spread(r) : x; }
        public static Vector3 EdgeV(Vector3 p) { p.x = Edge(p.x); return p; }
        /// symmetric distance used by "has it left the screen" checks
        public static float Far(float k) => Wide ? k + Extra + Mathf.Abs(Shift) : k;
        public static float CrossRight(float k) => Wide ? RightReach() - (BaseHalf - k) : k;
        public static float CrossLeft(float minus) => Wide ? -(LeftReach() - (BaseHalf - 3.3f)) : minus;
        // Player limits: same as the visible edge, except where a fixed arena has no floor under the extra area.
        private static float reachT = -1f, reachL, reachR; private static int reachScene;
        public static float PlayerLeft(float k, PlayerController p) { if (!Wide ) return k; Reach(p); return k + reachL - BaseHalf; }
        public static float PlayerRight(float k, PlayerController p) { if (!Wide ) return k; Reach(p); return k + reachR - BaseHalf; }
        private static void Reach(PlayerController p)
        {
            int sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (sc == reachScene && Time.fixedTime < reachT && reachT - Time.fixedTime < 0.2f) return;
            reachT = Time.fixedTime + 0.1f; reachScene = sc;
            reachL = Floor(p, -1f, LeftReach()); reachR = Floor(p, 1f, RightReach());
        }
        private static float Floor(PlayerController p, float dir, float reach)
        {
            if (reach <= BaseHalf) return reach;
            var b = CameraBounds();
            float x = CamX;
            if (b.HasValue && (dir > 0 ? b.Value.max.x - x : x - b.Value.min.x) > BaseHalf + 0.1f) return reach; // the camera still scrolls that way
            if (!HasFloor(p, x + dir * (BaseHalf - 0.5f))) return reach; // open pits are part of this place
            for (float d = BaseHalf - 0.25f; d < reach; d += 0.25f)
                if (!HasFloor(p, x + dir * d)) return Mathf.Max(BaseHalf, d - 0.1f, Mathf.Min(reach, dir * (p.transform.position.x - x) + 4f / 15f)); // never pull the player back when a moving floor leaves
            return reach;
        }
        private static bool HasFloor(PlayerController p, float x)
        {
            var pos = p.transform.position;
            float top = pos.y + 0.3f;
            return Physics.Raycast(new Vector3(x, top, pos.z), Vector3.down, 6f, 384, QueryTriggerInteraction.Ignore);
        }
        /// exits compare the player position with a door further ahead: only count what a 16:9 player could reach by then
        public static float LogicalX(float x) => Wide ? Mathf.Clamp(x, CamX - BaseHalf + 4f / 15f, CamX + BaseHalf - 4f / 15f) : x;
        public static float Left(float k) => k + LeftReach() - BaseHalf;
        public static float Right(float k) => k + RightReach() - BaseHalf;
    }
}
