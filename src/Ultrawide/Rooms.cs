using System.Collections.Generic;
using System.Text.RegularExpressions;
using Assets.Scripts;
using UnityEngine;

namespace NeonInfernoUltrawide
{
    /// One-screen rooms: the camera never moves and the place was built for 16:9 only. The building goes on to both sides
    /// with its own parts (wall bays, pillars, rails, hull, stage), one frame width further; what cannot simply go on
    /// (sky with the moon, curtains, coloured lights) is painted and hangs on its layer through SideArt.
    internal static class Rooms
    {
        private const float Step = 424f / 60f;
        private class Item { public Renderer src, l, r; public float step; public float only; public bool soft, port, right, shut; }
        private static readonly Dictionary<int, Item> items = new Dictionary<int, Item>();
        private static readonly HashSet<int> no = new HashSet<int>();
        private static readonly List<int> dead = new List<int>();
        private static float next; private static Regex parts; private static readonly Regex soft = new Regex(Soft);

        private static readonly Dictionary<string, string> Parts = new Dictionary<string, string>
        {
            ["S4_CMFogStage"] = @"^FogStage/(Midground|Midground/(AboveBGSprites|AdditiveGlow|Fog)|MidgroundSilhouette|AbovePlayer|AbovePlayer/Spotlights|Smoke_\w+|Background_LightBeams)$",
            ["S3_BossArena"] = @"^OperaBox/(Background|Foreground)$",
            ["S5_PSFloodRoom"] = @"^PSFloodRoom/(ScrollingStructure/Tiles/(Loop|Roof)Tile( \(\d\))?|UnderwaterMask|UnderwaterMask/Border|WaterSurface|WaterSurfaceFX)$",
            ["S6_CTAscension"] = @"^CTAscension/(ScrollingLayers|TopPart)/(?!.*NYPDWalkerMech)",
            ["S6_PoliceEscape"] = Flight, ["S6_PECheckpoint"] = Flight,
        };
        /// soft full-screen shading: one piece drawn wider, it has no drawing in it
        private const string Soft = @"/(FOGLAYER|BGFG_Vignette|AbovePlayer/Ambient|SkyGlow|TransitionOverlay|InnerManhattanGlow|OuterManhattanGlow|MoonGlowClipped|BottomHaze)$";
        private const string Flight = @"^(PoliceEscape|PECheckpoint)/(Helicopter$|Helicopter/(AbovePlayer|FloorPanels|WallPanels|LandingGear)|Cityscape/(InnerManhattan|InnerManhattan/(Lights|Neon)|Layer\d|Wall|Wall/LibertyPark)$|TransitionCloud$)";

        /// theatre: enemies still come out from behind the curtain
        public static bool Curtain;
        private static bool lift, ship;
        private static readonly List<Collider> walls = new List<Collider>();
        private static readonly List<Collider[]> floors = new List<Collider[]>();
        private static readonly HashSet<int> plats = new HashSet<int>();
        private static readonly List<SpriteRenderer> curtains = new List<SpriteRenderer>();
        private static float fadeL = 1f, fadeR = 1f;
        private static bool ground;

        public static bool Is(string scene) => scene == "S3_BossArena" || Parts.ContainsKey(scene);

        public static void Clear()
        {
            foreach (var i in items.Values) { if ((i.soft || i.port) && i.src != null) i.src.forceRenderingOff = false; if (i.l != null) Object.Destroy(i.l.gameObject); if (i.r != null) Object.Destroy(i.r.gameObject); }
            items.Clear(); no.Clear(); next = 0f;
            string n = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Curtain = n == "S3_BossArena"; lift = n == "S6_CTAscension"; ship = n == "S6_PoliceEscape"; bar = ship || n == "S6_PECheckpoint"; walls.Clear(); floors.Clear(); plats.Clear(); curtains.Clear(); edges.Clear(); cut.Clear(); middle.Clear(); fadeL = fadeR = 1f; scene = -1; ground = n == "S6_PoliceEscape" || n == "S6_PECheckpoint";
            parts = Parts.TryGetValue(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, out var p) ? new Regex(p) : null;
        }

