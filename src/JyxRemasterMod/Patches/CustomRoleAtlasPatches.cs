using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Applies per-role recolored 2D battle atlases from Mod/BattleSprites/CustomRoles/
    /// via MaterialPropertyBlock (_MainTex override) so shared vanilla bases
    /// (林平之 / 令狐冲 / 主角) are NEVER recolored.
    /// </summary>
    [HarmonyPatch]
    internal static class CustomRoleAtlasPatches
    {
        private static readonly Dictionary<string, Texture2D> LoadedAtlases = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static readonly int MainTexProp = Shader.PropertyToID("_MainTex");

        private static string ResolveCustomAtlasFile(string roleKey)
        {
            if (string.Equals(roleKey, GuestHeroEventsLogic.YuwenyiRoleKey, StringComparison.Ordinal))
                return "yuwenyi_atlas.png";
            if (string.Equals(roleKey, GuestHeroEventsLogic.YuwenyiBossRoleKey, StringComparison.Ordinal))
                return "yuwenyi_boss_atlas.png";
            if (string.Equals(roleKey, GuestHeroEventsLogic.DongfangWeimingRoleKey, StringComparison.Ordinal)
                || string.Equals(roleKey, GuestHeroEventsLogic.DongfangWeimingEvilRoleKey, StringComparison.Ordinal)
                || string.Equals(roleKey, GuestHeroEventsLogic.DongfangWeimingBossRoleKey, StringComparison.Ordinal))
                return "dongfangweiming_atlas.png";
            return null;
        }

        private static Texture2D GetOrLoadAtlas(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;

            Texture2D tex;
            if (LoadedAtlases.TryGetValue(fileName, out tex))
            {
                return tex;
            }

            string path = Path.Combine(
                Path.Combine(Plugin.OverrideConfig.ModRootPath, "BattleSprites"),
                Path.Combine("CustomRoles", fileName));

            if (!File.Exists(path))
            {
                LoadedAtlases[fileName] = null;
                return null;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D loaded = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                if (!loaded.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(loaded);
                    LoadedAtlases[fileName] = null;
                    return null;
                }
                loaded.wrapMode = TextureWrapMode.Clamp;
                loaded.filterMode = FilterMode.Bilinear;
                LoadedAtlases[fileName] = loaded;

                if (Plugin.OverrideConfig.VerboseLogging.Value && Plugin.Log != null)
                {
                    Plugin.Log.LogInfo(string.Format("[CustomRoleAtlas] Loaded {0} ({1}x{2})", fileName, loaded.width, loaded.height));
                }
                return loaded;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogWarning("[CustomRoleAtlas] Failed to load " + fileName + ": " + ex.Message);
                LoadedAtlases[fileName] = null;
                return null;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleSprite), nameof(BattleSprite.Refresh))]
        private static void ApplyPerRoleCustomAtlasPostfix(BattleSprite __instance)
        {
            if (__instance == null
                || __instance.Role == null
                || !Plugin.OverrideConfig.EnableHdBattleSprites.Value)
            {
                return;
            }

            string atlasFile = ResolveCustomAtlasFile(__instance.Role.Key);
            if (string.IsNullOrEmpty(atlasFile))
            {
                return;
            }

            Texture2D tex = GetOrLoadAtlas(atlasFile);
            if (tex == null)
            {
                return;
            }

            SpriteRenderer[] renderers = __instance.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || sr.sprite == null) continue;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                sr.GetPropertyBlock(block);
                block.SetTexture(MainTexProp, tex);
                sr.SetPropertyBlock(block);
            }
        }
    }
}
