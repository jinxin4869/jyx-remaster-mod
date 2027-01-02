using System;
using System.Collections.Generic;
using System.Text;

namespace JyxRemasterMod.Logic
{
    public sealed class PortraitVariantGroup
    {
        public string BaseKey { get; }
        public string[] VariantRelativePaths { get; }

        public PortraitVariantGroup(string baseKey, string[] variantRelativePaths)
        {
            BaseKey = baseKey ?? string.Empty;
            VariantRelativePaths = variantRelativePaths ?? new string[0];
        }

        public int VariantCount
        {
            get { return VariantRelativePaths.Length; }
        }
    }

    /// <summary>
    /// Pure, Unity-independent multi-variant portrait resolver and persistence serializer.
    /// Automatically detects base portrait files (&lt;key&gt;.png) and alternate versions
    /// (&lt;key&gt;_v2.png, &lt;key&gt;_v3.png, ...) inside Mod/Heads/ for any NPC, hero, or companion.
    /// </summary>
    public static class PortraitVariantCatalog
    {
        private const string HeadsPrefix = "Heads/";

        private static readonly Dictionary<string, string> KnownModDisplayNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "mod_yaoji", "瑶姬（玄火教圣女）" },
                { "mod_xuanli", "玄离（玄火教主）" },
                { "mod_liuxiong", "刘雄（六扇门总捕头）" },
                { "mod_lengwuqing", "冷无情（六扇门神捕）" }
            };

        /// <summary>
        /// Splits a head filename (without extension) into its canonical base key and 1-based variant number.
        /// Example: "mod_yaoji" -> ("mod_yaoji", 1), "mod_yaoji_v2" -> ("mod_yaoji", 2).
        /// </summary>
        public static bool TryParseVariantFileName(string fileNameWithoutExt, out string baseKey, out int variantNumber)
        {
            baseKey = string.Empty;
            variantNumber = 1;
            if (string.IsNullOrEmpty(fileNameWithoutExt))
            {
                return false;
            }

            int idx = fileNameWithoutExt.LastIndexOf("_v", StringComparison.OrdinalIgnoreCase);
            if (idx > 0 && idx + 2 < fileNameWithoutExt.Length)
            {
                string numPart = fileNameWithoutExt.Substring(idx + 2);
                int parsed;
                if (int.TryParse(numPart, out parsed) && parsed >= 2)
                {
                    baseKey = fileNameWithoutExt.Substring(0, idx);
                    variantNumber = parsed;
                    return true;
                }
            }

            baseKey = fileNameWithoutExt;
            variantNumber = 1;
            return true;
        }

        /// <summary>
        /// Groups scanned Mod/Heads filenames (without extension) and returns only characters
        /// that have 2 or more portrait variants, ordered by variant number ascending.
        /// </summary>
        public static PortraitVariantGroup[] BuildMultiVariantGroups(IEnumerable<string> headFileNamesWithoutExt)
        {
            if (headFileNamesWithoutExt == null)
            {
                return new PortraitVariantGroup[0];
            }

            Dictionary<string, SortedDictionary<int, string>> grouped =
                new Dictionary<string, SortedDictionary<int, string>>(StringComparer.OrdinalIgnoreCase);

            foreach (string rawName in headFileNamesWithoutExt)
            {
                if (string.IsNullOrEmpty(rawName)) continue;

                string baseKey;
                int version;
                if (!TryParseVariantFileName(rawName, out baseKey, out version)) continue;

                SortedDictionary<int, string> map;
                if (!grouped.TryGetValue(baseKey, out map))
                {
                    map = new SortedDictionary<int, string>();
                    grouped[baseKey] = map;
                }

                if (!map.ContainsKey(version))
                {
                    map[version] = HeadsPrefix + rawName;
                }
            }

            List<PortraitVariantGroup> result = new List<PortraitVariantGroup>();
            foreach (KeyValuePair<string, SortedDictionary<int, string>> kv in grouped)
            {
                if (kv.Value.Count < 2) continue;

                string[] paths = new string[kv.Value.Count];
                int i = 0;
                foreach (KeyValuePair<int, string> vkv in kv.Value)
                {
                    paths[i++] = vkv.Value;
                }
                result.Add(new PortraitVariantGroup(kv.Key, paths));
            }

            result.Sort((a, b) => string.Compare(a.BaseKey, b.BaseKey, StringComparison.OrdinalIgnoreCase));
            return result.ToArray();
        }

        /// <summary>
        /// Resolves a Resource.GetImage relative path (e.g. "Heads/mod_yaoji") to the currently selected
        /// variant relative path (e.g. "Heads/mod_yaoji_v2"). Non-head paths pass through unchanged.
        /// </summary>
        public static string ResolveEffectiveRelativePath(
            string requestedRelativePath,
            Func<string, string[]> getVariantPaths,
            Func<string, int> getSelectedIndex)
        {
            if (string.IsNullOrEmpty(requestedRelativePath) || getVariantPaths == null || getSelectedIndex == null)
            {
                return requestedRelativePath;
            }

            string normalized = requestedRelativePath.Replace('\\', '/').TrimStart('/');
            if (!normalized.StartsWith(HeadsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return requestedRelativePath;
            }

            string filePart = normalized.Substring(HeadsPrefix.Length);
            if (string.IsNullOrEmpty(filePart) || filePart.IndexOf('/') >= 0)
            {
                return requestedRelativePath;
            }

            string baseKey;
            int requestedVer;
            if (!TryParseVariantFileName(filePart, out baseKey, out requestedVer))
            {
                return requestedRelativePath;
            }

            // If caller explicitly asked for a specific _vN variant (e.g. gallery thumbnail), honor it verbatim
            if (requestedVer >= 2)
            {
                return requestedRelativePath;
            }

            string[] variants = getVariantPaths(baseKey);
            if (variants == null || variants.Length < 2)
            {
                return requestedRelativePath;
            }

            int idx = ClampVariantIndex(getSelectedIndex(baseKey), variants.Length);
            return variants[idx];
        }

        public static int ClampVariantIndex(int index, int count)
        {
            if (count <= 0) return 0;
            if (index < 0) return 0;
            if (index >= count) return count - 1;
            return index;
        }

        public static int CycleVariantIndex(int currentIndex, int count, int delta = 1)
        {
            if (count <= 1) return 0;
            int next = (currentIndex + delta) % count;
            if (next < 0) next += count;
            return next;
        }

        public static string FormatVariantBadge(int index, int count)
        {
            int displayNum = ClampVariantIndex(index, Math.Max(1, count)) + 1;
            if (displayNum == 1) return string.Format("版1（工笔） {0}/{1}", displayNum, count);
            if (displayNum == 2) return string.Format("版2（鲜明） {0}/{1}", displayNum, count);
            return string.Format("版{0} {0}/{1}", displayNum, count);
        }

        public static string TryGetKnownModDisplayName(string baseKey)
        {
            if (string.IsNullOrEmpty(baseKey)) return null;
            string name;
            return KnownModDisplayNames.TryGetValue(baseKey, out name) ? name : null;
        }

        public static string SerializeSelections(IDictionary<string, int> selections)
        {
            if (selections == null || selections.Count == 0)
            {
                return string.Empty;
            }

            List<string> keys = new List<string>(selections.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                int idx = selections[key];
                if (!string.IsNullOrEmpty(key) && idx > 0)
                {
                    sb.Append(key);
                    sb.Append('=');
                    sb.Append(idx);
                    sb.Append('\n');
                }
            }
            return sb.ToString();
        }

        public static Dictionary<string, int> ParseSelections(string content)
        {
            Dictionary<string, int> map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(content))
            {
                return map;
            }

            string[] lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                int eq = line.IndexOf('=');
                if (eq <= 0 || eq >= line.Length - 1) continue;

                string key = line.Substring(0, eq).Trim();
                string valStr = line.Substring(eq + 1).Trim();
                int idx;
                if (!string.IsNullOrEmpty(key) && int.TryParse(valStr, out idx) && idx >= 0)
                {
                    map[key] = idx;
                }
            }

            return map;
        }
    }
}
