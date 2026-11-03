using System;
using System.IO;

namespace Services
{
    public enum NiveauLog { Info, Warning, Error }

    public static class ErrorLogger
    {
        private static readonly string LogFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlgoCraft", "logs", "algocraft.log");

        public static void LogError(string message, Exception ex = null)
        {
            Ecrire(NiveauLog.Error, message, ex);
        }

        public static void LogWarning(string message, Exception ex = null)
        {
            Ecrire(NiveauLog.Warning, message, ex);
        }

        public static void LogInfo(string message)
        {
            Ecrire(NiveauLog.Info, message);
        }

        private static void Ecrire(NiveauLog niveau, string message, Exception ex = null)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogFilePath));

                string prefixe = niveau.ToString().ToUpper().PadRight(7);
                string entree = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{prefixe}] {message}";
                if (ex != null)
                    entree += $"\n  Exception : {ex.GetType().Name}: {ex.Message}\n  Stack     : {ex.StackTrace}";

                File.AppendAllText(LogFilePath, entree + "\n" + new string('-', 60) + "\n");
                System.Diagnostics.Debug.WriteLine(entree);
            }
            catch (Exception logEx)
            {
                System.Diagnostics.Debug.WriteLine($"[LOGGER] Échec écriture log: {logEx.Message}");
                System.Diagnostics.Debug.WriteLine($"[LOGGER] Message original [{niveau}]: {message}");
                if (ex != null)
                    System.Diagnostics.Debug.WriteLine($"[LOGGER] Exception originale: {ex.Message}");
            }
        }
    }
}
