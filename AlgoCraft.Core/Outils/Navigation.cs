using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Lexique;

namespace AlgoCraft.Core.Outils
{
    /// <summary>
    /// Navigation dans le code à partir des jetons (fonctionne aussi quand l'algorithme contient des erreurs) :
    /// définition d'un nom (F12 / Ctrl+clic) et occurrences à renommer (F2), en tenant compte de la portée :
    /// un paramètre ou une variable locale n'est cherché que dans sa fonction ou sa procédure.
    /// Les textes entre guillemets, les commentaires et les champs de structure (« p.x ») ne sont jamais touchés.
    /// </summary>
    public static class Navigation
    {
        /// <summary>Emplacement d'un nom dans le code (ligne et colonne à partir de 1).</summary>
        public readonly struct Emplacement
        {
            public int Ligne { get; }
            public int Colonne { get; }
            public int Longueur { get; }
            public Emplacement(int ligne, int colonne, int longueur) { Ligne = ligne; Colonne = colonne; Longueur = longueur; }
            public override string ToString() => $"{Ligne}:{Colonne}";
        }

        /// <summary>Genre de la définition trouvée (affiché dans la barre d'état).</summary>
        public enum GenreDefinition { Variable, Constante, Parametre, VariableLocale, Fonction, Procedure, Structure }

        public sealed class Definition
        {
            public Emplacement Emplacement { get; init; }
            public GenreDefinition Genre { get; init; }
            public string Nom { get; init; }
            /// <summary>Nom de la fonction ou de la procédure qui contient la définition (paramètre, variable locale).</summary>
            public string Routine { get; init; }
        }

        // ── Analyse des portées ────────────────────────────────────────────

        private sealed class Portee
        {
            public string Nom;
            public bool EstFonction;
            public Jeton JetonNom;
            public int LigneDebut, LigneFin;
            public readonly Dictionary<string, (Jeton jeton, bool parametre)> Locaux = new Dictionary<string, (Jeton, bool)>();
            public bool Contient(int ligne) => ligne >= LigneDebut && ligne <= LigneFin;
        }

        private sealed class Carte
        {
            public List<Jeton> Jetons;
            public readonly List<Portee> Routines = new List<Portee>();
            public readonly List<(int debut, int fin)> Structures = new List<(int, int)>();
            public readonly Dictionary<string, Jeton> NomsStructures = new Dictionary<string, Jeton>();
            public readonly Dictionary<string, (Jeton jeton, bool constante)> Globaux = new Dictionary<string, (Jeton, bool)>();
            public Portee RoutineA(int ligne) => Routines.FirstOrDefault(r => r.Contient(ligne));
            public bool DansStructure(int ligne) => Structures.Any(s => ligne > s.debut && ligne < s.fin);
        }

        private static readonly HashSet<string> MotsCles = new HashSet<string>
        {
            "algorithme", "algorithm", "algo", "programme", "program", "variables", "variable", "var", "vars", "constantes", "constante",
            "const", "constants", "debut", "begin", "fin", "end", "si", "if", "alors", "then", "sinon", "else", "sinonsi", "elseif",
            "finsi", "endif", "pour", "for", "allant", "de", "a", "to", "from", "pas", "step", "faire", "do", "finpour", "endfor",
            "tantque", "tant", "que", "while", "fintantque", "endwhile", "repeter", "repeat", "jusqua", "until", "ecrire", "afficher",
            "print", "write", "lire", "saisir", "read", "input", "retourne", "retourner", "renvoyer", "return", "fonction", "function",
            "finfonction", "endfunction", "procedure", "finprocedure", "endprocedure", "structure", "struct", "finstructure",
            "endstruct", "entier", "reel", "chaine", "booleen", "caractere", "integer", "real", "string", "boolean", "char",
            "tableau", "array", "of", "et", "ou", "non", "and", "or", "not", "div", "mod", "vrai", "faux", "true", "false",
            "debutfonction", "debutprocedure", "type", "enregistrement", "record", "es", "ref",
            "chaque", "each", "dans", "fois", "times", "finrepeter", "endrepeat", "sortir", "break", "continuer", "continue"
        };

