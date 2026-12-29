using UnityEngine;
using UnityEngine.UI;

namespace NeonInfernoUltrawide
{
    /// Where a place was only drawn for 16:9, the picture stays whole in the middle and the space beside it
    /// shows the same picture enlarged, blurred and darkened.
    internal static class SideFill
    {
        private const float Tint = 0.42f;
        private static RawImage fill; private static RectTransform picture;
        private static RenderTexture result;

        public static void Screen(RectTransform rawImage) { picture = rawImage; }

        public static void Tick()
        {
            bool on = View.Full > View.Width && picture != null;
            if (!on) { if (fill != null && fill.enabled) fill.enabled = false; return; }
            var src = picture.GetComponent<RawImage>().texture as RenderTexture;
            if (src == null || !src.IsCreated()) return;
            if (fill == null)
            {
                var go = new GameObject("UW side fill", typeof(RectTransform)); go.layer = picture.gameObject.layer;
                go.transform.SetParent(picture.parent, false);
                fill = go.AddComponent<RawImage>(); fill.raycastTarget = false; fill.color = new Color(Tint, Tint, Tint, 1f);
                var r = fill.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            }
            fill.enabled = true;
            if (fill.transform.GetSiblingIndex() > picture.GetSiblingIndex()) fill.transform.SetSiblingIndex(picture.GetSiblingIndex());
            Blur(src);
            fill.texture = result;
            // enlarge until it covers the screen, keeping its proportion
            float screen = (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height), pic = View.Width / 240f;
            float h = Mathf.Clamp01(pic / screen);
            fill.uvRect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }

        private static void Blur(RenderTexture src)
        {
            var keep = RenderTexture.active; var filter = src.filterMode; src.filterMode = FilterMode.Bilinear;
            var d = src.descriptor; d.depthBufferBits = 0; d.msaaSamples = 1; d.useMipMap = false;
            int w = src.width, h = src.height;
            var steps = new RenderTexture[5];
            Texture from = src;
            for (int i = 0; i < steps.Length; i++)       // halve down to about 13x8 ...
            {
                w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2); d.width = w; d.height = h;
                var t = RenderTexture.GetTemporary(d); t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
                Graphics.Blit(from, t); steps[i] = t; from = t;
            }
            for (int i = steps.Length - 2; i >= 0; i--) Graphics.Blit(steps[i + 1], steps[i]);   // ... and back up, smoothly
            if (result == null || result.width != steps[0].width || result.height != steps[0].height)
            {
                if (result != null) result.Release();
                result = new RenderTexture(steps[0].descriptor) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "UW side fill" };
            }
            Graphics.Blit(steps[0], result);
            foreach (var t in steps) RenderTexture.ReleaseTemporary(t);
            src.filterMode = filter; RenderTexture.active = keep;
        }
    }
}
