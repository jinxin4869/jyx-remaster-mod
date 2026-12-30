using System;
using System.IO;
using System.Text;
using BepInEx.Logging;

namespace JyxRemasterMod.Core
{
    /// <summary>
    /// Resolves local UTF-8 XML overrides from Mod/Scripts when available.
    /// </summary>
    public sealed class XmlOverrideStore
    {
        private readonly string _scriptsDir;
        private readonly ManualLogSource _logger;
        private readonly bool _verbose;

        public XmlOverrideStore(string modRootPath, ManualLogSource logger, bool verbose)
        {
            _scriptsDir = Path.Combine(modRootPath, "Scripts");
            _logger = logger;
            _verbose = verbose;
        }

        public bool TryReadXml(string xmlNameWithoutExt, out string content)
        {
            content = null;
            if (string.IsNullOrEmpty(xmlNameWithoutExt))
            {
                return false;
            }

            string cleanName = xmlNameWithoutExt.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                ? xmlNameWithoutExt
                : xmlNameWithoutExt + ".xml";

            string filePath = Path.Combine(_scriptsDir, cleanName);
            if (!File.Exists(filePath))
            {
                return false;
            }

            try
            {
                content = File.ReadAllText(filePath, Encoding.UTF8);
                if (_verbose)
                {
                    _logger.LogInfo("[XmlOverride] Loaded '" + cleanName + "' <- " + filePath);
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error reading XML override '" + filePath + "': " + ex);
                return false;
            }
        }
    }
}
