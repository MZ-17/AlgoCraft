using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Icônes vectorielles (police Codicons de VS Code embarquée, repli sur les polices de symboles de Windows) :
    /// nettes à toutes les résolutions et recolorées selon le thème, sans fichier image à livrer.
    /// </summary>
    public static class Icones
    {
        public const string Nouveau = "";
        public const string Ouvrir = "";
        public const string Enregistrer = "";
        public const string Annuler = "";
        public const string Retablir = "";
        public const string Executer = "";
        public const string Arreter = "";
        public const string PasAPas = "";
        public const string Rechercher = "";
        public const string Copier = "";
        public const string Code = "";
        public const string Algorigramme = "";
        public const string Tableaux = "";
        public const string Theme = "";
        public const string Langue = "";
        public const string Aide = "";
        public const string Partager = "";
        public const string Dossier = "";
        public const string Fichier = "";
        public const string Erreur = "";
        public const string Avertissement = "";
        public const string Info = "";
        public const string Console = "";
        public const string Fenetre = "";
        public const string Fermer = "";
        public const string Effacer = "";
        public const string Haut = "";
        public const string Bas = "";
        public const string Exemple = "";
        public const string Insertion = "";
        public const string ZoomPlus = "\uE8A3";
        public const string ZoomMoins = "\uE71F";
        public const string Ajuster = "\uE9A6";
        public const string Image_ = "\uEB9F";
        public const string Actualiser = "\uE72C";
        public const string Lecture = "\uE768";
        public const string Pause = "\uE769";
        public const string Precedent = "\uE892";
        public const string Suivant = "\uE893";
        public const string Debut_ = "\uE892";
        public const string Courriel = "\uE715";
        public const string Lien = "\uE71B";
        public const string Globe = "\uE774";
        public const string Personnes = "\uE716";
        public const string Traduire = "\uF2B7";
        public const string Envoyer = "\uE724";
        public const string Variables = "\uE943";
        public const string Structure = "\uE8FD";
        public const string Manuel = "\uE82D";
        public const string Ampoule = "\uE82F";
        public const string PointArret = "\uEA3B";
        public const string Accueil = "\uE80F";
        public const string MiseAJour = "\uE777";
        public const string Presentation = "\uE7F4";
        public const string Formater = "\uE8E4";
        public const string Renommer = "\uE8AC";
        public const string Definition = "\uE8A7";
        public const string Recents = "\uE81C";
        // Version 5 : codes Codicons directs (≥ U+EA60, utilisés tels quels)
        public const string Casse = "\uEAB1";
        public const string MotEntier = "\uEB7E";
        public const string ExpressionReguliere = "\uEB38";
        public const string FlecheHaut = "\uEAA1";
        public const string FlecheBas = "\uEA9A";
        public const string Croix = "\uEA76";
        public const string ChevronDroite = "\uEAB6";
        public const string ChevronBas = "\uEAB4";
        public const string Remplacer = "\uEB3D";
        public const string RemplacerTout = "\uEB3C";
        public const string References = "\uEB36";
        public const string PasArriere = "\uEB8F";
        public const string Exercice = "\uEB21";
        public const string Pdf = "\uEAEB";
        public const string Bogue = "\uEAAF";
        public const string Minimap = "\uEC05";
        public const string PileAppels = "\uEB8B";
        public const string ArbreAppels = "\uEB86";
        public const string Reussi = "\uEBA4";
        public const string Echec = "\uEA87";
        // Version 5.1 (codes Codicons) : barre d'activit\u00E9, \u00E9diteur scind\u00E9, mode Zen, panneau du bas
        public const string Explorateur = "\uEAF0";      // files
        public const string Parametres = "\uEB51";       // settings-gear
        public const string Scinder = "\uEB56";          // split-horizontal
        public const string PleinEcran = "\uEB4C";       // screen-full
        public const string ChevronHaut = "\uEAB7";      // chevron-up
        public const string NouveauDossierFichier = "\uEA7F"; // new-file
        public const string DossierOuvert = "\uEAF7";    // folder-opened
        public const string Palette = "\uEB2A";          // symbol-color (palette)

        private static readonly Dictionary<string, Bitmap> _cache = new Dictionary<string, Bitmap>();

        // ── Police d'icônes ──────────────────────────────────────────────────
        //
        // Version 5 : les icônes viennent de « Codicons », la police d'icônes de Visual Studio Code
        // (Microsoft, licence CC BY 4.0 — voir Resources\Codicons\LICENSE-CC-BY-4.0.txt), embarquée dans
        // l'application. Elles s'affichent donc à l'identique sur toutes les machines : avant, sur un poste
        // sans « Segoe Fluent Icons » / « Segoe MDL2 Assets » (Windows 7/8, certaines éditions LTSC ou N,
        // cache de polices abîmé), les boutons de la barre d'outils n'affichaient qu'un petit point.
        // Les constantes ci-dessus gardent leurs anciens codes (MDL2) : ce sont des identifiants, traduits
        // vers Codicons par la table ci-dessous. Repli : polices Segoe de Windows, puis un rond de couleur.

        private static readonly Dictionary<char, char> VersCodicon = new Dictionary<char, char>
        {
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
            [''] = '', [''] = '', [''] = '', [''] = '', [''] = '',
        };

        private static PrivateFontCollection _codicons;
        private static bool _codiconsCharge;
        private static string _police;

        /// <summary>Famille Codicons embarquée (null si elle n'a pas pu être chargée).</summary>
        public static FontFamily Codicons
        {
            get
            {
                if (_codiconsCharge) return _codicons?.Families.Length > 0 ? _codicons.Families[0] : null;
                _codiconsCharge = true;
                try
                {
                    byte[] donnees = null;
                    using (var flux = typeof(Icones).Assembly.GetManifestResourceStream("AlgoCraft.codicon.ttf"))
                        if (flux != null) { donnees = new byte[flux.Length]; flux.ReadExactly(donnees); }
                    if (donnees == null)
                    {
                        string fichier = System.IO.Path.Combine(AppContext.BaseDirectory, "Resources", "Codicons", "codicon.ttf");
                        if (System.IO.File.Exists(fichier)) donnees = System.IO.File.ReadAllBytes(fichier);
                    }
                    if (donnees != null)
                    {
                        // La mémoire de la police doit rester valide tant que l'application tourne (jamais libérée)
                        IntPtr p = System.Runtime.InteropServices.Marshal.AllocCoTaskMem(donnees.Length);
                        System.Runtime.InteropServices.Marshal.Copy(donnees, 0, p, donnees.Length);
                        _codicons = new PrivateFontCollection();
                        _codicons.AddMemoryFont(p, donnees.Length);
                    }
                }
                catch (Exception ex) { Journal.Avertir("Police d'icônes Codicons", ex); _codicons = null; }
                return _codicons?.Families.Length > 0 ? _codicons.Families[0] : null;
            }
        }

        /// <summary>Police de symboles de Windows disponible sur ce poste (repli), ou null.</summary>
        public static string Police
        {
            get
            {
                if (_police != null) return _police.Length == 0 ? null : _police;
                _police = "";
                try
                {
                    using var polices = new InstalledFontCollection();
                    foreach (var nom in new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
                        foreach (var f in polices.Families)
                            if (f.Name == nom) { _police = nom; return nom; }
                }
                catch (Exception ex) { Journal.Avertir("Police d'icônes", ex); }
                return null;
            }
        }

        /// <summary>
        /// Icône pour une barre d'outils ou un menu : <paramref name="tailleLogique"/> est donnée à 100 %
        /// et convertie en pixels réels selon la mise à l'échelle de l'écran (125 %, 150 %…).
        /// </summary>
        public static Bitmap ImageEchelle(string glyphe, Color couleur, int tailleLogique, int dpi)
            => Image(glyphe, couleur, Math.Max(tailleLogique, (int)Math.Round(tailleLogique * dpi / 96.0)));

        /// <summary>Image carrée du symbole, de la couleur demandée (mise en cache).</summary>
        public static Bitmap Image(string glyphe, Color couleur, int taille = 16)
        {
            if (string.IsNullOrEmpty(glyphe)) glyphe = Info;
            taille = Math.Max(8, Math.Min(256, taille));
            string cle = glyphe + "|" + couleur.ToArgb() + "|" + taille;
            if (_cache.TryGetValue(cle, out var deja)) return deja;

            var bmp = new Bitmap(taille, taille);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                Dessiner(g, glyphe, couleur, new RectangleF(0, 0, taille, taille));
            }
            _cache[cle] = bmp;
            return bmp;
        }

        /// <summary>Dessine le symbole dans un rectangle (cartes, listes dessinées à la main).</summary>
        public static void Dessiner(Graphics g, string glyphe, Color couleur, RectangleF zone)
        {
            if (string.IsNullOrEmpty(glyphe)) return;
            var ancien = g.TextRenderingHint;
            float taille = Math.Min(zone.Width, zone.Height);
            try
            {
                var famille = Codicons;
                char code = '\0';
                bool codicon = famille != null && glyphe.Length == 1 &&
                               (VersCodicon.TryGetValue(glyphe[0], out code) || (glyphe[0] >= '\uEA60' && glyphe[0] <= '\uECFF' && (code = glyphe[0]) != 0));
                if (codicon)
                {
                    // Codicons : dessin GDI+ (une police privée n'est pas visible par TextRenderer / GDI)
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    using var f = new Font(famille, taille * 0.86f, GraphicsUnit.Pixel);
                    using var b = new SolidBrush(couleur);
                    using var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    sf.FormatFlags |= StringFormatFlags.NoClip;
                    g.DrawString(code.ToString(), f, b, new RectangleF(zone.X, zone.Y + taille * 0.04f, zone.Width, zone.Height), sf);
                    return;
                }
                string police = Police;
                bool codeCodicon = glyphe.Length == 1 && glyphe[0] >= '\uEA60' && glyphe[0] <= '\uECFF' && !VersCodicon.ContainsKey(glyphe[0]);
                if (police != null && !codeCodicon)
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    using var f = new Font(police, taille * 0.9f, GraphicsUnit.Pixel);
                    TextRenderer.DrawText(g, glyphe, f, Rectangle.Round(zone), couleur,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    return;
                }
                // Aucune police de symboles : rond de couleur (l'info-bulle porte le sens)
                var ancienLissage = g.SmoothingMode;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(couleur)) g.FillEllipse(b, zone.X + taille / 4, zone.Y + taille / 4, taille / 2, taille / 2);
                g.SmoothingMode = ancienLissage;
            }
            finally { g.TextRenderingHint = ancien; }
        }
    }
}
