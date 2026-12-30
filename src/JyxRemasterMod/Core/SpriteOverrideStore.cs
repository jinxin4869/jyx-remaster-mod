using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace JyxRemasterMod.Core
{
    /// <summary>
    /// Resolves and caches local PNG/JPG overrides as Unity Sprites with automatic fallback.
    /// </summary>
    public sealed class SpriteOverrideStore
    {
        private static readonly string[] SupportedExtensions = { ".png", ".jpg", ".jpeg" };

        private readonly string _modRootPath;
        private readonly ManualLogSource _logger;
        private readonly bool _verbose;
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _missingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int OverrideHitCount { get; private set; }

        public SpriteOverrideStore(string modRootPath, ManualLogSource logger, bool verbose)
        {
            _modRootPath = modRootPath;
            _logger = logger;
            _verbose = verbose;
        }

        public bool TryGetSprite(string relativePathWithoutExt, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrEmpty(relativePathWithoutExt))
            {
                return false;
            }

            string normalizedKey = relativePathWithoutExt.Replace('\\', '/').TrimStart('/');
            if (_cache.TryGetValue(normalizedKey, out sprite))
            {
                if (sprite != null)
                {
                    return true;
                }
                _cache.Remove(normalizedKey);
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

                _cache[normalizedKey] = sprite;
                OverrideHitCount++;

                if (_verbose)
                {
                    _logger.LogInfo(string.Format(
                        "[SpriteOverride] Loaded '{0}' ({1}x{2}) <- {3}",
                        normalizedKey,
                        texture.width,
                        texture.height,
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
