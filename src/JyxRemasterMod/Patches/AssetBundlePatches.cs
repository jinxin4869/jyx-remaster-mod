using System.Collections;
using System.IO;
using HarmonyLib;
using JyGame;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch(typeof(AssetBundleManager))]
    internal static class AssetBundlePatches
    {
        [HarmonyPrefix]
        [HarmonyPatch("InitAssetBundle")]
        private static bool InitAssetBundlePrefix(
            string name,
            string info,
            CommonSettings.VoidCallBack callback,
            CommonSettings.VoidCallBack failCallback,
            ref IEnumerator __result)
        {
            if (name != "xml" || !Plugin.OverrideConfig.ForceLocalXmlBundle.Value)
            {
                return true;
            }

            __result = LoadLocalXmlBundleCoroutine(info, callback, failCallback);
            return false;
        }

        private static IEnumerator LoadLocalXmlBundleCoroutine(
            string info,
            CommonSettings.VoidCallBack callback,
            CommonSettings.VoidCallBack failCallback)
        {
            string localPath = Path.Combine(AssetBundleManager.baseUrl, "xml");
            Plugin.Log.LogInfo("[AssetBundle] Loading local xml bundle: " + localPath);

            WWW www = new WWW(localPath);
            AssetBundleManager.CurrentWWW = www;
            AssetBundleManager.CurrentLoadingAssetsInfo = info;
            yield return www;

            if (!string.IsNullOrEmpty(www.error))
            {
                Plugin.Log.LogError("[AssetBundle] Failed to load local xml bundle: " + www.error);
                if (failCallback != null)
                {
                    failCallback();
                }
                yield break;
            }

            AssetBundleManager.XmlAssets = www.assetBundle;
            if (callback != null)
            {
                callback();
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AssetBundleManager.GetXml))]
        private static bool GetXmlPrefix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableXmlOverrides.Value)
            {
                return true;
            }

            string overridden;
            if (Plugin.XmlStore.TryReadXml(url, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AssetBundleManager.GetMap))]
        private static bool GetMapPrefix(string url, ref Sprite __result)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value)
            {
                return true;
            }

            Sprite overridden;
            if (Plugin.SpriteStore.TryGetSprite("Maps/" + url, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AssetBundleManager.GetBattleBg))]
        private static bool GetBattleBgPrefix(string url, ref Sprite __result)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value)
            {
                return true;
            }

            Sprite overridden;
            if (Plugin.SpriteStore.TryGetSprite("BattleBg/" + url, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AssetBundleManager.GetCG))]
        private static bool GetCgPrefix(string url, ref Sprite __result)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value)
            {
                return true;
            }

            Sprite overridden;
            if (Plugin.SpriteStore.TryGetSprite("CGs/" + url, out overridden))
            {
                __result = overridden;
                return false;
            }

            return true;
        }
    }
}