        private static readonly HashSet<string> ModesPassage = new HashSet<string>
        {
            "var", "ref", "es", "e", "s", "entree", "sortie", "in", "out", "inout", "donnee", "donnees", "resultat"
        };
        /// <summary>Mots qui suivent « Fin » quand il ferme un bloc et non la routine (« Fin Si », « End While »…).</summary>
        private static readonly HashSet<string> BlocsFermes = new HashSet<string>
        {
            "si", "if", "pour", "for", "tantque", "tant", "while", "repeter", "repeat", "structure", "struct", "type", "enregistrement", "record"
        };

        /// <summary>Vrai si le mot est un mot-clé du langage (on ne le renomme pas).</summary>
        public static bool EstMotCle(string mot) => MotsCles.Contains(Formateur.Normaliser(mot ?? ""));

        private static Carte Analyser(string source)
        {
            var carte = new Carte();
            List<Jeton> j;
            try { j = AnalyseurLexical.Decouper(source ?? ""); }
            catch (ErreurAlgo) { j = DecouperTolerant(source ?? ""); }
            carte.Jetons = j;

            bool DebutLigne(int k) => k == 0 || j[k - 1].Type == TypeJeton.FinLigne;
            Jeton At(int k) => j[Math.Min(Math.Max(k, 0), j.Count - 1)];

            // Routines et structures
            for (int k = 0; k < j.Count; k++)
            {
                var t = j[k];
                if (t.Type != TypeJeton.Mot || !DebutLigne(k)) continue;
                if ((t.Norme == "fonction" || t.Norme == "function" || t.Norme == "procedure") && At(k + 1).Type == TypeJeton.Mot)
                {
                    var r = new Portee { Nom = At(k + 1).Texte, EstFonction = t.Norme != "procedure", JetonNom = At(k + 1), LigneDebut = t.Position.Ligne, LigneFin = int.MaxValue };
                    // Paramètres : noms entre parenthèses suivis de « : », « , » ou « ) »
                    int p = k + 2;
                    if (At(p).EstSymbole("("))
                    {
                        int prof = 0;
                        for (; p < j.Count; p++)
                        {
                            var x = j[p];
                            if (x.EstSymbole("(")) prof++;
                            else if (x.EstSymbole(")")) { if (--prof == 0) break; }
                            else if (x.Type == TypeJeton.FinFichier) break;
                            else if (x.Type == TypeJeton.Mot && !MotsCles.Contains(x.Norme) && x.Norme != "e" && x.Norme != "s")
                            {
                                var avant = At(p - 1); var apres = At(p + 1);
                                // Début de paramètre : après « ( », « , », « ; » ou un mode de passage (var, E/S…), jamais après « de » (« tableau de Eleve »)
                                bool debutListe = avant.EstSymbole("(") || avant.EstSymbole(",") || avant.Type == TypeJeton.FinLigne ||
                                                  avant.Type == TypeJeton.Mot && ModesPassage.Contains(avant.Norme);
                                bool finNom = apres.EstSymbole(":") || apres.EstSymbole(",") || apres.EstSymbole(")");
                                if (debutListe && finNom && !avant.EstSymbole(":")) r.Locaux[x.Norme] = (x, true);
                            }
                        }
                    }
                    // Fin de la routine : FinFonction / FinProcedure, ou « Fin » seul après le « Début » de la routine
                    bool vuDebut = false;
                    for (int q = k + 1; q < j.Count; q++)
                    {
                        var x = j[q];
                        if (x.Type != TypeJeton.Mot || !DebutLigne(q)) continue;
                        if (x.Norme is "debut" or "begin" or "debutfonction" or "debutprocedure") vuDebut = true;
                        var suivant = At(q + 1);
                        bool finSeule = x.Norme is "fin" or "end" &&
                                        (suivant.Type is TypeJeton.FinLigne or TypeJeton.FinFichier ||
                                         suivant.Type == TypeJeton.Mot && !BlocsFermes.Contains(suivant.Norme) && At(q + 2).Type is TypeJeton.FinLigne or TypeJeton.FinFichier);
                        bool fermeture = x.Norme is "finfonction" or "endfunction" or "ffonction" or "finprocedure" or "endprocedure" or "fprocedure" ||
                                         (x.Norme is "fin" or "end" && suivant.Type == TypeJeton.Mot && suivant.Norme is "fonction" or "function" or "procedure") ||
                                         (vuDebut && finSeule);
                        bool autreRoutine = x.Norme is "fonction" or "function" or "procedure" && At(q + 1).Type == TypeJeton.Mot && At(q + 2).EstSymbole("(") ;
                        if (fermeture) { r.LigneFin = x.Position.Ligne; break; }
                        if (autreRoutine) { r.LigneFin = x.Position.Ligne - 1; break; }
                    }
                    carte.Routines.Add(r);
                }
                else if ((t.Norme is "structure" or "struct" or "enregistrement" or "record") && At(k + 1).Type == TypeJeton.Mot)
                {
                    carte.NomsStructures[At(k + 1).Norme] = At(k + 1);
                    int fin = int.MaxValue;
                    for (int q = k + 1; q < j.Count; q++)
                    {
                        var x = j[q];
                        if (x.Type == TypeJeton.Mot && DebutLigne(q) &&
                            (x.Norme is "finstructure" or "endstruct" or "endstructure" or "fintype" or "endtype" or "finenregistrement" or "endrecord" ||
                             x.Norme is "fin" or "end" && At(q + 1).Type == TypeJeton.Mot && At(q + 1).Norme is "structure" or "struct" or "type" or "enregistrement" or "record"))
                        { fin = x.Position.Ligne; break; }
                    }
                    carte.Structures.Add((t.Position.Ligne, fin));
                }
            }

            // Déclarations : « a, b : type » en début de ligne ; constantes « N = 10 » dans une section Constantes
            bool sectionConstantes = false;
            for (int k = 0; k < j.Count; k++)
            {
                var t = j[k];
                if (t.Type != TypeJeton.Mot || !DebutLigne(k)) continue;
                if (t.Norme is "constantes" or "constante" or "const" or "constants") { sectionConstantes = true; continue; }
                if (t.Norme is "variables" or "variable" or "var" or "vars" or "debut" or "begin" or "fonction" or "function" or "procedure" or "structure")
                    sectionConstantes = false;
                if (MotsCles.Contains(t.Norme)) continue;
                int ligne = t.Position.Ligne;
                if (carte.DansStructure(ligne)) continue;
                var portee = carte.RoutineA(ligne);

                if (sectionConstantes && At(k + 1).EstSymbole("=") && portee == null)
                {
                    carte.Globaux.TryAdd(t.Norme, (t, true));
                    continue;
                }
                // Liste de noms puis « : »
                var noms = new List<Jeton> { t };
                int p = k + 1;
                while (At(p).EstSymbole(",") && At(p + 1).Type == TypeJeton.Mot) { noms.Add(At(p + 1)); p += 2; }
                if (!At(p).EstSymbole(":") || At(p + 1).Type == TypeJeton.FinLigne) continue;
                foreach (var nom in noms)
                {
                    if (portee != null) portee.Locaux.TryAdd(nom.Norme, (nom, false));
                    else carte.Globaux.TryAdd(nom.Norme, (nom, false));
                }
            }
            return carte;
        }

