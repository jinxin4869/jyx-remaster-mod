using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure, Unity-independent save-slot clamping and GlobalData union/max merge logic.
    /// Ensures Save/global_backup.xml can safely restore achievements, skill max levels,
    /// and cumulative progress across PCs without ever downgrading existing live data.
    /// </summary>
    public static class GlobalDataMergeLogic
    {
        public const int MinSaveSlots = 6;
        public const int DefaultSaveSlots = 24;
        public const int MaxSaveSlots = 50;

        private static readonly HashSet<string> MonotonicMaxIntKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "max_round",
                "end_count",
                "dead",
                "save",
                "total_kill",
                "yuanbao",
                "zhenlongqiju"
            };

        public static int ClampSaveSlotCount(int configuredSlots)
        {
            if (configuredSlots < MinSaveSlots) return MinSaveSlots;
            if (configuredSlots > MaxSaveSlots) return MaxSaveSlots;
            return configuredSlots;
        }

        public static bool MergeGlobalData(
            IList<string> targetNicks,
            IDictionary<string, string> targetKeyValues,
            IDictionary<string, int> targetSkillMaxLevels,
            IEnumerable<string> backupNicks,
            IDictionary<string, string> backupKeyValues,
            IDictionary<string, int> backupSkillMaxLevels)
        {
            bool changed = false;

            if (targetNicks != null && backupNicks != null)
            {
                HashSet<string> existing = new HashSet<string>(targetNicks, StringComparer.Ordinal);
                foreach (string nick in backupNicks)
                {
                    if (!string.IsNullOrEmpty(nick) && existing.Add(nick))
                    {
                        targetNicks.Add(nick);
                        changed = true;
                    }
                }
            }

            if (targetSkillMaxLevels != null && backupSkillMaxLevels != null)
            {
                foreach (KeyValuePair<string, int> kv in backupSkillMaxLevels)
                {
                    if (string.IsNullOrEmpty(kv.Key) || kv.Value <= 0) continue;
                    int incoming = Math.Min(20, kv.Value);
                    int current;
                    if (!targetSkillMaxLevels.TryGetValue(kv.Key, out current) || incoming > current)
                    {
                        targetSkillMaxLevels[kv.Key] = incoming;
                        changed = true;
                    }
                }
            }

            if (targetKeyValues != null && backupKeyValues != null)
            {
                foreach (KeyValuePair<string, string> kv in backupKeyValues)
                {
                    if (string.IsNullOrEmpty(kv.Key) || kv.Value == null) continue;

                    string curVal;
                    if (!targetKeyValues.TryGetValue(kv.Key, out curVal))
                    {
                        targetKeyValues[kv.Key] = kv.Value;
                        changed = true;
                    }
                    else if (MonotonicMaxIntKeys.Contains(kv.Key))
                    {
                        int curNum;
                        int inNum;
                        if (int.TryParse(curVal, out curNum) && int.TryParse(kv.Value, out inNum) && inNum > curNum)
                        {
                            targetKeyValues[kv.Key] = inNum.ToString();
                            changed = true;
                        }
                    }
                }
            }

            return changed;
        }
    }
}
