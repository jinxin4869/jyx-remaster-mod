using System;
using System.Collections.Generic;
using System.IO;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Services
{
    /// <summary>
    /// Runtime manager for multi-variant portraits in Mod/Heads/.
    /// Discovers &lt;key&gt;.png + &lt;key&gt;_v2.png... automatically, persists per-character
    /// selections in Mod/portrait_variants.txt, and resolves active paths for Resource.GetImage.
    /// </summary>
    internal static class PortraitVariantService
    {
        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

        private static bool _initialized;
        private static PortraitVariantGroup[] _groups = new PortraitVariantGroup[0];
        private static readonly Dictionary<string, PortraitVariantGroup> GroupByKey =
            new Dictionary<string, PortraitVariantGroup>(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, int> _selections =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private static string GetPrefsFilePath()
        {
            if (Plugin.OverrideConfig == null || string.IsNullOrEmpty(Plugin.OverrideConfig.ModRootPath))
            {
                return null;
            }
            return Path.Combine(Plugin.OverrideConfig.ModRootPath, "portrait_variants.txt");
        }

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            LoadSelections();
            RescanHeadsFolder();
        }

        public static void RescanHeadsFolder()
        {
            GroupByKey.Clear();
            _groups = new PortraitVariantGroup[0];

            if (Plugin.OverrideConfig == null || string.IsNullOrEmpty(Plugin.OverrideConfig.ModRootPath))
            {
                return;
            }

            string headsDir = Path.Combine(Plugin.OverrideConfig.ModRootPath, "Heads");
            if (!Directory.Exists(headsDir))
            {
                return;
            }

            try
            {
                string[] files = Directory.GetFiles(headsDir);
                List<string> names = new List<string>(files.Length);
                for (int i = 0; i < files.Length; i++)
                {
                    string ext = Path.GetExtension(files[i]);
                    if (!IsSupportedImageExtension(ext)) continue;
                    string stem = Path.GetFileNameWithoutExtension(files[i]);
                    if (!string.IsNullOrEmpty(stem))
                    {
                        names.Add(stem);
                    }
                }

                _groups = PortraitVariantCatalog.BuildMultiVariantGroups(names);
                for (int i = 0; i < _groups.Length; i++)
                {
                    GroupByKey[_groups[i].BaseKey] = _groups[i];
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[PortraitVariants] Failed to scan Mod/Heads: " + ex.Message);
                }
            }
        }

        public static PortraitVariantGroup[] GetMultiVariantGroups(bool rescan = false)
        {
            EnsureInitialized();
            if (rescan)
            {
                RescanHeadsFolder();
            }
            return _groups;
        }

        public static bool TryGetGroup(string baseKey, out PortraitVariantGroup group)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(baseKey))
            {
                group = null;
                return false;
            }
            return GroupByKey.TryGetValue(baseKey, out group);
        }

        public static int GetSelectedIndex(string baseKey)
        {
            EnsureInitialized();
            PortraitVariantGroup group;
            if (string.IsNullOrEmpty(baseKey) || !GroupByKey.TryGetValue(baseKey, out group))
            {
                return 0;
            }

            int idx;
            return _selections.TryGetValue(baseKey, out idx)
                ? PortraitVariantCatalog.ClampVariantIndex(idx, group.VariantCount)
                : 0;
        }

        public static int SetSelectedIndex(string baseKey, int index)
        {
            EnsureInitialized();
            PortraitVariantGroup group;
            if (string.IsNullOrEmpty(baseKey) || !GroupByKey.TryGetValue(baseKey, out group))
            {
                return 0;
            }

            int clamped = PortraitVariantCatalog.ClampVariantIndex(index, group.VariantCount);
            if (clamped == 0)
            {
                _selections.Remove(baseKey);
            }
            else
            {
                _selections[baseKey] = clamped;
            }

            SaveSelections();
            InvalidateGroupSprites(group);
            return clamped;
        }

        public static int CycleVariant(string baseKey, int delta = 1)
        {
            EnsureInitialized();
            PortraitVariantGroup group;
            if (string.IsNullOrEmpty(baseKey) || !GroupByKey.TryGetValue(baseKey, out group))
            {
                return 0;
            }

            int cur = GetSelectedIndex(baseKey);
            int next = PortraitVariantCatalog.CycleVariantIndex(cur, group.VariantCount, delta);
            return SetSelectedIndex(baseKey, next);
        }

        public static void SetAllToVariantIndex(int targetIndex)
        {
            EnsureInitialized();
            for (int i = 0; i < _groups.Length; i++)
            {
                PortraitVariantGroup g = _groups[i];
                int clamped = PortraitVariantCatalog.ClampVariantIndex(targetIndex, g.VariantCount);
                if (clamped == 0)
                {
                    _selections.Remove(g.BaseKey);
                }
                else
                {
                    _selections[g.BaseKey] = clamped;
                }
                InvalidateGroupSprites(g);
            }
            SaveSelections();
        }

        public static string ResolveRelativePath(string requestedRelativePath)
        {
            EnsureInitialized();
            if (_groups.Length == 0)
            {
                return requestedRelativePath;
            }

            return PortraitVariantCatalog.ResolveEffectiveRelativePath(
                requestedRelativePath,
                delegate(string baseKey)
                {
                    PortraitVariantGroup g;
                    return GroupByKey.TryGetValue(baseKey, out g) ? g.VariantRelativePaths : null;
                },
                GetSelectedIndex);
        }

        public static string ResolveDisplayName(string baseKey)
        {
            string known = PortraitVariantCatalog.TryGetKnownModDisplayName(baseKey);
            if (!string.IsNullOrEmpty(known))
            {
                return known;
            }

            try
            {
                string expectedPath = "Heads/" + baseKey;
                foreach (Resource res in ResourceManager.GetAll<Resource>())
                {
                    if (res == null || string.IsNullOrEmpty(res.Key) || string.IsNullOrEmpty(res.Value)) continue;
                    if (!res.Key.StartsWith("头像.", StringComparison.Ordinal)) continue;

                    string valNoExt = res.Value.Split('.')[0].Replace('\\', '/');
                    if (string.Equals(valNoExt, expectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return res.Key.Substring("头像.".Length);
                    }
                }
            }
            catch
            {
                // Safe fallback if ResourceManager is not ready yet
            }

            return baseKey;
        }

        public static bool TryExtractHeadBaseKeyFromRole(Role role, out string baseKey)
        {
            baseKey = null;
            if (role == null || string.IsNullOrEmpty(role.Head))
            {
                return false;
            }

            try
            {
                Resource res = ResourceManager.Get<Resource>(role.Head);
                if (res == null || string.IsNullOrEmpty(res.Value))
                {
                    return false;
                }

                string rel = res.Value.Split('.')[0].Replace('\\', '/').TrimStart('/');
                if (!rel.StartsWith("Heads/", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string stem = rel.Substring("Heads/".Length);
                int ver;
                return PortraitVariantCatalog.TryParseVariantFileName(stem, out baseKey, out ver);
            }
            catch
            {
                return false;
            }
        }

        private static void InvalidateGroupSprites(PortraitVariantGroup group)
        {
            if (Plugin.SpriteStore == null || group == null) return;
            Plugin.SpriteStore.InvalidateKey("Heads/" + group.BaseKey);
            for (int i = 0; i < group.VariantRelativePaths.Length; i++)
            {
                Plugin.SpriteStore.InvalidateKey(group.VariantRelativePaths[i]);
            }
        }

        private static void LoadSelections()
        {
            string path = GetPrefsFilePath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _selections = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                return;
            }

            try
            {
                string content = File.ReadAllText(path);
                _selections = PortraitVariantCatalog.ParseSelections(content);
            }
            catch (Exception ex)
            {
                _selections = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[PortraitVariants] Failed to load preferences: " + ex.Message);
                }
            }
        }

        private static void SaveSelections()
        {
            string path = GetPrefsFilePath();
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                string content = PortraitVariantCatalog.SerializeSelections(_selections);
                AtomicFileWriter.WriteTextWithBackup(path, content);
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[PortraitVariants] Failed to save preferences: " + ex.Message);
                }
            }
        }

        private static bool IsSupportedImageExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext)) return false;
            for (int i = 0; i < ImageExtensions.Length; i++)
            {
                if (string.Equals(ext, ImageExtensions[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
