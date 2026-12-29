using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonInfernoUltrawide
{
    /// Menus, the stage map and the story pictures were painted for 16:9 only. Newly painted side pieces continue each
    /// picture to the left and right; every piece hangs on its own layer and follows it (movement, fades, animation).
    internal static class SideArt
    {
        /// widest picture the side pieces can fill: 424 + 2 x 240
        public const int MaxWidth = 904;
        private class Pair { public Sprite l, r; }
        private class Item { public SpriteRenderer src, l, r; public int seen; public bool moving; }
        private static readonly HashSet<string> scenes = new HashSet<string>();
        private static readonly Dictionary<string, string[]> index = new Dictionary<string, string[]>();   // scene|sprite|size|texture -> left, right file
        private static readonly Dictionary<int, Pair> pairs = new Dictionary<int, Pair>();
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<int, Item> items = new Dictionary<int, Item>();
        private static readonly List<int> dead = new List<int>();
        private static Material plain; private static int tick; private static string scene = "";

        public static bool Picture;          // the current scene is one of these places

        public static void Load()
        {
            using (var s = typeof(SideArt).Assembly.GetManifestResourceStream("art/index.txt"))
            {
                if (s == null) return;
                using (var r = new StreamReader(s))
                    for (string t; (t = r.ReadLine()) != null;)
                    {
                        var p = t.Split('|'); if (p.Length < 7) continue;
                        string k = "|" + p[1] + "|" + p[2] + "|" + p[3] + "|" + p[4];
                        foreach (var key in new[] { p[0] + k, k })                  // scenes share drawings: keep one entry without the scene
                        {
                            if (!index.TryGetValue(key, out var v)) index[key] = v = new string[2];
                            v[p[5] == "L" ? 0 : 1] = p[6];
                        }
                        scenes.Add(p[0]);
                    }
            }
            foreach (var n in new[] { "MissionRoute", "GameOverScreen", "EpigraphPostIntro", "EpigraphPostCredits", "ScoreAttackResults", "S5S6_SpecialResults", "GunSlingersPopup", "Leaderboards", "StudioLogos" }) scenes.Add(n);
        }

        public static bool Has(string sceneName) => scenes.Contains(sceneName);

        public static void Clear()
        {
            foreach (var i in items.Values) { if (i.l != null) Object.Destroy(i.l.gameObject); if (i.r != null) Object.Destroy(i.r.gameObject); }
            items.Clear();
            string n = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Picture = Has(n) || Rooms.Is(n);
            if (n == scene) return;
            scene = n;
            foreach (var p in pairs.Values) if (p != null) { if (p.l != null) Object.Destroy(p.l); if (p.r != null) Object.Destroy(p.r); }
            pairs.Clear();
            foreach (var t in textures.Values) if (t != null) Object.Destroy(t);
            textures.Clear();
        }

        public static void Begin()
        {
            if (!View.Wide || !Picture) return;
            tick++;
            foreach (var s in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (!s.enabled || s.sprite == null) continue;
                var p = Find(s.sprite); if (p == null) continue;
                int id = s.GetInstanceID();
                if (!items.TryGetValue(id, out var it)) items[id] = it = new Item { src = s, moving = s.TryGetComponent<ScrollTexture>(out var st) && st.Speed != 0f };
                if (it.moving) { it.seen = tick; continue; }                      // loops by itself: Backdrops repeats it
                it.seen = tick;
                Sync(ref it.l, s, p.l, true); Sync(ref it.r, s, p.r, false);
            }
            foreach (var kv in items)
            {
                var it = kv.Value; if (it.seen == tick) continue;
                if (it.src == null) { dead.Add(kv.Key); continue; }
                if (it.l != null) it.l.enabled = false; if (it.r != null) it.r.enabled = false;
            }
            if (dead.Count > 0) { foreach (var k in dead) items.Remove(k); dead.Clear(); }
        }

        private static void Sync(ref SpriteRenderer c, SpriteRenderer s, Sprite art, bool left)
        {
            if (art == null) { if (c != null) c.enabled = false; return; }
            if (c == null)
            {
                var go = new GameObject("UW copy"); go.layer = s.gameObject.layer; go.transform.SetParent(s.transform, false);
                c = go.AddComponent<SpriteRenderer>();
            }
            c.enabled = true; if (c.sprite != art) c.sprite = art;
            var m = s.sharedMaterial;
            if (m == null || m.shader == null || m.shader.name.Contains("Scrollable")) { if (plain == null) plain = new Material(Shader.Find("Sprites/Default")); m = plain; }
            if (c.sharedMaterial != m) c.sharedMaterial = m;
            c.color = s.color; c.sortingLayerID = s.sortingLayerID; c.sortingOrder = s.sortingOrder; c.maskInteraction = s.maskInteraction; c.renderingLayerMask = s.renderingLayerMask;
            var o = s.sprite; float u = o.pixelsPerUnit, w = o.rect.width, x = left ? -o.pivot.x : w - o.pivot.x;
            bool f = s.flipX; c.flipX = f; c.flipY = s.flipY;
            c.transform.localPosition = new Vector3((f ? -x : x) / u, (o.rect.height * 0.5f - o.pivot.y) / u * (s.flipY ? -1f : 1f), -0.002f);
        }

        public static bool Covers(Sprite s) => Find(s) != null;

        private static Pair Find(Sprite s)
        {
            int id = s.GetInstanceID();
            if (pairs.TryGetValue(id, out var p)) return p;
            string k = "|" + s.name + "|" + Mathf.RoundToInt(s.rect.width) + "|" + Mathf.RoundToInt(s.rect.height) + "|" + s.texture.name;
            if (index.TryGetValue(scene + k, out var f) || index.TryGetValue(k, out f))
                p = new Pair { l = Make(f[0], s, true), r = Make(f[1], s, false) };
            pairs[id] = p;
            return p;
        }

        private static Sprite Make(string file, Sprite s, bool left)
        {
            if (file == null) return null;
            if (!textures.TryGetValue(file, out var t))
            {
                using (var r = typeof(SideArt).Assembly.GetManifestResourceStream("art/" + file))
                {
                    if (r == null) return null;
                    var b = new byte[r.Length]; int n = 0; while (n < b.Length) { int k = r.Read(b, n, b.Length - n); if (k <= 0) break; n += k; }
                    t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "UW " + file };
                    ImageConversion.LoadImage(t, b, true);
                }
                textures[file] = t;
            }
            if (Mathf.Abs(t.height - s.rect.height) > 0.6f) return null;      // another picture with the same name
            var m = System.Text.RegularExpressions.Regex.Match(file, @"-i(\d+)\.png$");      // how far the piece reaches over a blank border of the drawing
            float inset = m.Success ? int.Parse(m.Groups[1].Value) / (float)t.width : 0f;
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(left ? 1f - inset : inset, 0.5f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }
}
