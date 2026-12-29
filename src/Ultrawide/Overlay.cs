using System.Collections.Generic;
using UnityEngine;

namespace NeonInfernoUltrawide
{
    /// HUD, menus and full-screen effects are children of the game camera, laid out for 424 px.
    /// They are moved/stretched only while the frame is being drawn and put back right after,
    /// so the game's own animations never see the change.
    internal static class Overlay
    {
        private struct Saved { public Transform t; public Vector3 pos, scale; }
        private static readonly List<Saved> saved = new List<Saved>();
        private static readonly Dictionary<int, bool> movable = new Dictionary<int, bool>();
        private static readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();

        public static void Clear() { movable.Clear(); }

        private static void Put(Transform t, float dx, float sx)
        {
            saved.Add(new Saved { t = t, pos = t.localPosition, scale = t.localScale });
            var p = t.localPosition; p.x += dx; t.localPosition = p;
            if (sx != 1f) { var s = t.localScale; s.x *= sx; t.localScale = s; }
        }

        public static void Begin(Camera cam)
        {
            if (saved.Count > 0) End();
            if (!View.Wide) return;
            float d = View.Shift, e = Plugin.CfgHudEdges.Value ? View.Extra : 0f;
            var root = cam.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (!c.gameObject.activeInHierarchy) continue;
                if (c.name == "HUD")
                {
                    for (int j = 0; j < c.childCount; j++)
                    {
                        var h = c.GetChild(j);
                        if (!h.gameObject.activeInHierarchy || h.TryGetComponent<OffscreenPlayerIndicator>(out _)) continue;
                        Put(h, h.localPosition.x < -1f ? d - e : h.localPosition.x > 1f ? d + e : d, 1f);
                    }
                    continue;
                }
                if (!Movable(c)) continue;
                float dx = d;
                if (c.TryGetComponent<GoArrow>(out _) || c.TryGetComponent<TargetIcon>(out _)) dx = d + (c.localPosition.x > 0 ? e : -e);
                StretchChildren(c);
                Put(c, dx, 1f);
            }
        }

        private static void StretchChildren(Transform c)
        {
            // sprites that cover the whole 424 px frame (fades, flashes, scanlines, bars behind text)
            c.GetComponentsInChildren(false, sprites);
            float k = View.Half / View.BaseHalf;
            foreach (var s in sprites)
            {
                if (!s.enabled || s.sprite == null) continue;
                float w = s.bounds.size.x;
                if (w < 6.95f || w > 12f || Mathf.Abs(s.bounds.center.x - c.parent.position.x) > 0.6f) continue;
                Put(s.transform, 0f, k * 1.01f);
            }
        }

        private static bool Movable(Transform c)
        {
            int id = c.GetInstanceID();
            if (movable.TryGetValue(id, out var m)) return m;
            m = !c.TryGetComponent<Camera>(out _) && c.GetComponentInChildren<Collider>(true) == null && c.GetComponentInChildren<ParticleSystem>(true) == null;
            movable[id] = m;
            return m;
        }

        public static void End()
        {
            for (int i = saved.Count - 1; i >= 0; i--)
            {
                var s = saved[i];
                if (s.t == null) continue;
                s.t.localPosition = s.pos; s.t.localScale = s.scale;
            }
            saved.Clear();
        }
    }
}
