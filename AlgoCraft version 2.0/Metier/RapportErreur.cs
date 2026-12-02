using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5 — bouton « Signaler le problème » : prépare un rapport (version, système, fin du journal, erreur)
    /// et ouvre un ticket GitHub pré-rempli. Le rapport est aussi copié dans le presse-papiers, pour l'envoyer
    /// par courriel au professeur si GitHub n'est pas accessible. Aucune donnée n'est envoyée sans que
    /// l'utilisateur le voie : le ticket s'ouvre dans le navigateur, il peut le relire avant de l'envoyer.
    /// Le code de l'algorithme n'est jamais joint.
    /// </summary>
    public static class RapportErreur
    {
        public static string Construire(string action, Exception ex)
        {
            var sb = new StringBuilder();
            sb.AppendLine("### " + Libelles.Tr("Ce qui s'est passé", "What happened"));
            sb.AppendLine(Libelles.Tr("(Décrivez en une phrase ce que vous faisiez.)", "(Describe in one sentence what you were doing.)"));
            sb.AppendLine();
            sb.AppendLine("### " + Libelles.Tr("Environnement", "Environment"));
            sb.AppendLine($"- AlgoCraft {Application.ProductVersion}");
            sb.AppendLine($"- {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
            sb.AppendLine($"- .NET {Environment.Version}");
            sb.AppendLine($"- {Libelles.Tr("Langue", "Language")} : {(Libelles.Anglais ? "en" : "fr")}");
            if (!string.IsNullOrEmpty(action) || ex != null)
            {
                sb.AppendLine();
                sb.AppendLine("### " + Libelles.Tr("Erreur", "Error"));
                if (!string.IsNullOrEmpty(action)) sb.AppendLine(action);
                if (ex != null)
                {
                    sb.AppendLine("```");
                    sb.AppendLine($"{ex.GetType().FullName}: {ex.Message}");
                    sb.AppendLine(string.Join(Environment.NewLine, (ex.StackTrace ?? "").Split('\n').Take(15).Select(l => l.TrimEnd())));
                    sb.AppendLine("```");
                }
            }
            try
            {
                if (File.Exists(Journal.Chemin))
                {
                    var fin = File.ReadAllLines(Journal.Chemin).TakeLast(25);
                    sb.AppendLine();
                    sb.AppendLine("### " + Libelles.Tr("Fin du journal", "End of the log"));
                    sb.AppendLine("```");
                    foreach (var l in fin) sb.AppendLine(Anonymiser(l));
                    sb.AppendLine("```");
                }
            }
            catch (Exception) { /* journal illisible : le rapport part sans lui */ }
            return sb.ToString();
        }

        /// <summary>Remplace le dossier de l'utilisateur par « ~ » (le nom de session n'a rien à faire dans un ticket public).</summary>
        private static string Anonymiser(string ligne)
        {
            string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return string.IsNullOrEmpty(profil) ? ligne : ligne.Replace(profil, "~");
        }

        /// <summary>Copie le rapport et ouvre un ticket GitHub pré-rempli dans le navigateur.</summary>
        public static void Envoyer(IWin32Window proprietaire, string action, Exception ex)
        {
            string corps = Construire(action, ex);
            try { Clipboard.SetText(corps); } catch (Exception) { }
            string titre = ex != null ? $"[{Libelles.Tr("Erreur", "Error")}] {ex.GetType().Name}: {ex.Message}" : Libelles.Tr("[Problème] ", "[Issue] ");
            if (titre.Length > 120) titre = titre.Substring(0, 117) + "…";
            // Les navigateurs refusent les adresses trop longues : le corps est raccourci (il est complet dans le presse-papiers)
            string corpsUrl = corps.Length > 5000 ? corps.Substring(0, 5000) + "\n…" : corps;
            string url = $"https://github.com/{MiseAJour.Depot}/issues/new?title={Uri.EscapeDataString(titre)}&body={Uri.EscapeDataString(corpsUrl)}";
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                MessageBox.Show(proprietaire,
                    Libelles.Tr("Un ticket pré-rempli s'est ouvert dans votre navigateur : relisez-le puis cliquez sur « Submit ».\n\nLe rapport est aussi dans le presse-papiers (Ctrl+V) pour l'envoyer par courriel.",
                                "A pre-filled issue has opened in your browser: review it, then click “Submit”.\n\nThe report is also on the clipboard (Ctrl+V) to send it by e-mail."),
                    "AlgoCraft", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception e2)
            {
                Journal.Avertir("Ouverture du ticket", e2);
                MessageBox.Show(proprietaire,
                    Libelles.Tr("Le navigateur n'a pas pu s'ouvrir. Le rapport est dans le presse-papiers : collez-le (Ctrl+V) dans un courriel.",
                                "The browser could not be opened. The report is on the clipboard: paste it (Ctrl+V) into an e-mail."),
                    "AlgoCraft", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Boîte d'erreur avec le bouton « Signaler le problème » (Oui).</summary>
        public static void Proposer(IWin32Window proprietaire, string message, string action, Exception ex)
        {
            var r = MessageBox.Show(proprietaire,
                message + Libelles.Tr("\n\nVoulez-vous signaler ce problème aux développeurs ? (rien n'est envoyé sans votre accord)",
                                      "\n\nDo you want to report this problem to the developers? (nothing is sent without your consent)"),
                Libelles.Tr("AlgoCraft - Erreur", "AlgoCraft - Error"), MessageBoxButtons.YesNo, MessageBoxIcon.Error, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Yes) Envoyer(proprietaire, action, ex);
        }
    }
}
