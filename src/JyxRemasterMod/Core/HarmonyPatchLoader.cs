using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace JyxRemasterMod.Core
{
    /// <summary>
    /// Applies every [HarmonyPatch]-attributed type in an assembly individually
    /// so a failure in one patch class never aborts unrelated modules.
    /// </summary>
    internal static class HarmonyPatchLoader
    {
        public static int PatchAllIsolated(Harmony harmony, Assembly assembly, ManualLogSource log, out int totalClasses)
        {
            int patchedClasses = 0;
            totalClasses = 0;

            Type[] types = assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Type type = types[i];
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0)
                {
                    continue;
                }

                totalClasses++;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                    patchedClasses++;
                }
                catch (Exception ex)
                {
                    if (log != null)
                    {
                        log.LogError(string.Format("[Harmony] Failed to patch class {0}: {1}", type.FullName, ex));
                    }
                }
            }

            return patchedClasses;
        }
    }
}