        /// <summary>Découpage de secours quand le code contient une erreur de lexique (chaîne non fermée…) : ligne par ligne.</summary>
        private static List<Jeton> DecouperTolerant(string source)
        {
            var res = new List<Jeton>();
            var lignes = source.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lignes.Length; i++)
            {
                List<Jeton> js;
                try { js = AnalyseurLexical.Decouper(lignes[i]); }
                catch (ErreurAlgo) { js = new List<Jeton>(); }
                foreach (var x in js)
                {
                    if (x.Type == TypeJeton.FinFichier) continue;
                    res.Add(new Jeton(x.Type, x.Texte, x.Norme, x.Valeur, new Position(i + 1, x.Position.Colonne)));
                }
                res.Add(new Jeton(TypeJeton.FinLigne, "", "", null, new Position(i + 1, lignes[i].Length + 1)));
            }
            res.Add(new Jeton(TypeJeton.FinFichier, "", "", null, new Position(lignes.Length, 1)));
            return res;
        }

        // ── Recherche ──────────────────────────────────────────────────────

        /// <summary>Nom (identifiant ou mot-clé) qui couvre la position (ligne, colonne), ou null.</summary>
        public static string NomA(string source, int ligne, int colonne, out Emplacement emplacement)
        {
            emplacement = default;
            var carte = Analyser(source);
            var t = carte.Jetons.FirstOrDefault(x => x.Type == TypeJeton.Mot && x.Position.Ligne == ligne &&
                                                     colonne >= x.Position.Colonne && colonne <= x.Position.Colonne + x.Texte.Length);
            if (t == null) return null;
            emplacement = new Emplacement(t.Position.Ligne, t.Position.Colonne, t.Texte.Length);
            return t.Texte;
        }

