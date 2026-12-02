using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AlgoCraft.Core.Diagnostics
{
    /// <summary>Sorte de modification proposée par un <see cref="Correctif"/>.</summary>
    public enum GenreCorrectif
    {
        /// <summary>Remplace <see cref="Correctif.Longueur"/> caractères à (ligne, colonne) par le texte.</summary>
        Remplacer,
        /// <summary>Insère une nouvelle ligne avant la ligne indiquée (0 ou au-delà de la fin : à la fin du fichier),
        /// avec l'indentation de <see cref="Correctif.LigneIndentation"/>.</summary>
        InsererLigneAvant,
        /// <summary>Ajoute le texte à la fin de la ligne (avant un commentaire éventuel).</summary>
        AjouterEnFinDeLigne,
        /// <summary>Ajoute le texte avant le dernier mot de la ligne s'il fait partie de <see cref="Correctif.MotsFinaux"/>
        /// (« Faire »), sinon à la fin de la ligne.</summary>
        AjouterAvantMotFinal,
        /// <summary>Supprime la ligne entière.</summary>
        SupprimerLigne,
        /// <summary>Déclare une variable dans la section « Variables » de l'algorithme (créée si besoin, avant « Début »).</summary>
        Declarer,
        /// <summary>Remplace le reste de la ligne à partir de la colonne par le texte, où « {0} » reprend le texte remplacé.</summary>
        Envelopper
    }

    /// <summary>
    /// Correction automatique proposée avec un message d'erreur : « Ajouter « FinSi » », « Remplacer « = » par « &lt;- » »…
    /// Le correctif ne touche jamais le texte lui-même : <see cref="Calculer"/> donne la zone à remplacer,
    /// que l'éditeur applique en une seule opération annulable (Ctrl+Z).
    /// </summary>
    public sealed class Correctif
    {
        /// <summary>Libellé affiché : « Ajouter « FinSi » avant la ligne 12 ».</summary>
        public string Titre { get => Diagnostic.Anglais ? TraductionMessages.VersAnglais(_titre) : _titre; init => _titre = value; }
        private readonly string _titre;
        public GenreCorrectif Genre { get; init; }
        /// <summary>Ligne visée (à partir de 1).</summary>
        public int Ligne { get; init; }
        /// <summary>Colonne visée (à partir de 1), pour Remplacer et Envelopper.</summary>
        public int Colonne { get; init; }
        public int Longueur { get; init; }
        public string Texte { get; init; }
        /// <summary>Texte attendu à la position (Remplacer) : si le code a changé depuis, le correctif est refusé.</summary>
        public string Attendu { get; init; }
        /// <summary>Ligne dont on recopie l'indentation (InsererLigneAvant) ; 0 = celle de la ligne visée.</summary>
        public int LigneIndentation { get; init; }
        public string[] MotsFinaux { get; init; }

        public override string ToString() => Titre;

        // ── Fabriques ──────────────────────────────────────────────────────

        public static Correctif Remplacer(Position p, string ancien, string nouveau, string titre = null) => new Correctif
        {
            Genre = GenreCorrectif.Remplacer, Ligne = p.Ligne, Colonne = p.Colonne, Longueur = ancien?.Length ?? 0,
            Attendu = ancien, Texte = nouveau, Titre = titre ?? $"Remplacer « {ancien} » par « {nouveau} »"
        };

        public static Correctif InsererLigneAvant(int ligne, string texte, int ligneIndentation, string titre = null) => new Correctif
        {
            Genre = GenreCorrectif.InsererLigneAvant, Ligne = ligne, Texte = texte, LigneIndentation = ligneIndentation,
            Titre = titre ?? (ligne > 0 ? $"Ajouter « {texte} » avant la ligne {ligne}" : $"Ajouter « {texte} » à la fin")
        };

        public static Correctif AjouterEnFinDeLigne(int ligne, string texte, string titre = null) => new Correctif
        {
            Genre = GenreCorrectif.AjouterEnFinDeLigne, Ligne = ligne, Texte = texte,
            Titre = titre ?? $"Ajouter « {texte.Trim()} » en fin de ligne"
        };

        public static Correctif AjouterAvantMotFinal(int ligne, string texte, string titre, params string[] motsFinaux) => new Correctif
        {
            Genre = GenreCorrectif.AjouterAvantMotFinal, Ligne = ligne, Texte = texte, Titre = titre, MotsFinaux = motsFinaux
        };

        public static Correctif SupprimerLigne(int ligne, string titre) => new Correctif
        {
            Genre = GenreCorrectif.SupprimerLigne, Ligne = ligne, Titre = titre
        };

        public static Correctif Declarer(string nom, string type) => new Correctif
        {
            Genre = GenreCorrectif.Declarer, Texte = $"{nom} : {type}", Attendu = nom,
            Titre = $"Déclarer « {nom} : {type} » dans Variables"
        };

        public static Correctif Envelopper(Position p, string modele, string titre) => new Correctif
        {
            Genre = GenreCorrectif.Envelopper, Ligne = p.Ligne, Colonne = p.Colonne, Texte = modele, Titre = titre
        };

        // ── Application ────────────────────────────────────────────────────

        /// <summary>
        /// Zone du texte <paramref name="source"/> à remplacer (positions en caractères, fins de ligne comprises)
        /// et texte à y mettre. Faux si le correctif ne s'applique plus (code modifié entre-temps).
        /// </summary>
        public bool Calculer(string source, out int debut, out int longueur, out string texte)
        {
            debut = 0; longueur = 0; texte = null;
            source ??= "";
            var lignes = DecouperLignes(source);
            string fin = source.Contains("\r\n") || source.Length == 0 ? "\r\n" : "\n";

            switch (Genre)
            {
                case GenreCorrectif.Remplacer:
                {
                    if (!LigneValide(lignes, Ligne)) return false;
                    var l = lignes[Ligne - 1];
                    int col = Colonne - 1;
                    if (col < 0 || col + Longueur > l.Texte.Length) return false;
                    if (Attendu != null && !string.Equals(l.Texte.Substring(col, Longueur), Attendu, StringComparison.OrdinalIgnoreCase)) return false;
                    debut = l.Debut + col; longueur = Longueur; texte = Texte ?? "";
                    return true;
                }
                case GenreCorrectif.Envelopper:
                {
                    if (!LigneValide(lignes, Ligne)) return false;
                    var l = lignes[Ligne - 1];
                    int col = Colonne - 1;
                    if (col < 0 || col >= l.Texte.Length) return false;
                    // Jusqu'au commentaire éventuel de fin de ligne (il est conservé)
                    int finCode = Math.Max(col, FinDuCode(l.Texte));
                    string reste = l.Texte.Substring(col, finCode - col).TrimEnd();
                    if (reste.Length == 0) return false;
                    debut = l.Debut + col; longueur = reste.Length; texte = string.Format(Texte, reste);
                    return true;
                }
                case GenreCorrectif.AjouterEnFinDeLigne:
                case GenreCorrectif.AjouterAvantMotFinal:
                {
                    if (!LigneValide(lignes, Ligne)) return false;
                    var l = lignes[Ligne - 1];
                    int finCode = FinDuCode(l.Texte);
                    string code = l.Texte.Substring(0, finCode).TrimEnd();
                    int position = code.Length;
                    if (Genre == GenreCorrectif.AjouterAvantMotFinal && MotsFinaux != null)
                    {
                        var m = Regex.Match(code, @"(\s+)([\p{L}_]+)$");
                        if (m.Success && MotsFinaux.Any(x => string.Equals(x, m.Groups[2].Value, StringComparison.OrdinalIgnoreCase)))
                            position = m.Groups[1].Index;
                    }
                    debut = l.Debut + position; longueur = 0;
                    texte = position < code.Length ? Texte.TrimEnd() : Texte;
                    if (position < code.Length && !texte.StartsWith(" ")) texte = " " + texte;
                    if (position == code.Length && finCode > code.Length && !texte.EndsWith(" ")) texte += " ";
                    return true;
                }
                case GenreCorrectif.SupprimerLigne:
                {
                    if (!LigneValide(lignes, Ligne)) return false;
                    var l = lignes[Ligne - 1];
                    debut = l.Debut; longueur = l.TexteAvecFin.Length; texte = "";
                    if (Ligne == lignes.Count && Ligne > 1)
                    {
                        // Dernière ligne : on retire la fin de la ligne précédente
                        var p = lignes[Ligne - 2];
                        debut = p.Debut + p.Texte.Length; longueur = source.Length - debut;
                    }
                    return true;
                }
                case GenreCorrectif.InsererLigneAvant:
                {
                    string indent = Indentation(lignes, LigneIndentation > 0 ? LigneIndentation : Ligne);
                    if (Ligne <= 0 || Ligne > lignes.Count)
                    {
                        // À la fin du fichier
                        var derniere = lignes[lignes.Count - 1];
                        bool vide = derniere.Texte.Trim().Length == 0;
                        if (vide && lignes.Count > 1)
                        {
                            debut = derniere.Debut; longueur = 0; texte = indent + Texte + fin;
                        }
                        else
                        {
                            debut = source.Length; longueur = 0; texte = (source.Length > 0 ? fin : "") + indent + Texte;
                        }
                        return true;
                    }
                    debut = lignes[Ligne - 1].Debut; longueur = 0; texte = indent + Texte + fin;
                    return true;
                }
                case GenreCorrectif.Declarer:
                    return CalculerDeclaration(source, lignes, fin, out debut, out longueur, out texte);
            }
            return false;
        }

        /// <summary>Applique le correctif et renvoie le nouveau texte (ou le texte inchangé s'il ne s'applique plus).</summary>
        public string Appliquer(string source)
        {
            if (!Calculer(source, out int debut, out int longueur, out string texte)) return source;
            return source.Substring(0, debut) + texte + source.Substring(debut + longueur);
        }

        // ── Déclaration d'une variable ─────────────────────────────────────

        private static readonly Regex EnteteVariables = new Regex(@"^\s*(variables?|var|vars|lexique|declarations?)\s*:?\s*(//.*|#.*)?$", RegexOptions.IgnoreCase);
        private static readonly Regex EnteteSection = new Regex(@"^\s*(constantes?|const|constants?|structure|struct|type|enregistrement|record|fonction|function|proc[ée]dure)\b", RegexOptions.IgnoreCase);
        private static readonly Regex LigneDebut = new Regex(@"^\s*(d[ée]but|begin|start)\s*(//.*|#.*)?$", RegexOptions.IgnoreCase);
        private static readonly Regex LigneAlgorithme = new Regex(@"^\s*(algorithme|algorithm|algo|programme|program)\b", RegexOptions.IgnoreCase);

        private bool CalculerDeclaration(string source, List<LigneSource> lignes, string fin, out int debut, out int longueur, out string texte)
        {
            debut = 0; longueur = 0; texte = null;
            // Déjà déclarée ? (« nom : » ou « …, nom : » dans une ligne de déclaration)
            if (Attendu != null)
            {
                var deja = new Regex(@"^\s*([\p{L}_][\w]*\s*,\s*)*" + Regex.Escape(Attendu) + @"\s*(,|:)", RegexOptions.IgnoreCase);
                if (lignes.Any(l => deja.IsMatch(l.Texte))) return false;
            }

            int iDebut = lignes.FindIndex(l => LigneDebut.IsMatch(l.Texte));
            int iVariables = lignes.FindIndex(l => EnteteVariables.IsMatch(l.Texte));
            if (iVariables >= 0 && (iDebut < 0 || iVariables < iDebut))
            {
                // Dernière ligne non vide de la section Variables
                int derniere = iVariables;
                for (int i = iVariables + 1; i < lignes.Count; i++)
                {
                    string t = lignes[i].Texte.Trim();
                    if (iDebut >= 0 && i >= iDebut) break;
                    if (EnteteSection.IsMatch(lignes[i].Texte) || LigneDebut.IsMatch(lignes[i].Texte)) break;
                    if (t.Length > 0 && !t.StartsWith("//") && !t.StartsWith("#")) derniere = i;
                }
                string indent = derniere > iVariables ? Indentation(lignes, derniere + 1) : Indentation(lignes, iVariables + 1) + "    ";
                var apres = lignes[derniere];
                debut = apres.Debut + apres.Texte.Length;
                texte = fin + indent + Texte;
                return true;
            }

            // Pas de section : on la crée juste avant « Début » (ou après la ligne « Algorithme »)
            if (iDebut >= 0)
            {
                string indent = Indentation(lignes, iDebut + 1);
                debut = lignes[iDebut].Debut;
                texte = indent + "Variables" + fin + indent + "    " + Texte + fin + fin;
                return true;
            }
            int iAlgo = lignes.FindIndex(l => LigneAlgorithme.IsMatch(l.Texte));
            if (iAlgo >= 0)
            {
                var l = lignes[iAlgo];
                debut = l.Debut + l.Texte.Length;
                texte = fin + fin + "Variables" + fin + "    " + Texte;
                return true;
            }
            debut = 0;
            texte = "Variables" + fin + "    " + Texte + fin + fin;
            return true;
        }

        // ── Outils ─────────────────────────────────────────────────────────

        private sealed class LigneSource
        {
            public int Debut;            // position du premier caractère dans la source
            public string Texte;         // sans la fin de ligne
            public string TexteAvecFin;
        }

        private static List<LigneSource> DecouperLignes(string source)
        {
            var res = new List<LigneSource>();
            int i = 0;
            while (true)
            {
                int n = source.IndexOf('\n', i);
                if (n < 0)
                {
                    res.Add(new LigneSource { Debut = i, Texte = source.Substring(i), TexteAvecFin = source.Substring(i) });
                    break;
                }
                int finTexte = n > i && source[n - 1] == '\r' ? n - 1 : n;
                res.Add(new LigneSource { Debut = i, Texte = source.Substring(i, finTexte - i), TexteAvecFin = source.Substring(i, n + 1 - i) });
                i = n + 1;
            }
            return res;
        }

        private static bool LigneValide(List<LigneSource> lignes, int ligne) => ligne >= 1 && ligne <= lignes.Count;

        private static string Indentation(List<LigneSource> lignes, int ligne)
        {
            if (!LigneValide(lignes, ligne)) return "";
            string t = lignes[ligne - 1].Texte;
            int j = 0;
            while (j < t.Length && (t[j] == ' ' || t[j] == '\t')) j++;
            return t.Substring(0, j);
        }

        /// <summary>Longueur du code de la ligne, sans le commentaire final (// ou #) hors des chaînes.</summary>
        private static int FinDuCode(string ligne)
        {
            bool chaine = false;
            for (int i = 0; i < ligne.Length; i++)
            {
                char c = ligne[i];
                if (c == '"') chaine = !chaine;
                else if (!chaine && (c == '#' || c == '/' && i + 1 < ligne.Length && ligne[i + 1] == '/')) return i;
            }
            return ligne.Length;
        }
    }
}
