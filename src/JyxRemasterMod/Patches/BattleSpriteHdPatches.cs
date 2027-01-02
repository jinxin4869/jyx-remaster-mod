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
    /// Non-destructive runtime 2x/HD BattleSprite atlas swapper.
    /// Loads optional upscaled SpriteAtlasTexture PNGs from Mod/BattleSprites/<atlasName>.png
    /// with a bounded LRU cache (safe for 32-bit x86 RAM) and remaps each SpriteRenderer frame
    /// in LateUpdate() after Unity's Animator advances, preserving exact foot pivot, bounds, flip, and fade.
    /// </summary>
    [HarmonyPatch]
    internal static class BattleSpriteHdPatches
    {
        private const int MaxCachedAtlases = 24;

        private sealed class HdAtlasEntry
        {
            public Texture2D Texture;
            public readonly Dictionary<Sprite, Sprite> FrameSprites = new Dictionary<Sprite, Sprite>();
        }

        private static readonly Dictionary<string, HdAtlasEntry> AtlasCache =
            new Dictionary<string, HdAtlasEntry>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> MissingAtlases =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly LruEvictionTracker AtlasLru =
            new LruEvictionTracker(MaxCachedAtlases, StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<Sprite> OwnedHdSprites = new HashSet<Sprite>();

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleSprite), nameof(BattleSprite.Create))]
        private static void BattleSpriteCreatePostfix(ref GameObject __result)
        {
            AttachHdAppliers(__result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillAnimation), nameof(SkillAnimation.Display))]
        private static void SkillAnimationDisplayPostfix(SkillAnimation __instance)
        {
            if (__instance != null) AttachHdAppliers(__instance.gameObject);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillAnimation), nameof(SkillAnimation.DisplayEffect))]
        private static void SkillAnimationDisplayEffectPostfix(SkillAnimation __instance)
        {
            if (__instance != null) AttachHdAppliers(__instance.gameObject);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillAnimation), nameof(SkillAnimation.DisplayEffectNotFollowSprite))]
        private static void SkillAnimationDisplayNotFollowPostfix(SkillAnimation __instance)
        {
            if (__instance != null) AttachHdAppliers(__instance.gameObject);
        }

        private static void AttachHdAppliers(GameObject targetRoot)
        {
            if (!Plugin.OverrideConfig.EnableGraphicOverrides.Value
                || !Plugin.OverrideConfig.EnableHdBattleSprites.Value
                || targetRoot == null)
            {
                return;
            }

            SpriteRenderer[] renderers = targetRoot.GetComponentsInChildren<SpriteRenderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null) continue;
                if (sr.gameObject.GetComponent<BattleSpriteHdApplier>() == null)
                {
                    BattleSpriteHdApplier applier = sr.gameObject.AddComponent<BattleSpriteHdApplier>();
                    applier.Bind(sr);
                }
            }
        }

        internal static bool IsOwnedHdSprite(Sprite s)
        {
            return s != null && OwnedHdSprites.Contains(s);
        }

        internal static Sprite ResolveHdSprite(Sprite orig)
        {
            if (orig == null || orig.texture == null)
            {
                return null;
            }

            string atlasName = orig.texture.name;
            if (string.IsNullOrEmpty(atlasName) || MissingAtlases.Contains(atlasName))
            {
                return null;
            }

            HdAtlasEntry entry;
            if (!AtlasCache.TryGetValue(atlasName, out entry) || entry.Texture == null)
            {
                entry = TryLoadAtlas(atlasName);
                if (entry == null)
                {
                    MissingAtlases.Add(atlasName);
                    return null;
                }
            }
            else
            {
                AtlasLru.Touch(atlasName);
            }

            Sprite hdSprite;
            if (entry.FrameSprites.TryGetValue(orig, out hdSprite) && hdSprite != null && hdSprite.texture != null)
            {
                return hdSprite;
            }

            Texture2D origTex = orig.texture;
            if (origTex.width <= 0 || origTex.height <= 0)
            {
                return null;
            }

            float scaleX = entry.Texture.width / (float)origTex.width;
            float scaleY = entry.Texture.height / (float)origTex.height;

            Rect tr = orig.textureRect;
            Vector2 trOffset = orig.textureRectOffset;
            Vector2 piv = orig.pivot;

            HdSpriteRectParams p = BattleSpriteRectMath.ComputeScaledSpriteParams(
                tr.x, tr.y, tr.width, tr.height,
                trOffset.x, trOffset.y,
                piv.x, piv.y,
                orig.pixelsPerUnit,
                scaleX, scaleY,
                entry.Texture.width, entry.Texture.height);

            hdSprite = Sprite.Create(
                entry.Texture,
                new Rect(p.RectX, p.RectY, p.RectWidth, p.RectHeight),
                new Vector2(p.NormPivotX, p.NormPivotY),
                p.PixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            hdSprite.name = "ModHD_" + orig.name;

            entry.FrameSprites[orig] = hdSprite;
            OwnedHdSprites.Add(hdSprite);
            return hdSprite;
        }

        private static HdAtlasEntry TryLoadAtlas(string atlasName)
        {
            string dir = Path.Combine(Plugin.OverrideConfig.ModRootPath, "BattleSprites");
            string filePath = Path.Combine(dir, atlasName + ".png");
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(tex);
                    Plugin.Log.LogWarning("[BattleSpriteHD] Failed to decode PNG: " + filePath);
                    return null;
                }

                tex.name = "ModHD_" + atlasName;
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;

                HdAtlasEntry entry = new HdAtlasEntry { Texture = tex };
                AtlasCache[atlasName] = entry;

                string evicted = AtlasLru.Touch(atlasName);
                if (!string.IsNullOrEmpty(evicted))
                {
                    EvictAtlas(evicted);
                }

                if (Plugin.OverrideConfig.VerboseLogging.Value)
                {
                    Plugin.Log.LogInfo(string.Format(
                        "[BattleSpriteHD] Loaded HD battle atlas '{0}' ({1}x{2})",
                        atlasName,
                        tex.width,
                        tex.height));
                }

                return entry;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[BattleSpriteHD] Error loading '" + filePath + "': " + ex);
                return null;
            }
        }

        private static void EvictAtlas(string atlasName)
        {
            HdAtlasEntry old;
            if (!AtlasCache.TryGetValue(atlasName, out old))
            {
                return;
            }

            AtlasCache.Remove(atlasName);
            if (old != null)
            {
                foreach (KeyValuePair<Sprite, Sprite> kv in old.FrameSprites)
                {
                    if (kv.Value != null)
                    {
                        OwnedHdSprites.Remove(kv.Value);
                        UnityEngine.Object.Destroy(kv.Value);
                    }
                }
                old.FrameSprites.Clear();

                if (old.Texture != null)
                {
                    UnityEngine.Object.Destroy(old.Texture);
                }
            }
        }
    }

    internal sealed class BattleSpriteHdApplier : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Sprite _lastOrig;
        private Sprite _lastHd;

        public void Bind(SpriteRenderer renderer)
        {
            _renderer = renderer;
        }

        private void LateUpdate()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
                if (_renderer == null) return;
            }

            Sprite current = _renderer.sprite;
            if (current == null || ReferenceEquals(current, _lastHd) || BattleSpriteHdPatches.IsOwnedHdSprite(current))
            {
                return;
            }

            if (ReferenceEquals(current, _lastOrig) && _lastHd != null && _lastHd.texture != null)
            {
                _renderer.sprite = _lastHd;
                return;
            }

            Sprite hd = BattleSpriteHdPatches.ResolveHdSprite(current);
            if (hd != null)
            {
                _lastOrig = current;
                _lastHd = hd;
                _renderer.sprite = hd;
            }
        }
    }
}