        /// <summary>Définition du nom tel qu'il est vu depuis la ligne <paramref name="ligne"/> (à partir de 1), ou null.</summary>
        public static Definition TrouverDefinition(string source, string nom, int ligne)
        {
            if (string.IsNullOrWhiteSpace(nom)) return null;
            var carte = Analyser(source);
            string cle = Formateur.Normaliser(nom);
            var portee = carte.RoutineA(ligne);
            if (portee != null && portee.Locaux.TryGetValue(cle, out var local))
                return Def(local.jeton, local.parametre ? GenreDefinition.Parametre : GenreDefinition.VariableLocale, portee.Nom);
            var routine = carte.Routines.FirstOrDefault(r => Formateur.Normaliser(r.Nom) == cle);
            if (routine != null) return Def(routine.JetonNom, routine.EstFonction ? GenreDefinition.Fonction : GenreDefinition.Procedure, null);
            if (carte.Globaux.TryGetValue(cle, out var global))
                return Def(global.jeton, global.constante ? GenreDefinition.Constante : GenreDefinition.Variable, null);
            if (carte.NomsStructures.TryGetValue(cle, out var structure)) return Def(structure, GenreDefinition.Structure, null);
            return null;

            static Definition Def(Jeton j, GenreDefinition g, string routine) => new Definition
            {
                Emplacement = new Emplacement(j.Position.Ligne, j.Position.Colonne, j.Texte.Length), Genre = g, Nom = j.Texte, Routine = routine
            };
        }

        /// <summary>
        /// Toutes les occurrences du nom à renommer, vu depuis la ligne <paramref name="ligne"/> :
        /// dans sa fonction seulement s'il y est paramètre ou variable locale, sinon dans tout le fichier
        /// (sauf les fonctions qui ont leur propre variable de ce nom).
        /// </summary>
        public static List<Emplacement> Occurrences(string source, string nom, int ligne)
        {
            var res = new List<Emplacement>();
            if (string.IsNullOrWhiteSpace(nom)) return res;
            var carte = Analyser(source);
            string cle = Formateur.Normaliser(nom);
            var portee = carte.RoutineA(ligne);
            bool local = portee != null && portee.Locaux.ContainsKey(cle);
            var j = carte.Jetons;
            for (int k = 0; k < j.Count; k++)
            {
                var t = j[k];
                if (t.Type != TypeJeton.Mot || t.Norme != cle) continue;
                if (k > 0 && j[k - 1].EstSymbole(".")) continue;   // champ de structure « p.x »
                int l = t.Position.Ligne;
                if (carte.DansStructure(l)) continue;               // déclaration d'un champ
                if (local)
                {
                    if (!portee.Contient(l)) continue;
                }
                else
                {
                    var autre = carte.RoutineA(l);
                    if (autre != null && autre.Locaux.ContainsKey(cle)) continue;   // masqué par une variable locale
                }
                res.Add(new Emplacement(l, t.Position.Colonne, t.Texte.Length));
            }
            return res;
        }

        /// <summary>Vrai si <paramref name="nom"/> est un identifiant valide (lettre ou _, puis lettres, chiffres, _).</summary>
        public static bool EstIdentifiant(string nom) =>
            !string.IsNullOrEmpty(nom) && (char.IsLetter(nom[0]) || nom[0] == '_') && nom.All(c => char.IsLetterOrDigit(c) || c == '_');
    }
}
