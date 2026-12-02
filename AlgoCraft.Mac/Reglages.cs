using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AlgoCraft.Mac
{
    /// <summary>Réglages conservés d'une session à l'autre (~/Library/Application Support/AlgoCraft/reglages-mac.json sur macOS).</summary>
    public sealed class Reglages
    {
        public bool Sombre { get; set; }
        public bool Anglais { get; set; }
        public double TaillePolice { get; set; } = 14;
        public string LangageTraduction { get; set; } = "Python";
        public List<string> Recents { get; set; } = new List<string>();

        private static string Chemin => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlgoCraft", "reglages-mac.json");

        public static Reglages Charger()
        {
            try
            {
                if (File.Exists(Chemin)) return JsonSerializer.Deserialize<Reglages>(File.ReadAllText(Chemin)) ?? new Reglages();
            }
            catch (Exception) { /* réglages illisibles : valeurs par défaut */ }
            return new Reglages();
        }

        public void Enregistrer()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
                File.WriteAllText(Chemin, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception) { /* pas bloquant */ }
        }

        public void AjouterRecent(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return;
            Recents.RemoveAll(c => string.Equals(c, chemin, StringComparison.Ordinal));
            Recents.Insert(0, chemin);
            if (Recents.Count > 10) Recents.RemoveRange(10, Recents.Count - 10);
        }
    }
}