        private static string Path(Transform t) => (t.parent != null ? Path(t.parent) + "/" : "") + t.name;

        /// true when this layer is continued here, so nobody else touches it
        public static bool Takes(Renderer s)
        {
            if (parts == null) return false;
            int id = s.GetInstanceID();
            if (items.ContainsKey(id)) return true;
            if (no.Contains(id)) return false;
            bool wide = false;
            if (s is SpriteRenderer && s.gameObject.name != "UW copy" && Path(s.transform) is string way && way.Contains("/Cityscape/Wall/Transition_"))
            {
                items[id] = new Item { src = s, port = true }; return true;
            }
            if (s.gameObject.name != "UW copy" && (s is SpriteRenderer || s is MeshRenderer || s is SpriteMask) && (parts.IsMatch(Path(s.transform)) || (wide = s is SpriteRenderer && soft.IsMatch(Path(s.transform)))))
            {
                if (wide) { items[id] = new Item { src = s, soft = true }; return true; }
                items[id] = new Item { src = s, right = Path(s.transform).Contains("/LibertyPark"), shut = Path(s.transform).EndsWith("TopPart/Tunnel/Door"), step = Mathf.Max(Step, s is SpriteRenderer r && r.sprite != null && s.bounds.size.x < 10f ? s.bounds.size.x : 0f) };
                return true;
            }
            no.Add(id); return false;
        }

        public static void Begin()
        {
            if (parts == null) return;
            Walls();
            if (!View.Wide) { if (Curtain) foreach (var s in curtains) if (s != null) { s.color = Color.white; foreach (var q in s.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "UW edge") q.enabled = false; } return; }
            if (lift) Lift();
            if (Curtain) Curtains();
            if (Time.unscaledTime >= next)
            {
                next = Time.unscaledTime + 0.4f;
                if (ground)
                    foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
                        if (b.name == "LibertyIslandCollider")      // the lawn goes on to the right, and so does its ground
                        {
                            float add = 240f / 60f / Mathf.Abs(b.transform.lossyScale.x);
                            b.size += new Vector3(add, 0f, 0f); b.center += new Vector3(add * 0.5f, 0f, 0f); ground = false;
                        }
                foreach (var s in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Takes(s);
            }
            foreach (var kv in items)
            {
                var it = kv.Value;
                if (it.src == null) { if (it.l != null) Object.Destroy(it.l.gameObject); if (it.r != null) Object.Destroy(it.r.gameObject); dead.Add(kv.Key); continue; }
                if (!it.src.gameObject.activeInHierarchy) continue;
                if (it.port)
                {
                    // the harbour waits right beside the 16:9 frame: keep it outside the wide one until the city wall starts to leave
                    var wall = it.src.transform; while (wall.name != "Wall") wall = wall.parent;
                    float late = (View.RightReach() - View.BaseHalf + 0.1f) * Mathf.Clamp01(1f + wall.localPosition.x / Step);
                    Sync(ref it.l, it.src, late, false); if (it.l != null) it.src.forceRenderingOff = true;
                    continue;
                }
                if (it.only != 0f) { Sync(ref it.l, it.src, it.only, it.src is SpriteRenderer z && z.sprite != null && z.sprite.rect.width > 200f); continue; }
                if (it.soft) { Sync(ref it.l, it.src, 0f, false); if (it.l != null) { it.l.transform.localScale = new Vector3(View.Width / 424f, 1f, 1f); it.l.transform.position += new Vector3(0f, 0f, 0.004f); /* same depth as its neighbours: stay behind them */ it.src.forceRenderingOff = true; } continue; }
                bool two = it.src is SpriteRenderer q && SideArt.Covers(q.sprite);      // painted instead
                Sync(ref it.l, it.src, -it.step, two || it.right); Sync(ref it.r, it.src, it.step, two);
                if (it.shut)        // only the middle door opens
                    foreach (var c in new[] { it.l, it.r })
                        if (c != null) { var w = c.transform.position; w.y = it.src.transform.parent.position.y; c.transform.position = w; }
            }
            if (dead.Count > 0) { foreach (var k in dead) items.Remove(k); dead.Clear(); }
        }

        private static int scene = -1; private static bool bar;
        /// hull of the dropship and elevator shaft: the 16:9 frame was closed by solid walls; the place goes on now
        private static void Walls()
        {
            if (!lift && !bar) return;
            int h = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (scene != h)
            {
                scene = h;
                foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (b.name == "LeftWallCollider" || b.name == "RightWallColider" || b.name == "RightWallCollider") { if (lift || ship) walls.Add(b); }
                    else if (bar && b.name == "HangingCollider") b.size = new Vector3(b.size.x * 3f, b.size.y, b.size.z);       // rail under the ship: drawn across the whole frame
                    else if (ship && b.transform.parent != null && b.transform.parent.name == "FloorPanels")
                        for (int k = -1; k <= 1; k += 2)
                        {
                            var c = Object.Instantiate(b.gameObject, b.transform.parent); c.name = b.name; c.transform.position = b.transform.position + new Vector3(k * Step, 0f, 0f);
                            floors.Add(new Collider[] { b, c.GetComponent<BoxCollider>() });
                        }
                }
            }
            foreach (var w in walls) if (w != null) w.enabled = !View.Wide;
            foreach (var f in floors)
                if (f[0] != null && f[1] != null)
                {
                    f[1].isTrigger = f[0].isTrigger; f[1].enabled = f[0].enabled && View.Wide;
                    if (f[1].gameObject.activeSelf != f[0].gameObject.activeSelf) f[1].gameObject.SetActive(f[0].gameObject.activeSelf);
                }
        }

