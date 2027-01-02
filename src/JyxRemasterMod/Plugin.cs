using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using JyxRemasterMod.Core;

namespace JyxRemasterMod
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.jyx.remaster";
        public const string PluginName = "JyxRemasterMod";
        public const string PluginVersion = "0.9.21";

        internal static ManualLogSource Log { get; private set; }
        internal static OverrideConfig OverrideConfig { get; private set; }
        internal static SpriteOverrideStore SpriteStore { get; private set; }
        internal static XmlOverrideStore XmlStore { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            OverrideConfig = new OverrideConfig(Config, Paths.GameRootPath);
            SpriteStore = new SpriteOverrideStore(
                OverrideConfig.ModRootPath,
                Log,
                OverrideConfig.VerboseLogging.Value,
                OverrideConfig.LargeTextureCacheCapacity.Value);
            XmlStore = new XmlOverrideStore(
                OverrideConfig.ModRootPath,
                Log,
                OverrideConfig.VerboseLogging.Value);

            EnsureModDirectories(OverrideConfig.ModRootPath);

            _harmony = new Harmony(PluginGuid);
            int totalClasses;
            int patchedClasses = HarmonyPatchLoader.PatchAllIsolated(
                _harmony,
                Assembly.GetExecutingAssembly(),
                Log,
                out totalClasses);

            Log.LogInfo(string.Format(
                "{0} v{1} initialized ({2}/{3} patch classes). Mod root: {4}",
                PluginName,
                PluginVersion,
                patchedClasses,
                totalClasses,
                OverrideConfig.ModRootPath));
        }

        private void OnDestroy()
        {
            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
            }
        }

        private static void EnsureModDirectories(string modRoot)
        {
            string[] subDirs =
            {
                "Maps",
                "BattleBg",
                "BattleSprites",
                "CGs",
                "Heads",
                "Icons",
                "Items",
                "UI/Skins",
                "Scripts"
            };

            Directory.CreateDirectory(modRoot);
            for (int i = 0; i < subDirs.Length; i++)
            {
                Directory.CreateDirectory(Path.Combine(modRoot, subDirs[i]));
            }
        }
    }
}
