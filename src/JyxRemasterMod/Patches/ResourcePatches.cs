using HarmonyLib;
using JyGame;
using JyxRemasterMod.Services;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch(typeof(Resource))]
    internal static class ResourcePatches
    {
        // Scoped flag set only while MapLocationUI.Bind loads small facility button icons.
        internal static bool UseMapThumbnails;
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Resource.GetIcon))]
        private static bool GetIconPrefix(string iconName, ref Sprite __result)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value || string.IsNullOrEmpty(iconName))
            {
                return true;
            }

            Sprite overridden;
            if (Plugin.SpriteStore.TryGetSprite("Icons/" + iconName, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Resource.GetBattleBg))]
        private static bool GetBattleBgPrefix(string key, ref Sprite __result)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value || string.IsNullOrEmpty(key))
            {
                return true;
            }

            Sprite overridden;
            if (Plugin.SpriteStore.TryGetSprite("BattleBg/" + key, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Resource.GetImage))]
        private static bool GetImagePrefix(string key, bool forceLoadFromResource, ref Sprite __result)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value || forceLoadFromResource || string.IsNullOrEmpty(key))
            {
                return true;
            }

            Resource resource = ResourceManager.Get<Resource>(key);
            if (resource == null || string.IsNullOrEmpty(resource.Value))
            {
                return true;
            }

            string relativePath = resource.Value.Split('.')[0];
            string effectivePath = PortraitVariantService.ResolveRelativePath(relativePath);
            Sprite overridden;
            if (UseMapThumbnails && effectivePath.StartsWith("Maps/", System.StringComparison.OrdinalIgnoreCase))
            {
                string thumbPath = "MapsThumb/" + effectivePath.Substring(5);
                if (Plugin.SpriteStore.TryGetSprite(thumbPath, out overridden))
                {
                    __result = overridden;
                    return false;
                }
            }

            if (Plugin.SpriteStore.TryGetSprite(effectivePath, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }
    }
}
