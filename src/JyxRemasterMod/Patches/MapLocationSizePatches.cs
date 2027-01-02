using HarmonyLib;
using JyGame;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.37 Fix Big Map town.city.* hitbox &amp; rendered size drift caused by HD overrides:
    /// - Vanilla MapLocationUI.Bind() calls Image.SetNativeSize() on every "town.city.*" sprite
    ///   and destroys its Mask component.
    /// - With 4x HD overrides (e.g. UI/town/hangzhou.png = 888x556, beijing.png = 848x532),
    ///   the city's clickable RectTransform swells across adjacent nodes (e.g. 杭州 swallowing 田伯光居).
    /// - Restoring sizeDelta to the original vanilla sprite's rect.size keeps full HD texture sharpness
    ///   while guaranteeing 1:1 vanilla footprint and click hitboxes across the entire Big Map.
    /// </summary>
    [HarmonyPatch]
    internal static class MapLocationSizePatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapLocationUI), nameof(MapLocationUI.Bind))]
        private static void EnableMapThumbnailsPrefix()
        {
            ResourcePatches.UseMapThumbnails = true;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(MapLocationUI), nameof(MapLocationUI.Bind))]
        private static void DisableMapThumbnailsFinalizer()
        {
            ResourcePatches.UseMapThumbnails = false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapLocationUI), nameof(MapLocationUI.Bind))]
        private static void NormalizeCityNativeSizePostfix(MapLocationUI __instance, MapLocation location)
        {
            if (__instance == null
                || location == null
                || !Plugin.OverrideConfig.EnableGraphicOverrides.Value)
            {
                return;
            }

            MapEvent evt = location.GetActiveEvent();
            string imageKey = (evt != null && !string.IsNullOrEmpty(evt.image))
                ? evt.image
                : location.GetImageKey();

            if (string.IsNullOrEmpty(imageKey) || !imageKey.Contains("town.city."))
            {
                return;
            }

            Transform maskTf = __instance.transform.FindChild("_mask");
            if (maskTf == null) return;
            Transform imgTf = maskTf.FindChild("LocationImage");
            if (imgTf == null) return;
            Image locImg = imgTf.GetComponent<Image>();
            if (locImg == null || locImg.sprite == null) return;

            Sprite vanilla = Resource.GetImage(imageKey, true);
            if (vanilla != null)
            {
                locImg.rectTransform.sizeDelta = vanilla.rect.size;
                return;
            }

            // Safe fallback if no vanilla sprite exists (e.g. custom city): fit within 180px keeping aspect ratio
            Vector2 cur = locImg.sprite.rect.size;
            float maxDim = Mathf.Max(cur.x, cur.y);
            if (maxDim > 180f)
            {
                float ratio = 180f / maxDim;
                locImg.rectTransform.sizeDelta = new Vector2(cur.x * ratio, cur.y * ratio);
            }
        }
    }
}
