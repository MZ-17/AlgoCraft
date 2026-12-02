using System.Drawing;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Palette complète d'un thème : couleurs de l'interface, de l'éditeur et de la coloration syntaxique.
    /// Toutes les fenêtres et tous les contrôles lisent leurs couleurs ici (via <see cref="ThemeManager.Courant"/>),
    /// ce qui garantit une apparence cohérente et un changement de thème instantané.
    /// </summary>
    public sealed class Theme
    {
        public string Nom { get; init; }
        public bool EstSombre { get; init; }

        // ── Interface ────────────────────────────────────────────────────
        /// <summary>Fond principal des fenêtres.</summary>
        public Color Fond { get; init; }
        /// <summary>Fond des panneaux latéraux (explorateur, palette d'insertion).</summary>
        public Color FondPanneau { get; init; }
        /// <summary>Fond du menu, de la barre d'outils et de la barre d'état.</summary>
        public Color FondBarre { get; init; }
        /// <summary>Fond des champs de saisie (zones de texte, listes).</summary>
        public Color FondSaisie { get; init; }
        public Color FondSurvol { get; init; }
        public Color FondSelection { get; init; }
        public Color Bordure { get; init; }
        public Color Texte { get; init; }
        public Color TexteSecondaire { get; init; }
        public Color Accent { get; init; }
        public Color AccentSurvol { get; init; }
        public Color TexteSurAccent { get; init; }
        public Color Succes { get; init; }
        public Color Erreur { get; init; }
        public Color Avertissement { get; init; }
        public Color Info { get; init; }
        /// <summary>Barre d'état pendant une exécution.</summary>
        public Color BarreEtatExecution { get; init; }

        // ── Éditeur ──────────────────────────────────────────────────────
        public Color EditeurFond { get; init; }
        public Color EditeurTexte { get; init; }
        public Color EditeurLigneCourante { get; init; }
        public Color EditeurSelection { get; init; }
        public Color EditeurCurseur { get; init; }
        public Color MargeFond { get; init; }
        public Color MargeTexte { get; init; }
        public Color MargeTexteActive { get; init; }
        public Color GuideIndentation { get; init; }
        public Color FondAnnotationErreur { get; init; }
        public Color FondAnnotationAvertissement { get; init; }

        // ── Coloration syntaxique ────────────────────────────────────────
        /// <summary>Structure du programme : Algorithme, Variables, Debut, Fin…</summary>
        public Color SyntaxeStructure { get; init; }
        /// <summary>Contrôle : Si, Alors, Pour, TantQue, Repeter, Retourne…</summary>
        public Color SyntaxeControle { get; init; }
        /// <summary>Types : entier, reel, chaine, booleen, tableau…</summary>
        public Color SyntaxeType { get; init; }
        /// <summary>Fonctions intégrées et entrées-sorties : Ecrire, Lire, Racine…</summary>
        public Color SyntaxeFonction { get; init; }
        public Color SyntaxeChaine { get; init; }
        public Color SyntaxeNombre { get; init; }
        public Color SyntaxeCommentaire { get; init; }
        public Color SyntaxeOperateur { get; init; }
        /// <summary>Vrai, Faux, et, ou, non, div, mod.</summary>
        public Color SyntaxeLogique { get; init; }

        public override string ToString() => Nom;

        // ── Thèmes fournis ───────────────────────────────────────────────

        private static Color C(int rgb) => Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

        public static readonly Theme Clair = new Theme
        {
            Nom = "Clair",
            EstSombre = false,
            Fond = C(0xFFFFFF), FondPanneau = C(0xF7F8FA), FondBarre = C(0xF3F4F6), FondSaisie = C(0xFFFFFF),
            FondSurvol = C(0xE6E8EC), FondSelection = C(0xDCE6F5), Bordure = C(0xE1E4E8),
            Texte = C(0x24292F), TexteSecondaire = C(0x6A737D),
            Accent = C(0x2563EB), AccentSurvol = C(0x1D4ED8), TexteSurAccent = Color.White,
            Succes = C(0x15803D), Erreur = C(0xDC2626), Avertissement = C(0xB45309), Info = C(0x2563EB),
            BarreEtatExecution = C(0xC2410C),
            EditeurFond = C(0xFFFFFF), EditeurTexte = C(0x24292F), EditeurLigneCourante = C(0xF4F6FA),
            EditeurSelection = C(0xC8DDFB), EditeurCurseur = C(0x111827),
            MargeFond = C(0xFFFFFF), MargeTexte = C(0xA0A7B1), MargeTexteActive = C(0x24292F),
            GuideIndentation = C(0xE3E6EA),
            FondAnnotationErreur = C(0xFDECEC), FondAnnotationAvertissement = C(0xFDF4E3),
            SyntaxeStructure = C(0x1D4ED8), SyntaxeControle = C(0x9333EA), SyntaxeType = C(0x0E7490),
            SyntaxeFonction = C(0x92400E), SyntaxeChaine = C(0xB91C1C), SyntaxeNombre = C(0x047857),
            SyntaxeCommentaire = C(0x6B8E5A), SyntaxeOperateur = C(0x4B5563), SyntaxeLogique = C(0x2563EB),
        };

        public static readonly Theme Sombre = new Theme
        {
            Nom = "Sombre",
            EstSombre = true,
            Fond = C(0x1E1E1E), FondPanneau = C(0x181818), FondBarre = C(0x1F1F1F), FondSaisie = C(0x252526),
            FondSurvol = C(0x2A2D2E), FondSelection = C(0x37373D), Bordure = C(0x2B2B2B),
            Texte = C(0xCCCCCC), TexteSecondaire = C(0x9D9D9D),
            Accent = C(0x0E7AD7), AccentSurvol = C(0x1C8CEB), TexteSurAccent = Color.White,
            Succes = C(0x89D185), Erreur = C(0xF14C4C), Avertissement = C(0xCCA700), Info = C(0x3794FF),
            BarreEtatExecution = C(0xCC6633),
            EditeurFond = C(0x1E1E1E), EditeurTexte = C(0xD4D4D4), EditeurLigneCourante = C(0x262626),
            EditeurSelection = C(0x264F78), EditeurCurseur = C(0xAEAFAD),
            MargeFond = C(0x1E1E1E), MargeTexte = C(0x6E7681), MargeTexteActive = C(0xCCCCCC),
            GuideIndentation = C(0x333333),
            FondAnnotationErreur = C(0x3A1D1D), FondAnnotationAvertissement = C(0x3A321A),
            SyntaxeStructure = C(0x569CD6), SyntaxeControle = C(0xC586C0), SyntaxeType = C(0x4EC9B0),
            SyntaxeFonction = C(0xDCDCAA), SyntaxeChaine = C(0xCE9178), SyntaxeNombre = C(0xB5CEA8),
            SyntaxeCommentaire = C(0x6A9955), SyntaxeOperateur = C(0xD4D4D4), SyntaxeLogique = C(0x569CD6),
        };

        public static readonly Theme NuitBleue = new Theme
        {
            Nom = "Nuit bleue",
            EstSombre = true,
            Fond = C(0x0B1230), FondPanneau = C(0x080E28), FondBarre = C(0x0D1538), FondSaisie = C(0x111A40),
            FondSurvol = C(0x18234F), FondSelection = C(0x1E2C63), Bordure = C(0x1B2550),
            Texte = C(0xDCE3F5), TexteSecondaire = C(0x8C98BF),
            Accent = C(0x4C8DFF), AccentSurvol = C(0x6AA1FF), TexteSurAccent = Color.White,
            Succes = C(0x7FD6A0), Erreur = C(0xFF6B81), Avertissement = C(0xFFCB6B), Info = C(0x82AAFF),
            BarreEtatExecution = C(0xB4547A),
            EditeurFond = C(0x0A1029), EditeurTexte = C(0xDCE3F5), EditeurLigneCourante = C(0x111A3D),
            EditeurSelection = C(0x24407A), EditeurCurseur = C(0xFFCC00),
            MargeFond = C(0x0A1029), MargeTexte = C(0x4E5A85), MargeTexteActive = C(0xDCE3F5),
            GuideIndentation = C(0x18224A),
            FondAnnotationErreur = C(0x3A1430), FondAnnotationAvertissement = C(0x3A3018),
            SyntaxeStructure = C(0x82AAFF), SyntaxeControle = C(0xC792EA), SyntaxeType = C(0xFFCB6B),
            SyntaxeFonction = C(0x89DDFF), SyntaxeChaine = C(0xC3E88D), SyntaxeNombre = C(0xF78C6C),
            SyntaxeCommentaire = C(0x5F6D9A), SyntaxeOperateur = C(0x89DDFF), SyntaxeLogique = C(0xFF9CAC),
        };

        /// <summary>
        /// Version 5.1 — identité AlgoCraft (la même que le site) : papier beige, encre noire chaude, accent bronze.
        /// Thème par défaut des nouvelles installations.
        /// </summary>
        public static readonly Theme AlgoCraftClair = new Theme
        {
            Nom = "AlgoCraft clair",
            EstSombre = false,
            Fond = C(0xFBF8F2), FondPanneau = C(0xF2EBDD), FondBarre = C(0xEDE4D3), FondSaisie = C(0xFFFDF8),
            FondSurvol = C(0xE5DAC4), FondSelection = C(0xE0CFAE), Bordure = C(0xD9CBAF),
            Texte = C(0x1B1915), TexteSecondaire = C(0x6B6254),
            Accent = C(0x8A5A1F), AccentSurvol = C(0x6F4716), TexteSurAccent = C(0xFBF8F2),
            Succes = C(0x3F6B3A), Erreur = C(0xB3261E), Avertissement = C(0xA0620F), Info = C(0x2F5B8A),
            BarreEtatExecution = C(0x8A5A1F),
            EditeurFond = C(0xFBF8F2), EditeurTexte = C(0x1B1915), EditeurLigneCourante = C(0xF3ECDF),
            EditeurSelection = C(0xE6D5B3), EditeurCurseur = C(0x1B1915),
            MargeFond = C(0xFBF8F2), MargeTexte = C(0xA89C86), MargeTexteActive = C(0x1B1915),
            GuideIndentation = C(0xE6DCC9),
            FondAnnotationErreur = C(0xF8E3DD), FondAnnotationAvertissement = C(0xF5EBD3),
            SyntaxeStructure = C(0x5B3A12), SyntaxeControle = C(0x8A3B7A), SyntaxeType = C(0x2F6B6B),
            SyntaxeFonction = C(0x8A5A12), SyntaxeChaine = C(0xA23B2A), SyntaxeNombre = C(0x3F6B3A),
            SyntaxeCommentaire = C(0x8C8372), SyntaxeOperateur = C(0x5B5346), SyntaxeLogique = C(0x2F5B8A),
        };

        public static readonly Theme AlgoCraftSombre = new Theme
        {
            Nom = "AlgoCraft sombre",
            EstSombre = true,
            Fond = C(0x141311), FondPanneau = C(0x0F0E0C), FondBarre = C(0x181714), FondSaisie = C(0x1D1B18),
            FondSurvol = C(0x26231F), FondSelection = C(0x332F28), Bordure = C(0x2A2723),
            Texte = C(0xE9E1D2), TexteSecondaire = C(0xA39883),
            Accent = C(0xC9A96A), AccentSurvol = C(0xDABD85), TexteSurAccent = C(0x0F0E0C),
            Succes = C(0x9FC48E), Erreur = C(0xE8836E), Avertissement = C(0xE0B45E), Info = C(0x9FB7E0),
            BarreEtatExecution = C(0x9A6B2F),
            EditeurFond = C(0x141311), EditeurTexte = C(0xE9E1D2), EditeurLigneCourante = C(0x1C1A17),
            EditeurSelection = C(0x3D362B), EditeurCurseur = C(0xC9A96A),
            MargeFond = C(0x141311), MargeTexte = C(0x5E574B), MargeTexteActive = C(0xE9E1D2),
            GuideIndentation = C(0x2A2723),
            FondAnnotationErreur = C(0x3A201B), FondAnnotationAvertissement = C(0x372D18),
            SyntaxeStructure = C(0xF0CF8F), SyntaxeControle = C(0xD9A0C8), SyntaxeType = C(0xD6A46A),
            SyntaxeFonction = C(0x8FC0B5), SyntaxeChaine = C(0xB9C48E), SyntaxeNombre = C(0xE6B98A),
            SyntaxeCommentaire = C(0x7D7464), SyntaxeOperateur = C(0xCFC6B5), SyntaxeLogique = C(0x9FB7E0),
        };

        public static readonly Theme[] Tous = { AlgoCraftClair, AlgoCraftSombre, Clair, Sombre, NuitBleue };
    }
}
