using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Vérifie sur GitHub (dernière « Release » du dépôt) si une version plus récente d'AlgoCraft existe,
    /// et télécharge son installateur. Le numéro de la version installée est celui de l'assemblage
    /// (Properties\AssemblyInfo.cs) : à chaque nouvelle Release, augmentez-le et nommez la Release avec le même numéro.
    /// </summary>
    public static class MiseAJour
    {
        public const string Depot = "Zut17/AlgoCraft";
        public const string NomInstallateur = "Setup_AlgoCraft.exe";
        private const string Api = "https://api.github.com/repos/" + Depot + "/releases/latest";
        public const string PageReleases = "https://github.com/" + Depot + "/releases/latest";

        /// <summary>Version installée (Majeur.Mineur[.Build]).</summary>
        public static Version VersionActuelle
        {
            get
            {
                var v = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(1, 0);
                return v.Build > 0 ? new Version(v.Major, v.Minor, v.Build) : new Version(v.Major, v.Minor);
            }
        }

        public static string Afficher(Version v) => v == null ? "?" : v.Build > 0 ? $"{v.Major}.{v.Minor}.{v.Build}" : $"{v.Major}.{v.Minor}";

        public sealed class Publication
        {
            public Version Version { get; init; }
            public string Nom { get; init; }
            public string Notes { get; init; }
            public string UrlPage { get; init; }
            public string UrlInstallateur { get; init; }
            public long Taille { get; init; }
            public bool EstPlusRecente => Version != null && Version > VersionActuelle;
        }

        private static readonly HttpClient Client = CreerClient();

        private static HttpClient CreerClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("AlgoCraft/" + Afficher(VersionActuelle));
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return c;
        }

        /// <summary>Dernière publication sur GitHub (lève une exception si le réseau ou GitHub ne répond pas).</summary>
        public static async Task<Publication> ChercherAsync(CancellationToken annulation = default)
        {
            using var reponse = await Client.GetAsync(Api, annulation).ConfigureAwait(false);
            reponse.EnsureSuccessStatusCode();
            using var flux = await reponse.Content.ReadAsStreamAsync(annulation).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(flux, cancellationToken: annulation).ConfigureAwait(false);
            var racine = doc.RootElement;
            string Texte(string nom) => racine.TryGetProperty(nom, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

            string tag = Texte("tag_name"), nom = Texte("name");
            Version version = ExtraireVersion(tag) ?? ExtraireVersion(nom);

            string url = null; long taille = 0;
            if (racine.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                var exes = assets.EnumerateArray()
                    .Select(a => (nom: a.GetProperty("name").GetString() ?? "", url: a.GetProperty("browser_download_url").GetString(),
                                  taille: a.TryGetProperty("size", out var s) ? s.GetInt64() : 0))
                    .Where(a => a.nom.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(a => string.Equals(a.nom, NomInstallateur, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (exes.Count > 0) { url = exes[0].url; taille = exes[0].taille; }
            }
            return new Publication
            {
                Version = version, Nom = string.IsNullOrWhiteSpace(nom) ? tag : nom, Notes = Texte("body") ?? "",
                UrlPage = Texte("html_url") ?? PageReleases, UrlInstallateur = url, Taille = taille
            };
        }

        /// <summary>« v4.12 », « AlgoCraft 4.12.1 » → 4.12 / 4.12.1 ; null si aucun numéro.</summary>
        public static Version ExtraireVersion(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return null;
            var m = Regex.Match(texte, @"(\d+)\.(\d+)(?:\.(\d+))?");
            if (!m.Success) return null;
            int a = int.Parse(m.Groups[1].Value), b = int.Parse(m.Groups[2].Value);
            return m.Groups[3].Success ? new Version(a, b, int.Parse(m.Groups[3].Value)) : new Version(a, b);
        }

        /// <summary>Télécharge l'installateur dans le dossier temporaire ; renvoie son chemin.</summary>
        public static async Task<string> TelechargerAsync(Publication p, IProgress<double> progression, CancellationToken annulation)
        {
            if (p?.UrlInstallateur == null) throw new InvalidOperationException("Aucun installateur dans cette publication.");
            string dossier = Path.Combine(Path.GetTempPath(), "AlgoCraft");
            Directory.CreateDirectory(dossier);
            string chemin = Path.Combine(dossier, $"Setup_AlgoCraft-{Afficher(p.Version)}.exe");
            string partiel = chemin + ".part";

            using (var reponse = await Client.GetAsync(p.UrlInstallateur, HttpCompletionOption.ResponseHeadersRead, annulation).ConfigureAwait(false))
            {
                reponse.EnsureSuccessStatusCode();
                long total = reponse.Content.Headers.ContentLength ?? p.Taille;
                using var source = await reponse.Content.ReadAsStreamAsync(annulation).ConfigureAwait(false);
                using var cible = File.Create(partiel);
                var tampon = new byte[81920];
                long lu = 0;
                int n;
                while ((n = await source.ReadAsync(tampon, 0, tampon.Length, annulation).ConfigureAwait(false)) > 0)
                {
                    await cible.WriteAsync(tampon, 0, n, annulation).ConfigureAwait(false);
                    lu += n;
                    if (total > 0) progression?.Report((double)lu / total);
                }
            }
            if (File.Exists(chemin)) File.Delete(chemin);
            File.Move(partiel, chemin);
            return chemin;
        }
    }
}
