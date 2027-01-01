using UnityEngine;

namespace JyxRemasterMod.UI
{
    /// <summary>
    /// World A (宋版書閣 · 宣紙墨韻) design tokens and procedural sprite cache for Unity 5.1 uGUI.
    /// </summary>
    internal static class ModTheme
    {
        // Surfaces
        public static readonly Color ScrimDark = new Color(0.102f, 0.078f, 0.059f, 0.46f);
        public static readonly Color XuanPaper = new Color(0.902f, 0.855f, 0.753f, 0.94f);
        public static readonly Color XuanPaperSub = new Color(0.863f, 0.808f, 0.698f, 0.93f);
        public static readonly Color ChromeInk = new Color(0.133f, 0.110f, 0.086f, 0.93f);

        // Borders & Accents
        public static readonly Color BronzeOuter = new Color(0.345f, 0.259f, 0.165f, 0.95f);
        public static readonly Color GoldInner = new Color(0.722f, 0.573f, 0.329f, 0.88f);
        public static readonly Color CinnabarSeal = new Color(0.620f, 0.227f, 0.176f, 0.96f);
        public static readonly Color CeladonAction = new Color(0.227f, 0.337f, 0.298f, 0.96f);
        public static readonly Color WalnutNeutral = new Color(0.267f, 0.212f, 0.157f, 0.95f);
        public static readonly Color CheckboxUncheckedBg = new Color(0.847f, 0.784f, 0.659f, 0.98f);
        public static readonly Color CheckboxCheckedBg = new Color(0.659f, 0.220f, 0.169f, 1.00f);

        // Typography
        public static readonly Color InkTextPrimary = new Color(0.149f, 0.118f, 0.086f, 1.00f);
        public static readonly Color InkTextSecondary = new Color(0.369f, 0.306f, 0.235f, 1.00f);
        public static readonly Color CinnabarHeading = new Color(0.541f, 0.180f, 0.141f, 1.00f);
        public static readonly Color IvoryText = new Color(0.965f, 0.933f, 0.855f, 1.00f);
        public static readonly Color ParchmentMutedText = new Color(0.855f, 0.812f, 0.725f, 0.92f);

        // Interactive controls (Sliders & Pills)
        public static readonly Color TrackBackground = new Color(0.212f, 0.169f, 0.129f, 0.94f);
        public static readonly Color TrackBorder = new Color(0.659f, 0.525f, 0.306f, 0.92f);
        public static readonly Color FillActive = new Color(0.690f, 0.447f, 0.176f, 0.98f);
        public static readonly Color FillMuted = new Color(0.470f, 0.445f, 0.415f, 0.65f);
        public static readonly Color HandleActive = new Color(0.965f, 0.933f, 0.855f, 1.00f);
        public static readonly Color HandleMuted = new Color(0.680f, 0.655f, 0.620f, 0.90f);
        public static readonly Color HandleOutline = new Color(0.149f, 0.118f, 0.086f, 0.95f);

        public static readonly Color PillActiveBg = CinnabarSeal;
        public static readonly Color PillInactiveBg = new Color(0.204f, 0.165f, 0.133f, 0.90f);
        public static readonly Color TextPrimary = InkTextPrimary;
        public static readonly Color TextMuted = InkTextSecondary;
        public static readonly Color TextOutline = new Color(0f, 0f, 0f, 0.85f);

        private static Sprite _solidSprite;
        private static Sprite _checkmarkSprite;

        public static Sprite GetSolidSprite()
        {
            if (_solidSprite == null || _solidSprite.texture == null)
            {
                Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
                tex.SetPixels(pixels);
                tex.Apply();
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _solidSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
                _solidSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }

            return _solidSprite;
        }

        /// <summary>
        /// Generates a crisp, bold anti-aliased white checkmark sprite (64x64) so Toggle checkmarks
        /// render cleanly in ivory without multiplying against the vanilla green brush texture.
        /// </summary>
        public static Sprite GetCheckmarkSprite()
        {
            if (_checkmarkSprite == null || _checkmarkSprite.texture == null)
            {
                const int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;

                Vector2 a = new Vector2(13f, 32f);
                Vector2 b = new Vector2(27f, 16f);
                Vector2 c = new Vector2(52f, 48f);
                const float halfWidth = 4.8f;

                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                        float d1 = DistanceToSegment(p, a, b);
                        float d2 = DistanceToSegment(p, b, c);
                        float d = Mathf.Min(d1, d2);
                        float alpha = Mathf.Clamp01((halfWidth + 1.1f - d) / 1.8f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply();
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _checkmarkSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
                _checkmarkSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }

            return _checkmarkSprite;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f)
            {
                return Vector2.Distance(p, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }
    }
}
