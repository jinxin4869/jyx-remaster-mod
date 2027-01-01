using System;
using System.IO;
using System.Text;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Writes save files safely using a temp file + 1-generation .bak backup + replace
    /// instead of deleting the target file before writing (fixes vanilla SaveManager crash loss).
    /// </summary>
    public static class AtomicFileWriter
    {
        public static void WriteTextWithBackup(string targetPath, string content)
        {
            if (string.IsNullOrEmpty(targetPath))
            {
                throw new ArgumentException("Target path cannot be null or empty.", "targetPath");
            }

            string directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = targetPath + ".tmp";
            string backupPath = targetPath + ".bak";

            using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                writer.Write(content ?? string.Empty);
                writer.Flush();
            }

            if (File.Exists(targetPath))
            {
                try
                {
                    File.Replace(tempPath, targetPath, backupPath, true);
                    return;
                }
                catch (PlatformNotSupportedException)
                {
                    // Fallback below for environments without File.Replace support
                }
                catch (IOException)
                {
                    // Fallback below when backup/target volume semantics differ
                }

                try
                {
                    File.Copy(targetPath, backupPath, true);
                }
                catch
                {
                    // Best-effort backup
                }

                File.Delete(targetPath);
            }

            File.Move(tempPath, targetPath);
        }
    }
}
