using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Services
{
    /// <summary>
    /// Non-destructive custom UI skin loader reading optional PNG/JPG textures from Mod/UI/Skins/.
    /// If a skin image is absent, the target Image keeps its original asset or procedural World A fallback.
    /// </summary>
    internal static class UiSkinService
    {
        private const string SkinPrefix = "UI/Skins/";
        private static readonly HashSet<string> LoggedApplied = new HashSet<string>();

        public static bool TryGetSkinSprite(string skinKey, out Sprite sprite)
        {
            sprite = null;
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || string.IsNullOrEmpty(skinKey) || Plugin.SpriteStore == null)
            {
                return false;
            }

            return Plugin.SpriteStore.TryGetSprite(SkinPrefix + skinKey, out sprite);
        }

        public static bool TryApplySkin(Image target, string skinKey, bool preserveAspect = false, bool resetColorToWhite = true)
        {
            if (target == null)
            {
                return false;
            }

            Sprite skinSprite;
            if (!TryGetSkinSprite(skinKey, out skinSprite) || skinSprite == null)
            {
                return false;
            }

            target.sprite = skinSprite;
            target.type = Image.Type.Simple;
            target.preserveAspect = preserveAspect;
            if (resetColorToWhite)
            {
                target.color = Color.white;
            }

            if (Plugin.OverrideConfig.VerboseLogging.Value && LoggedApplied.Add(skinKey))
            {
                Plugin.Log.LogInfo(string.Format("[UiSkin] Applied custom skin 'Mod/UI/Skins/{0}'", skinKey));
            }

            return true;
        }

        public static bool TryApplySkinWithFallback(
            Image target,
            string primaryKey,
            string fallbackKey,
            bool preserveAspect = false,
            bool resetColorToWhite = true)
        {
            if (TryApplySkin(target, primaryKey, preserveAspect, resetColorToWhite))
            {
                return true;
            }

            if (!string.IsNullOrEmpty(fallbackKey))
            {
                return TryApplySkin(target, fallbackKey, preserveAspect, resetColorToWhite);
            }

            return false;
        }
    }
}
