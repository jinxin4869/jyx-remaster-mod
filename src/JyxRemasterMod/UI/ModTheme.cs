using UnityEngine;

namespace JyxRemasterMod.UI
{
    /// <summary>
    /// Centralized palette and procedural sprite cache for MOD-generated uGUI controls.
    /// </summary>
    internal static class ModTheme
    {
        public static readonly Color TrackBackground = new Color(0.08f, 0.08f, 0.10f, 0.82f);
        public static readonly Color TrackBorder = new Color(0.84f, 0.72f, 0.48f, 0.85f);
        public static readonly Color FillActive = new Color(0.86f, 0.66f, 0.28f, 0.96f);
        public static readonly Color FillMuted = new Color(0.45f, 0.45f, 0.48f, 0.65f);
        public static readonly Color HandleActive = new Color(0.98f, 0.94f, 0.82f, 1.0f);
        public static readonly Color HandleMuted = new Color(0.65f, 0.65f, 0.68f, 0.90f);
        public static readonly Color HandleOutline = new Color(0.10f, 0.08f, 0.05f, 0.95f);
        public static readonly Color TextPrimary = Color.white;
        public static readonly Color TextMuted = new Color(0.75f, 0.75f, 0.78f, 0.85f);
        public static readonly Color TextOutline = new Color(0f, 0f, 0f, 0.90f);

        private static Sprite _solidSprite;

        public static Sprite GetSolidSprite()
        {
            if (_solidSprite == null)
            {
                Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
                tex.SetPixels(pixels);
                tex.Apply();
                _solidSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            }

            return _solidSprite;
        }
    }
}
