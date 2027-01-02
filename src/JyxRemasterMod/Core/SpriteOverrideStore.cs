using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using JyxRemasterMod.Logic;
using UnityEngine;

namespace JyxRemasterMod.Core
{
    /// <summary>
    /// Resolves and caches local PNG/JPG overrides as Unity Sprites with automatic fallback.
    /// Uses a 2-tier cache strategy for 32-bit process stability:
    /// - Persistent tier (UI/Skins, Icons, Items, UI/town): pinned with HideFlags.DontUnloadUnusedAsset.
    /// - Bounded LRU tier (Maps, BattleBg, CGs): caps simultaneous uncompressed RGBA32 backgrounds
    ///   and explicitly destroys evicted textures to prevent long-session 32-bit RAM accumulation.
    /// </summary>
    public sealed class SpriteOverrideStore
    {
        private static readonly string[] SupportedExtensions = { ".png", ".jpg", ".jpeg" };

        private readonly string _modRootPath;
        private readonly ManualLogSource _logger;
        private readonly bool _verbose;
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _missingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly LruEvictionTracker _largeTextureLru;

        public int OverrideHitCount { get; private set; }
        public int EvictionCount { get; private set; }

        public SpriteOverrideStore(string modRootPath, ManualLogSource logger, bool verbose, int largeTextureCapacity = 12)
        {
            _modRootPath = modRootPath;
            _logger = logger;
            _verbose = verbose;
            _largeTextureLru = new LruEvictionTracker(Math.Max(4, largeTextureCapacity), StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsLargeBackgroundKey(string normalizedKey)
        {
            return normalizedKey.StartsWith("Maps/", StringComparison.OrdinalIgnoreCase)
                || normalizedKey.StartsWith("BattleBg/", StringComparison.OrdinalIgnoreCase)
                || normalizedKey.StartsWith("CGs/", StringComparison.OrdinalIgnoreCase);
        }

        public void InvalidateKey(string relativePathWithoutExt)
        {
            if (string.IsNullOrEmpty(relativePathWithoutExt))
            {
                return;
            }

            string normalizedKey = relativePathWithoutExt.Replace('\\', '/').TrimStart('/');
            _cache.Remove(normalizedKey);
            _missingKeys.Remove(normalizedKey);
            if (IsLargeBackgroundKey(normalizedKey))
            {
                _largeTextureLru.Remove(normalizedKey);
            }
        }

        public bool TryGetSprite(string relativePathWithoutExt, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrEmpty(relativePathWithoutExt))
            {
                return false;
            }

            string normalizedKey = relativePathWithoutExt.Replace('\\', '/').TrimStart('/');
            bool isLarge = IsLargeBackgroundKey(normalizedKey);

            if (_cache.TryGetValue(normalizedKey, out sprite))
            {
                if (sprite != null && sprite.texture != null)
                {
                    if (isLarge)
                    {
                        _largeTextureLru.Touch(normalizedKey);
                    }
                    return true;
                }

                // Backing texture was unloaded; remove stale wrapper and reload cleanly
                _cache.Remove(normalizedKey);
                if (isLarge)
                {
                    _largeTextureLru.Remove(normalizedKey);
                }
            }

            if (_missingKeys.Contains(normalizedKey))
            {
                return false;
            }

            string filePath = FindOverrideFile(normalizedKey);
            if (filePath == null)
            {
                _missingKeys.Add(normalizedKey);
                return false;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(texture);
                    _logger.LogWarning("Failed to decode image override: " + filePath);
                    _missingKeys.Add(normalizedKey);
                    return false;
                }

                texture.name = "Mod_" + Path.GetFileNameWithoutExtension(filePath);
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;

                sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sprite.name = texture.name;

                // Keep persistent small UI/icon/item sprites immune to Resources.UnloadUnusedAssets
                if (!isLarge)
                {
                    texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
                else
                {
                    string evictedKey = _largeTextureLru.Touch(normalizedKey);
                    if (!string.IsNullOrEmpty(evictedKey))
                    {
                        EvictCachedSprite(evictedKey);
                    }
                }

                _cache[normalizedKey] = sprite;
                OverrideHitCount++;

                if (_verbose)
                {
                    _logger.LogInfo(string.Format(
                        "[SpriteOverride] Loaded '{0}' ({1}x{2}, tier={3}) <- {4}",
                        normalizedKey,
                        texture.width,
                        texture.height,
                        isLarge ? "LRU" : "Pinned",
                        filePath));
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error loading sprite override '" + filePath + "': " + ex);
                _missingKeys.Add(normalizedKey);
                return false;
            }
        }

        private void EvictCachedSprite(string key)
        {
            Sprite oldSprite;
            if (!_cache.TryGetValue(key, out oldSprite))
            {
                return;
            }

            _cache.Remove(key);
            EvictionCount++;

            if (oldSprite != null)
            {
                Texture2D oldTex = oldSprite.texture;
                UnityEngine.Object.Destroy(oldSprite);
                if (oldTex != null)
                {
                    UnityEngine.Object.Destroy(oldTex);
                }
            }
        }

        private string FindOverrideFile(string normalizedKey)
        {
            string basePath = Path.Combine(_modRootPath, normalizedKey.Replace('/', Path.DirectorySeparatorChar));
            for (int i = 0; i < SupportedExtensions.Length; i++)
            {
                string candidate = basePath + SupportedExtensions[i];
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
