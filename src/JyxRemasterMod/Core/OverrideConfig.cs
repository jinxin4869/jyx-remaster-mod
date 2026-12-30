using System.IO;
using BepInEx.Configuration;

namespace JyxRemasterMod.Core
{
    public sealed class OverrideConfig
    {
        public ConfigEntry<bool> EnableGraphicOverrides { get; }
        public ConfigEntry<bool> EnableXmlOverrides { get; }
        public ConfigEntry<bool> ForceLocalXmlBundle { get; }
        public ConfigEntry<bool> VerboseLogging { get; }
        public ConfigEntry<string> ModFolderName { get; }

        public string ModRootPath { get; }

        public OverrideConfig(ConfigFile config, string gameRootPath)
        {
            EnableGraphicOverrides = config.Bind(
                "Graphics",
                "EnableGraphicOverrides",
                true,
                "Load replacement PNG/JPG sprites from the Mod folder when present, falling back to original assets otherwise.");

            EnableXmlOverrides = config.Bind(
                "Data",
                "EnableXmlOverrides",
                true,
                "Load replacement UTF-8 XML files from Mod/Scripts when present.");

            ForceLocalXmlBundle = config.Bind(
                "Data",
                "ForceLocalXmlBundle",
                true,
                "Load the base xml AssetBundle from local StreamingAssets/xml instead of a remote HTTP URL.");

            VerboseLogging = config.Bind(
                "Diagnostics",
                "VerboseLogging",
                true,
                "Log every asset override hit to BepInEx/LogOutput.log.");

            ModFolderName = config.Bind(
                "Paths",
                "ModFolderName",
                "Mod",
                "Folder name relative to the game executable directory containing override assets.");

            ModRootPath = Path.Combine(gameRootPath, ModFolderName.Value);
        }
    }
}
