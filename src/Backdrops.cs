using System.Collections.Generic;
using UnityEngine;

namespace NeonInfernoUltrawide
{
    /// Skies, skylines, roads and full-screen tints were painted just wide enough for 16:9.
    /// Each one that stops short of the wide frame gets copies on the empty side: a repeat for
    /// scrolling textures (they loop by design), a mirrored copy for still ones (no visible seam).
    internal static class Backdrops
    {
        private class Item { public Renderer src; public MeshFilter mf; public bool loop; public readonly List<Renderer> right = new List<Renderer>(), left = new List<Renderer>(); public bool blockR, blockL; public float fadeR = 1f, fadeL = 1f; }
        private static readonly Dictionary<int, Item> items = new Dictionary<int, Item>();
        private static readonly HashSet<int> rejected = new HashSet<int>();
        private static float next; private static string scene = "";
        internal static bool Verbose;

        public static void Clear()
        {
            foreach (var i in items.Values) { Kill(i.left); Kill(i.right); }
            items.Clear(); rejected.Clear(); next = 0f;
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        }
        private static void Kill(List<Renderer> l) { foreach (var s in l) if (s != null) Object.Destroy(s.gameObject); l.Clear(); }

        public static void Begin(Camera cam)
        {
            if (!View.Wide) return;
            float x = cam.transform.position.x, y = cam.transform.position.y;
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.4f; Scan(cam, x, y); }
            float l = x - View.LeftReach(), r = x + View.RightReach();
            List<int> dead = null;
            foreach (var kv in items)
            {
                var it = kv.Value; var s = it.src;
                if (s == null) { (dead ??= new List<int>()).Add(kv.Key); continue; }
                bool on = s.enabled && s.gameObject.activeInHierarchy && (!(s is SpriteRenderer sr) || sr.sprite != null);
                var b = s.bounds; float w = b.size.x;
                // The drawing only goes on past the 16:9 edge while it still reaches that edge. Once its real end scrolls into the
                // original frame the place is over: carrying on would lay fires and glows over the enemies in mid-screen.
                it.fadeR = Mathf.MoveTowards(it.fadeR, b.max.x >= x + View.BaseHalf - 0.7f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
                it.fadeL = Mathf.MoveTowards(it.fadeL, b.min.x <= x - View.BaseHalf + 0.7f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
                int nr = on && !it.blockR && it.fadeR > 0f && w > 1f && b.max.x < r ? Mathf.Min(4, Mathf.CeilToInt((r - b.max.x) / w)) : 0;
                int nl = on && !it.blockL && it.fadeL > 0f && w > 1f && b.min.x > l ? Mathf.Min(4, Mathf.CeilToInt((b.min.x - l) / w)) : 0;
                bool neg = s.transform.TransformVector(Vector3.right).x < 0f;
                Sync(it, it.right, nr, neg ? -1 : 1, it.fadeR); Sync(it, it.left, nl, neg ? 1 : -1, it.fadeL);
            }
            if (dead != null) foreach (var k in dead) items.Remove(k);
        }

        private static void Sync(Item it, List<Renderer> list, int n, int dir, float fade)
        {
            var s = it.src;
            while (list.Count < n)
            {
                var go = new GameObject("UW copy"); go.layer = s.gameObject.layer; go.transform.SetParent(s.transform, false);
                if (s is SpriteRenderer) list.Add(go.AddComponent<SpriteRenderer>());
                else { go.AddComponent<MeshFilter>(); list.Add(go.AddComponent<MeshRenderer>()); }
            }
            if (n == 0 && list.Count == 0) return;
            var lb = s.localBounds;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null) { list.RemoveAt(i--); continue; }
                bool on = i < n; if (c.enabled != on) c.enabled = on; if (!on) continue;
                bool mirror = !it.loop && (i & 1) == 0;
                if (c.sharedMaterial != s.sharedMaterial) c.sharedMaterial = s.sharedMaterial;
                c.sortingLayerID = s.sortingLayerID; c.sortingOrder = s.sortingOrder; c.renderingLayerMask = s.renderingLayerMask;
                c.shadowCastingMode = s.shadowCastingMode; c.receiveShadows = s.receiveShadows;
                if (s is SpriteRenderer a)
                {
                    var d = (SpriteRenderer)c;
                    if (d.sprite != a.sprite) d.sprite = a.sprite;
                    var tone = a.color; tone.a *= fade; d.color = tone; d.maskInteraction = a.maskInteraction; d.drawMode = a.drawMode; if (a.drawMode != SpriteDrawMode.Simple) d.size = a.size;
                    d.flipY = a.flipY; d.flipX = a.flipX ^ mirror;
                }
                else
                {
                    var f = c.GetComponent<MeshFilter>(); if (f.sharedMesh != it.mf.sharedMesh) f.sharedMesh = it.mf.sharedMesh;
                    if (s.sharedMaterials.Length > 1) c.sharedMaterials = s.sharedMaterials;
                    c.transform.localScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);
                }
                float w = lb.size.x, k = i + 1;
                // mirrored: reflect about the outer edge of the previous copy
                float px = mirror ? 2f * lb.center.x + dir * k * w : dir * k * w;
                c.transform.localPosition = new Vector3(px, 0f, 0f);
            }
        }

        private static void Scan(Camera cam, float x, float y)
        {
            var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (var s in all)
            {
                int id = s.GetInstanceID();
                if (items.ContainsKey(id) || rejected.Contains(id) || !s.enabled) continue;
                if (Rooms.Takes(s)) { rejected.Add(id); continue; }
                var spr = s as SpriteRenderer; MeshFilter mf = null;
                if (spr == null && (!(s is MeshRenderer) || !s.TryGetComponent(out mf) || mf.sharedMesh == null || s.TryGetComponent<TMPro.TMP_Text>(out _))) { rejected.Add(id); continue; }
                if ((spr != null && spr.sprite == null) || s.gameObject.name == "UW copy") continue;
                var b = s.bounds;
                if (b.size.x < 6.4f) { if (spr != null && spr.drawMode == SpriteDrawMode.Simple && b.size.x < 3f) rejected.Add(id); continue; }
                if (b.min.x > x - View.BaseHalf + 0.7f || b.max.x < x + View.BaseHalf - 0.7f) continue;
                if (spr == null)
                {
                    var m = s.sharedMaterial;
                    if (m == null || (m.shader != null && m.shader.name.StartsWith("VolumetricLights"))) { rejected.Add(id); continue; }
                    // the scenery model itself tells how far this level is really drawn
                    if (b.size.x > 8.5f && b.size.y > 3.5f && !s.TryGetComponent<ParallaxLayer>(out _) && !s.TryGetComponent<ScrollTexture>(out _) && Backdrop(s)) View.AddArt(b.min.x, b.max.x);
                }
                if (b.min.x <= x - View.Half - View.Extra && b.max.x >= x + View.Half + View.Extra) continue;
                if ((cam.cullingMask & (1 << s.gameObject.layer)) == 0 || s.transform.IsChildOf(cam.transform)) { rejected.Add(id); continue; }
                if (SideArt.Picture && !Tile(s, spr)) { rejected.Add(id); continue; }   // painted pictures: never repeat or mirror them
                if (!Backdrop(s)) { rejected.Add(id); if (Verbose) Plugin.Log.LogInfo("BG- " + scene + " " + Path(s.transform) + (spr ? "" : " MESH") + " w=" + (b.size.x * 60f).ToString("F0")); continue; }
                var it = new Item { src = s, mf = mf, loop = Loops(s) };
                foreach (var o in all)
                {
                    if (o == s || !o.enabled || o.gameObject.name == "UW copy" || o.sortingLayerID != s.sortingLayerID || o.sortingOrder != s.sortingOrder) continue;
                    if (Mathf.Abs(o.transform.position.z - s.transform.position.z) > 0.05f) continue;
                    var q = o.bounds; if (q.size.x < 2f) continue;
                    float over = Mathf.Min(q.max.y, b.max.y) - Mathf.Max(q.min.y, b.min.y);
                    if (over < b.size.y * 0.4f) continue;
                    if (q.max.x > b.max.x + 0.5f && q.min.x < b.max.x + 1.5f) it.blockR = true;
                    if (q.min.x < b.min.x - 0.5f && q.max.x > b.min.x - 1.5f) it.blockL = true;
                }
                items[id] = it;
                if (Verbose) Plugin.Log.LogInfo("BG+ " + scene + " " + Path(s.transform) + (spr ? "" : " MESH") + " w=" + (b.size.x * 60f).ToString("F0") + " loop=" + it.loop + " bl=" + it.blockL + " br=" + it.blockR + " batch=" + s.isPartOfStaticBatch + " so=" + s.sortingOrder + " z=" + s.transform.position.z.ToString("F1") + " h=" + (b.size.y * 60f).ToString("F0") + " mat=" + s.sharedMaterial?.shader?.name + " mesh=" + (mf ? mf.sharedMesh.name + mf.sharedMesh.vertexCount + (mf.sharedMesh.isReadable ? "R" : "") : ""));
            }
        }

        private static string Path(Transform t) => (t.parent != null ? Path(t.parent) + "/" : "") + t.name;

        /// things that repeat by design (rain, snow, moving clouds and roads) or have no drawing at all (flat tints)
        private static bool Tile(Renderer s, SpriteRenderer spr)
        {
            if (s.TryGetComponent<ScrollTexture>(out var st) && st.Speed != 0f) return true;
            if (spr != null && SideArt.Covers(spr.sprite)) return false;
            if (Loops(s)) return true;
            if (spr == null) return false;
            string n = spr.sprite.name;
            return n.StartsWith("RainFX") || n.StartsWith("SnowFX") || n.EndsWith("Fog") || n == "Scanlines" || n == "BoxSquare" || n == "Square";
        }

        private static bool Loops(Renderer s)
        {
            if (s is SpriteRenderer r && r.sprite != null && (r.sprite.name.StartsWith("RainFX") || r.sprite.name.StartsWith("SnowFX") || r.sprite.name.EndsWith("Fog") || r.sprite.name == "Scanlines")) return true;
            if (s.TryGetComponent<ScrollTexture>(out var st)) return st.Speed != 0f;
            if (s.TryGetComponent<ParallaxLayer>(out var pl)) return pl.UseTextureScroll;
            return false;
        }

        private static bool Backdrop(Renderer s)
        {
            if (s.GetComponentInParent<Rigidbody>() != null) return false;
            // solid scenery standing in front of the action (the park's fire pit): a copy would hide whoever is behind it
            if (!SideArt.Picture && s is SpriteRenderer f && s.sortingOrder >= 2 && f.sprite != null && !Loops(s) && !s.TryGetComponent<ParallaxLayer>(out _)
                && f.sprite.name != "BoxSquare" && f.sprite.name != "Square" && s.sharedMaterial != null && !s.sharedMaterial.shader.name.Contains("Additive") && !s.sharedMaterial.shader.name.Contains("Glow")) return false;
            for (var t = s.transform; t != null; t = t.parent)
                if (t.name == "ElevatorCab" || t.name.Contains("Logo")) return false;      // a cabine tem paredes proprias; so o poco continua para os lados
            for (var t = s.transform; t != null; t = t.parent)
                if (t.TryGetComponent<Health>(out _) || t.TryGetComponent<CanBeHurt>(out _)) return false;
            return true;
        }
    }
}