        /// the floating platforms reached the wall of the shaft: a second plate goes on to the outside
        private static void Lift()
        {
            const float w = 184f / 60f;
            foreach (var p in CTAPlatformFG.Cache)
            {
                if (p == null || !plats.Add(p.GetInstanceID())) continue;
                float side = p.transform.position.x < 0f ? -1f : 1f;
                foreach (var b in new[] { p.Collider as BoxCollider, p.Hurtbox != null ? p.Hurtbox.GetComponent<BoxCollider>() : null })
                {
                    if (b == null) continue;
                    float sc = b.transform.lossyScale.x; if (Mathf.Abs(sc) < 0.01f) continue;
                    b.size += new Vector3(w / Mathf.Abs(sc), 0f, 0f); b.center += new Vector3(side * w * 0.5f / sc, 0f, 0f);
                }
                foreach (var r in new[] { p.GetComponent<SpriteRenderer>(), p.FXAnim != null ? p.FXAnim.GetComponent<SpriteRenderer>() : null, p.TelegraphAnim != null ? p.TelegraphAnim.GetComponent<SpriteRenderer>() : null })
                    if (r != null) items[r.GetInstanceID()] = new Item { src = r, only = side * w };
            }
        }

        /// theatre: whoever goes behind the curtain and the wall beside it stays visible
        private static void Curtains()
        {
            if (curtains.Count == 0) foreach (var c in Object.FindObjectsByType<OBAbovePlayerProp>(FindObjectsSortMode.None)) if (c.TryGetComponent<SpriteRenderer>(out var s)) curtains.Add(s);
            float l = 1f, r = 1f;
            foreach (var p in ObjectUtil.GetAlivePlayers()) { if (p == null) continue; if (p.transform.position.x < -2.9f) l = 0.25f; else if (p.transform.position.x > 2.9f) r = 0.25f; }
            fadeL = Mathf.MoveTowards(fadeL, l, Time.deltaTime * 4f); fadeR = Mathf.MoveTowards(fadeR, r, Time.deltaTime * 4f);
            foreach (var s in curtains)
                if (s != null)
                {
                    var k = s.color; k.a = s.name == "Left" ? fadeL : fadeR; s.color = k;
                    foreach (var q in s.GetComponentsInChildren<SpriteRenderer>()) if (q.name != "UW edge") Edge(q, k.a);
                }
        }

