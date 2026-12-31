using System.IO;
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
        public const string PluginVersion = "0.3.2";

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
                OverrideConfig.VerboseLogging.Value);
            XmlStore = new XmlOverrideStore(
                OverrideConfig.ModRootPath,
                Log,
                OverrideConfig.VerboseLogging.Value);

            EnsureModDirectories(OverrideConfig.ModRootPath);

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();

            Log.LogInfo(string.Format(
                "{0} v{1} initialized. Mod root: {2}",
                PluginName,
                PluginVersion,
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
                "CGs",
                "Heads",
                "Icons",
                "Items",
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
