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
        /// <summary>
        /// Dépôt public où sont publiées les versions (« Releases ») : le même que celui du bouton de téléchargement du site.
        /// Nom actuel du compte : GitHub redirige encore l'ancien nom (Zut17), mais n'importe qui pourrait le reprendre.
        /// </summary>
        public const string DepotVersions = "MZ-17/Site-AlgoCraft";
        public const string NomInstallateur = "Setup_AlgoCraft.exe";
        private const string Api = "https://api.github.com/repos/" + DepotVersions + "/releases/latest";
        public const string PageReleases = "https://github.com/" + DepotVersions + "/releases/latest";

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
            /// <summary>Empreinte SHA-256 donnée par GitHub (null si inconnue) : vérifiée après le téléchargement.</summary>
            public string Empreinte { get; init; }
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
            // GitHub limite cette adresse à 60 demandes par heure et par connexion : vite atteint dans une salle de classe
            if ((int)reponse.StatusCode is 403 or 429) return await ChercherParRedirectionAsync(annulation).ConfigureAwait(false);
            reponse.EnsureSuccessStatusCode();
            using var flux = await reponse.Content.ReadAsStreamAsync(annulation).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(flux, cancellationToken: annulation).ConfigureAwait(false);
            var racine = doc.RootElement;
            string Texte(string nom) => racine.TryGetProperty(nom, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

            string tag = Texte("tag_name"), nom = Texte("name");
            Version version = ExtraireVersion(tag) ?? ExtraireVersion(nom);

            string url = null, empreinte = null; long taille = 0;
            if (racine.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                var exes = assets.EnumerateArray()
                    .Select(a => (nom: a.GetProperty("name").GetString() ?? "", url: a.GetProperty("browser_download_url").GetString(),
                                  taille: a.TryGetProperty("size", out var s) ? s.GetInt64() : 0,
                                  empreinte: a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null))
                    .Where(a => a.nom.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(a => string.Equals(a.nom, NomInstallateur, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (exes.Count > 0) { url = exes[0].url; taille = exes[0].taille; empreinte = exes[0].empreinte; }
            }
            return new Publication
            {
                Version = version, Nom = string.IsNullOrWhiteSpace(nom) ? tag : nom, Notes = Texte("body") ?? "",
                UrlPage = Texte("html_url") ?? PageReleases, UrlInstallateur = url, Taille = taille,
                Empreinte = empreinte != null && empreinte.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? empreinte.Substring(7) : null
            };
        }

        /// <summary>
        /// « …/releases/latest/download/Setup_AlgoCraft.exe » redirige vers « …/releases/download/v5.2/Setup_AlgoCraft.exe » :
        /// la version se lit dans l'adresse, sans limite de demandes.
        /// </summary>
        private static async Task<Publication> ChercherParRedirectionAsync(CancellationToken annulation)
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AlgoCraft/" + Afficher(VersionActuelle));
            var adresse = new Uri($"{PageReleases}/download/{NomInstallateur}");
            for (int k = 0; k < 4; k++)
            {
                using var reponse = await client.GetAsync(adresse, HttpCompletionOption.ResponseHeadersRead, annulation).ConfigureAwait(false);
                if (reponse.Headers.Location == null) { reponse.EnsureSuccessStatusCode(); break; }
                adresse = new Uri(adresse, reponse.Headers.Location);
                var m = Regex.Match(adresse.AbsolutePath, "/releases/download/([^/]+)/");
                if (!m.Success) continue;
                string tag = Uri.UnescapeDataString(m.Groups[1].Value);
                return new Publication
                {
                    Version = ExtraireVersion(tag), Nom = tag, Notes = "", UrlPage = PageReleases, UrlInstallateur = adresse.AbsoluteUri
                };
            }
            throw new InvalidOperationException("Version introuvable sur GitHub.");
        }

        // ── Installation depuis l'application ────────────────────────────────

        /// <summary>AlgoCraft a été installé par son installateur (et non lancé depuis une archive ou Visual Studio).</summary>
        public static bool EstInstallee
        {
            get
            {
                try { return Directory.EnumerateFiles(AppContext.BaseDirectory, "unins*.exe").Any(); }
                catch (Exception ex) { Journal.Avertir("Recherche du programme de désinstallation", ex); return false; }
            }
        }

        /// <summary>
        /// Lance l'installateur téléchargé. Application installée : aucune question, seulement une barre de progression,
        /// au même endroit et avec les mêmes choix, puis AlgoCraft se rouvre (paramètre RELANCER, voir algocraft.iss).
        /// Sinon (archive, Visual Studio) : l'assistant habituel.
        /// </summary>
        public static void LancerInstallateur(string chemin)
        {
            var infos = new System.Diagnostics.ProcessStartInfo(chemin) { UseShellExecute = true };
            if (EstInstallee) infos.Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELANCER=1";
            System.Diagnostics.Process.Start(infos);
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
            if (p.Empreinte != null)
            {
                string calculee;
                using (var f = File.OpenRead(partiel))
                    calculee = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(f, annulation).ConfigureAwait(false));
                if (!string.Equals(calculee, p.Empreinte, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(partiel);
                    throw new InvalidOperationException(Libelles.Tr("le fichier téléchargé est incomplet ou modifié. Réessayez.", "the downloaded file is incomplete or altered. Try again."));
                }
            }
            if (File.Exists(chemin)) File.Delete(chemin);
            File.Move(partiel, chemin);
            return chemin;
        }
    }
}