        /// the edge of the stage at the bottom of that picture never fades
        private static readonly Dictionary<SpriteRenderer, SpriteRenderer> edges = new Dictionary<SpriteRenderer, SpriteRenderer>();
        private static readonly Dictionary<Sprite, Sprite> middle = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> cut = new Dictionary<Sprite, Sprite>();
        private static void Edge(SpriteRenderer q, float a)
        {
            if (q.sprite == null) return;
            if (!edges.TryGetValue(q, out var e) || e == null)
            {
                if (a >= 1f) return;
                var go = new GameObject("UW edge"); go.layer = q.gameObject.layer; go.transform.SetParent(q.transform, false); edges[q] = e = go.AddComponent<SpriteRenderer>();
            }
            var s = q.sprite;
            if (!cut.TryGetValue(s, out var c) || c == null)
            {
                var r = s.rect; const float h = 26f;
                cut[s] = c = Sprite.Create(s.texture, new Rect(r.x, r.y, r.width, h), new Vector2(s.pivot.x / r.width, s.pivot.y / h), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            // the half of the picture next to the middle has only light in it: it stays as it is too
            if (q.name == "Left" || q.name == "Right")
            {
                var t = e.transform.childCount > 0 ? e.transform.GetChild(0).GetComponent<SpriteRenderer>() : null;
                if (t == null) { var go = new GameObject("UW edge"); go.layer = q.gameObject.layer; go.transform.SetParent(e.transform, false); t = go.AddComponent<SpriteRenderer>(); }
                if (t.sprite == null || !middle.TryGetValue(s, out var m) || t.sprite != m)
                {
                    var r = s.rect; const float w = 140f, h = 26f; float x0 = q.name == "Left" ? r.width - w : 0f;
                    middle[s] = t.sprite = Sprite.Create(s.texture, new Rect(r.x + x0, r.y + h, w, r.height - h), new Vector2((s.pivot.x - x0) / w, (s.pivot.y - h) / (r.height - h)), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                }
                t.enabled = a < 1f && q.enabled; t.sharedMaterial = q.sharedMaterial; t.sortingLayerID = q.sortingLayerID; t.sortingOrder = q.sortingOrder + 1; t.renderingLayerMask = q.renderingLayerMask;
            }
            e.enabled = a < 1f && q.enabled; e.sprite = c; e.flipX = q.flipX; e.sharedMaterial = q.sharedMaterial; e.sortingLayerID = q.sortingLayerID; e.sortingOrder = q.sortingOrder + 1; e.renderingLayerMask = q.renderingLayerMask;
        }

        private static void Sync(ref Renderer c, Renderer s, float dx, bool off)
        {
            bool on = s.enabled && !off;
            if (c == null)
            {
                if (!on) return;
                var go = new GameObject("UW copy"); go.layer = s.gameObject.layer; go.transform.SetParent(s.transform, false);
                if (s is SpriteMask) c = go.AddComponent<SpriteMask>();
                else if (s is SpriteRenderer) c = go.AddComponent<SpriteRenderer>();
                else { go.AddComponent<MeshFilter>().sharedMesh = s.GetComponent<MeshFilter>().sharedMesh; c = go.AddComponent<MeshRenderer>(); }
            }
            if (c.enabled != on) c.enabled = on;
            if (!on) return;
            c.transform.position = s.transform.position + new Vector3(dx, 0f, 0f);
            if (s is SpriteMask m)
            {
                var n = (SpriteMask)c; n.sprite = m.sprite; n.alphaCutoff = m.alphaCutoff; n.isCustomRangeActive = m.isCustomRangeActive;
                n.frontSortingLayerID = m.frontSortingLayerID; n.frontSortingOrder = m.frontSortingOrder; n.backSortingLayerID = m.backSortingLayerID; n.backSortingOrder = m.backSortingOrder;
                n.spriteSortPoint = m.spriteSortPoint; n.sortingLayerID = m.sortingLayerID; n.sortingOrder = m.sortingOrder; n.renderingLayerMask = m.renderingLayerMask;
                return;
            }
            if (s is SpriteRenderer a)
            {
                var d = (SpriteRenderer)c;
                if (d.sprite != a.sprite) d.sprite = a.sprite;
                d.color = a.color; d.flipX = a.flipX; d.flipY = a.flipY; d.maskInteraction = a.maskInteraction; d.drawMode = a.drawMode; if (a.drawMode != SpriteDrawMode.Simple) d.size = a.size;
                if (d.sharedMaterial != a.sharedMaterial) d.sharedMaterial = a.sharedMaterial;
            }
            else if (c.sharedMaterial != s.sharedMaterial) c.sharedMaterials = s.sharedMaterials;
            c.sortingLayerID = s.sortingLayerID; c.sortingOrder = s.sortingOrder; c.renderingLayerMask = s.renderingLayerMask;
            c.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.receiveShadows = s.receiveShadows;
        }
    }

    /// Depth of everybody and of the aim into the background is read from the invisible mesh of the scenery. In small places it
    /// ends with the 16:9 frame, and people beyond it land on the wrong plane: the last piece goes on once more to each side.
    internal static class Meshes
    {
        private static float next; private static int scene = -1;
        private static readonly MeshCollider[] from = new MeshCollider[2]; private static readonly GameObject[] made = new GameObject[2];
        private static readonly System.Collections.Generic.List<GameObject>[] floors = { new System.Collections.Generic.List<GameObject>(), new System.Collections.Generic.List<GameObject>() };

        public static void Begin()
        {
            int h = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (h == scene && Time.unscaledTime < next) return;
            if (h != scene) { from[0] = from[1] = null; made[0] = made[1] = null; }
            scene = h; next = Time.unscaledTime + 1f;
            var cam = View.CameraBounds(); if (!cam.HasValue) return;
            MeshCollider l = null, r = null;
            foreach (var m in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (m.gameObject.layer != 3 || !m.enabled || m.name == "UW mesh" || m.sharedMesh == null || m.bounds.size.x < 1f) continue;
                if (l == null || m.bounds.min.x < l.bounds.min.x) l = m;
                if (r == null || m.bounds.max.x > r.bounds.max.x) r = m;
            }
            Put(0, l != null && Mathf.Abs(l.bounds.min.x - cam.Value.min.x) < 1.1f ? l : null, -1f);
            Put(1, r != null && Mathf.Abs(r.bounds.max.x - cam.Value.max.x) < 1.1f ? r : null, 1f);
        }

        private static void Put(int i, MeshCollider m, float side)
        {
            if (from[i] == m && (m == null) == (made[i] == null)) return;
            if (made[i] != null) Object.Destroy(made[i]);
            foreach (var f in floors[i]) if (f != null) Object.Destroy(f);
            floors[i].Clear();
            from[i] = m; made[i] = null; if (m == null) return;
            var go = new GameObject("UW mesh"); go.layer = 3; go.transform.SetParent(m.transform, false);
            go.transform.position = m.transform.position + new Vector3(side * m.bounds.size.x, 0f, 0f);
            go.AddComponent<MeshCollider>().sharedMesh = m.sharedMesh; made[i] = go;
            foreach (var b in BGPlatform.Cache.ToArray())
            {
                var box = b.GetComponent<BoxCollider>(); if (box == null || b.name == "UW floor") continue;
                var f = new GameObject("UW floor"); f.SetActive(false); f.layer = b.gameObject.layer; f.transform.SetParent(b.transform, false);
                f.transform.position = b.transform.position + new Vector3(side * m.bounds.size.x, 0f, 0f);
                var c = f.AddComponent<BoxCollider>(); c.center = box.center; c.size = box.size; c.isTrigger = box.isTrigger;
                var n = f.AddComponent<BGPlatform>(); n.Collider = c; n.ApplySortingOrder = b.ApplySortingOrder; n.SortingOrder = b.SortingOrder;
                n.UseFixedYPositioning = b.UseFixedYPositioning; f.SetActive(true); floors[i].Add(f);
            }
        }
    }
}
