using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Lexique;

namespace AlgoCraft.Core.Syntaxe
{
    /// <summary>
    /// Analyse syntaxique (descente récursive) : jetons → arbre <see cref="Programme"/>.
    /// La grammaire acceptée est décrite dans GRAMMAIRE.md. Les mots-clés sont reconnus sans tenir compte
    /// des majuscules ni des accents, en français et en anglais (Ecrire / Print, FinSi / EndIf…).
    /// La première erreur arrête l'analyse et lève une <see cref="ErreurAlgo"/> (ligne, colonne, explication).
    /// </summary>
    public sealed class AnalyseurSyntaxique
    {
        private readonly List<Jeton> _j;
        private int _p;
        private Programme _prog;
        private List<Declaration> _declarationsCourantes;   // où ranger une déclaration rencontrée dans un bloc
        private Routine _routineCourante;

        private readonly HashSet<string> _nomsRoutines = new HashSet<string>();
        private bool _anglais;   // mots-clés anglais (« If … Then ») : les correctifs proposent « Then » plutôt que « Alors »

        public AnalyseurSyntaxique(List<Jeton> jetons)
        {
            _j = jetons;
            // Noms des fonctions et procédures de l'utilisateur, connus d'avance : une procédure « Afficher »
            // ne doit pas être confondue avec l'instruction « Afficher » (synonyme d'Écrire).
            for (int k = 0; k + 1 < jetons.Count; k++)
                if (EstMot(jetons[k], "fonction", "function", "procedure") && jetons[k + 1].Type == TypeJeton.Mot)
                    _nomsRoutines.Add(jetons[k + 1].Norme);
        }

        public static Programme Analyser(string source)
        {
            var lexique = new AnalyseurLexical(source);
            var prog = new AnalyseurSyntaxique(lexique.Executer()).LireProgramme();
            prog.Source = source;
            prog.Commentaires.AddRange(lexique.Commentaires);
            return prog;
        }

        // ── Outils ───────────────────────────────────────────────────────────

        private Jeton Courant => _j[_p];
        private Jeton Voir(int n) => _j[Math.Min(_p + n, _j.Count - 1)];
        private Jeton Avancer() { var j = _j[_p]; if (_p < _j.Count - 1) _p++; return j; }

        private bool EstMot(params string[] mots) => Courant.Type == TypeJeton.Mot && mots.Contains(Courant.Norme);
        private static bool EstMot(Jeton j, params string[] mots) => j.Type == TypeJeton.Mot && mots.Contains(j.Norme);
        private bool EstSymbole(string s) => Courant.EstSymbole(s);
        private bool EstFinLigne => Courant.Type == TypeJeton.FinLigne || Courant.Type == TypeJeton.FinFichier;

        private void SauterFinsLigne() { while (Courant.Type == TypeJeton.FinLigne) Avancer(); }

        private ErreurAlgo Erreur(Jeton j, string message, string conseil = null) => new ErreurAlgo(j.Position, message, conseil);

        private Jeton AttendreSymbole(string s, string contexte, string conseil = null)
        {
            if (EstSymbole(s)) return Avancer();
            throw Erreur(Courant, $"« {s} » attendu {contexte}, mais on trouve {Decrire(Courant)}.", conseil);
        }

        private Jeton AttendreNom(string contexte)
        {
            if (Courant.Type == TypeJeton.Mot && !EstMotOperateur(Courant)) return Avancer();
            throw Erreur(Courant, $"Nom attendu {contexte}, mais on trouve {Decrire(Courant)}.");
        }

        private static string Decrire(Jeton j) => j.Type switch
        {
            TypeJeton.FinLigne => "la fin de la ligne",
            TypeJeton.FinFichier => "la fin du fichier",
            TypeJeton.Chaine => $"le texte \"{j.Texte}\"",
            TypeJeton.Entier or TypeJeton.Reel => $"le nombre {j.Texte}",
            _ => $"« {j.Texte} »"
        };

        /// <summary>Vrai si les jetons à partir de k forment le début d'une affectation : nom [indices] [.champ] &lt;-</summary>
        private bool EstDebutAffectation(int k)
        {
            if (_j[k].Type != TypeJeton.Mot) return false;
            k++;
            while (true)
            {
                var j = _j[Math.Min(k, _j.Count - 1)];
                if (j.EstSymbole("<-")) return true;
                if (j.EstSymbole("."))
                {
                    if (_j[Math.Min(k + 1, _j.Count - 1)].Type != TypeJeton.Mot) return false;
                    k += 2; continue;
                }
                if (j.EstSymbole("["))
                {
                    int prof = 0;
                    for (; k < _j.Count; k++)
                    {
                        var x = _j[k];
                        if (x.Type == TypeJeton.FinLigne || x.Type == TypeJeton.FinFichier) return false;
                        if (x.EstSymbole("[")) prof++;
                        else if (x.EstSymbole("]") && --prof == 0) break;
                    }
                    k++; continue;
                }
                return false;
            }
        }

        private static bool EstMotOperateur(Jeton j) =>
            EstMot(j, "et", "and", "ou", "or", "non", "not", "div", "mod", "modulo", "vrai", "true", "faux", "false");

        /// <summary>Fin d'instruction : retour à la ligne, « ; », ou mot-clé fermant un bloc sur la même ligne.</summary>
        private void FinInstruction(string apres)
        {
            if (EstFinLigne) { SauterFinsLigne(); return; }
            if (DetecterFermeture(out _, out _) != null) return;
            throw Erreur(Courant, $"Fin de ligne attendue après {apres}, mais on trouve {Decrire(Courant)}.",
                "Une seule instruction par ligne (ou séparez-les par « ; »).");
        }

        // ── Mots-clés fermant un bloc ────────────────────────────────────────

        /// <summary>
        /// Reconnaît un mot-clé de fin de bloc à la position courante, en un ou plusieurs mots
        /// (« FinSi », « Fin Si », « End If »…). Renvoie le genre ("si", "pour", "tantque", "fonction",
        /// "procedure", "structure", "jusqua", "sinon", "sinonsi", "fin") et le nombre de jetons qu'il occupe.
        /// </summary>
        private string DetecterFermeture(out int nbJetons, out Jeton jeton)
        {
            jeton = Courant;
            nbJetons = 1;
            if (Courant.Type != TypeJeton.Mot) return null;
            if (EstDebutAffectation(_p)) return null;   // « fin <- 10 » : une variable nommée fin
            string m = Courant.Norme;
            Jeton j1 = Voir(1), j2 = Voir(2), j3 = Voir(3);

            switch (m)
            {
                case "finsi": case "endif": case "fsi": return "si";
                case "finpour": case "endfor": case "fpour": case "suivant": case "next": return "pour";
                case "fintantque": case "fintq": case "ftq": case "endwhile": case "wend": return "tantque";
                case "finrepeter": case "endrepeat": case "frepeter": return "repeter";
                case "finfonction": case "endfunction": case "ffonction": return "fonction";
                case "finprocedure": case "endprocedure": case "fprocedure": return "procedure";
                case "finstructure": case "endstruct": case "endstructure": case "fintype": case "endtype":
                case "finenregistrement": case "endrecord": return "structure";
                case "jusqua": case "until": case "jusque": return "jusqua";
                case "sinonsi": case "elseif": case "elsif": return "sinonsi";
                case "sinon": case "else":
                    if (EstMot(j1, "si", "if")) { nbJetons = 2; return "sinonsi"; }
                    return "sinon";
                case "fin": case "end":
                    if (j1.Type == TypeJeton.Mot)
                    {
                        switch (j1.Norme)
                        {
                            case "si": case "if": nbJetons = 2; return "si";
                            case "pour": case "for": nbJetons = 2; return "pour";
                            case "tantque": case "while": nbJetons = 2; return "tantque";
                            case "tant":
                                nbJetons = EstMot(j2, "que") ? 3 : 2; return "tantque";
                            case "repeter": case "repeat": nbJetons = 2; return "repeter";
                            case "fonction": case "function": nbJetons = 2; return "fonction";
                            case "procedure": nbJetons = 2; return "procedure";
                            case "structure": case "struct": case "type": case "enregistrement": case "record":
                                nbJetons = 2; return "structure";
                        }
                    }
                    return "fin";
            }
            _ = j3;
            return null;
        }

        private static string NomFermeture(string genre) => genre switch
        {
            "si" => "FinSi",
            "pour" => "FinPour",
            "tantque" => "FinTantQue",
            "repeter" => "FinRepeter",
            "fonction" => "FinFonction",
            "procedure" => "FinProcedure",
            "structure" => "FinStructure",
            "jusqua" => "Jusqu'à",
            "fin" => "Fin",
            _ => genre
        };

        // ── Programme ────────────────────────────────────────────────────────

        public Programme LireProgramme()
        {
            LireToutLeProgramme();
            PlacerInitialisations(_prog.Variables, _prog.Corps);
            return _prog;
        }

        // ── Valeurs initiales : « x : entier <- 5 », « t : tableau[3] de entier <- {1, 2, 3} » ──

        private readonly Dictionary<List<Declaration>, List<Instruction>> _initialisations = new Dictionary<List<Declaration>, List<Instruction>>();

        /// <summary>Les valeurs données dans les déclarations deviennent des affectations en tête du corps.</summary>
        private void PlacerInitialisations(List<Declaration> declarations, Bloc corps)
        {
            if (_initialisations.TryGetValue(declarations, out var liste)) corps.Instructions.InsertRange(0, liste);
        }

        /// <summary>« &lt;- valeur » après une déclaration (ou rien). Le tableau déclaré sans taille prend celle de ses valeurs.</summary>
        private List<Instruction> LireValeurInitiale(List<Jeton> noms, TypeAlgo type)
        {
            bool sansTaille = type.EstTableau && !type.EstListe && type.Dimensions.Count == 0;
            if (!EstSymbole("<-") && !EstSymbole("="))
            {
                if (sansTaille) throw Erreur(Courant, "Taille du tableau manquante.", "Exemple : t : tableau[10] de entier");
                return null;
            }
            var signe = Avancer();
            if (EstFinLigne) throw Erreur(signe, "Valeur manquante après « <- ».", "Exemple : x <- 5");
            var valeur = LireValeur();
            if (sansTaille)
            {
                int nb = 1;
                for (var v = valeur as TableauExpr; v != null && v.Elements.Count > 0 && v.Elements[0] is TableauExpr w; v = w) nb++;
                var tailles = (valeur as TableauExpr)?.Tailles(nb);
                if (tailles == null || tailles.Any(n => n == 0))
                    throw Erreur(signe, "La taille du tableau ne peut pas être déduite de ces valeurs.", "Exemple : t : tableau de entier <- {1, 2, 3}");
                type.FixerTailles(tailles, signe.Position);
            }
            return noms.Select(n => (Instruction)new Affectation
            {
                Cible = new VariableExpr { Nom = n.Texte, Position = n.Position }, Valeur = valeur, Position = n.Position, DansDeclaration = true
            }).ToList();
        }

        private void RangerInitialisations(List<Declaration> cible, List<Instruction> valeurs)
        {
            if (valeurs == null) return;
            if (!_initialisations.TryGetValue(cible, out var liste)) _initialisations[cible] = liste = new List<Instruction>();
            liste.AddRange(valeurs);
        }

        /// <summary>Valeur à droite de « &lt;- » : une expression, ou les valeurs d'un tableau « {1, 2, 3} » (« [1, 2, 3] » est accepté).</summary>
        private Expression LireValeur() => EstSymbole("{") || EstSymbole("[") ? LireValeursTableau() : LireExpression();

        private TableauExpr LireValeursTableau()
        {
            var ouvrante = Avancer();
            string fermante = ouvrante.EstSymbole("{") ? "}" : "]";
            var t = new TableauExpr { Position = ouvrante.Position };
            SauterFinsLigne();   // les valeurs peuvent s'écrire sur plusieurs lignes
            while (!EstSymbole(fermante))
            {
                t.Elements.Add(LireValeur());
                SauterFinsLigne();
                if (EstSymbole(fermante)) break;
                AttendreSymbole(",", "entre deux valeurs du tableau", "Exemple : t <- {1, 2, 3}");
                SauterFinsLigne();
            }
            Avancer();
            return t;
        }

        private Programme LireToutLeProgramme()
        {
            _prog = new Programme { Position = Courant.Position };
            _declarationsCourantes = _prog.Variables;
            SauterFinsLigne();

            if (EstMot("algorithme", "algorithm", "algo", "programme", "program"))
            {
                Avancer();
                var mots = new List<string>();
                while (!EstFinLigne) mots.Add(Avancer().Texte);
                if (mots.Count > 0) _prog.Nom = string.Join("_", mots);
                SauterFinsLigne();
            }

            // Sections avant le corps principal
            while (true)
            {
                SauterFinsLigne();
                if (Courant.Type == TypeJeton.FinFichier) return _prog;
                if (LireDefinitionOuSection()) continue;
                break;
            }

            if (EstMot("debut", "begin", "start"))
            {
                Avancer();
                FinInstruction("« Début »");
                _prog.Corps = LireBloc(Courant.Position, "Début", "fin");
                AttendreFermeture("fin", "Début", _prog.Corps.Position);
                while (!EstFinLigne) Avancer();   // « Fin NomAlgorithme » ou « Fin. »
                SauterFinsLigne();
            }
            else
            {
                // Pas de « Début » : les instructions de premier niveau forment le programme
                _prog.Corps = LireBloc(Courant.Position, null, "fin");
                if (DetecterFermeture(out int n, out _) == "fin") { for (int i = 0; i < n; i++) Avancer(); while (!EstFinLigne) Avancer(); }
            }

            // Après « Fin » : seulement des fonctions, procédures et structures
            while (true)
            {
                SauterFinsLigne();
                if (Courant.Type == TypeJeton.FinFichier) break;
                if (EstMot("algorithme", "algorithm", "programme", "program"))
                    throw Erreur(Courant, "Un second « Algorithme » commence ici : un fichier ne peut contenir qu'un seul algorithme.",
                        "Placez chaque algorithme dans son propre fichier (ou dans un nouvel onglet).");
                if (EstMot("fonction", "function", "procedure", "structure", "struct", "type", "enregistrement", "record"))
                {
                    LireDefinitionOuSection();
                    continue;
                }
                throw Erreur(Courant, $"{Decrire(Courant)} se trouve après la « Fin » de l'algorithme.",
                    "Seules des fonctions, procédures ou structures peuvent suivre « Fin ».");
            }
            return _prog;
        }

        /// <summary>Lit une section Variables / Constantes ou une définition (structure, fonction, procédure). Renvoie false sinon.</summary>
        private bool LireDefinitionOuSection()
        {
            // Version 5 : Importer "outils.agc" (fonctions et procédures d'un autre fichier)
            if (EstMot("importer", "import", "inclure", "include", "utiliser") && Voir(1).Type == TypeJeton.Chaine)
            {
                var mot = Avancer();
                var chemin = Avancer();
                _prog.Importations.Add(new Importation { Chemin = (string)chemin.Valeur, Position = mot.Position });
                FinInstruction("« Importer »");
                return true;
            }
            if (EstMot("variables", "variable", "var", "vars", "declarations", "declaration", "lexique"))
            {
                Avancer();
                if (EstSymbole(":")) Avancer();
                FinInstruction("« Variables »");
                LireSectionDeclarations(_declarationsCourantes);
                return true;
            }
            if (EstMot("constantes", "constante", "const", "constants", "constant"))
            {
                Avancer();
                if (EstSymbole(":")) Avancer();
                FinInstruction("« Constantes »");
                LireSectionConstantes();
                return true;
            }
            if (EstMot("structure", "struct", "enregistrement", "record") ||
                (EstMot("type") && Voir(1).Type == TypeJeton.Mot && !EstMot(Voir(1), "de")))
            {
                LireStructure();
                return true;
            }
            if (EstMot("fonction", "function")) { LireRoutine(true); return true; }
            if (EstMot("procedure")) { LireRoutine(false); return true; }
            return false;
        }

        private void LireSectionDeclarations(List<Declaration> cible)
        {
            while (true)
            {
                SauterFinsLigne();
                if (!RessembleADeclaration()) return;
                RangerInitialisations(cible, LireLigneDeclaration(cible));
            }
        }

        private void LireSectionConstantes()
        {
            while (true)
            {
                SauterFinsLigne();
                if (Courant.Type != TypeJeton.Mot || !(Voir(1).EstSymbole("=") || Voir(1).EstSymbole("<-") || Voir(1).EstSymbole(":"))) return;
                if (Voir(1).EstSymbole(":") && !RessembleAConstanteTypee()) return;
                var nom = AttendreNom("pour la constante");
                if (EstSymbole(":")) { Avancer(); LireType(false); }   // « N : entier = 10 » : le type est déduit de la valeur
                if (!EstSymbole("=") && !EstSymbole("<-"))
                    throw Erreur(Courant, $"« = » attendu après le nom de la constante « {nom.Texte} ».", "Exemple : N = 10");
                Avancer();
                var valeur = LireExpression();
                _prog.Constantes.Add(new Constante { Nom = nom.Texte, Valeur = valeur, Position = nom.Position });
                FinInstruction($"la constante « {nom.Texte} »");
            }
        }

        private bool RessembleAConstanteTypee()
        {
            // N : entier = 10
            int k = 2;
            while (Voir(k).Type == TypeJeton.Mot) k++;
            return Voir(k).EstSymbole("=") || Voir(k).EstSymbole("<-");
        }

        /// <summary>« a, b : entier », « t : tableau[5] de reel », « Tableau t[5] : entier », « t[5] : entier ».</summary>
        private bool RessembleADeclaration()
        {
            if (Courant.Type != TypeJeton.Mot || EstMotOperateur(Courant)) return false;
            if (EstMot("tableau", "array") && Voir(1).Type == TypeJeton.Mot && Voir(2).EstSymbole("[")) return true;
            var s = Voir(1);
            if (s.EstSymbole(":")) return true;
            if (s.EstSymbole(","))
            {
                // a, b, c : entier
                int k = 1;
                while (Voir(k).EstSymbole(",") && Voir(k + 1).Type == TypeJeton.Mot) k += 2;
                return Voir(k).EstSymbole(":");
            }
            if (s.EstSymbole("["))
            {
                int k = 1, prof = 0;
                for (; Voir(k).Type != TypeJeton.FinLigne && Voir(k).Type != TypeJeton.FinFichier; k++)
                {
                    if (Voir(k).EstSymbole("[")) prof++;
                    else if (Voir(k).EstSymbole("]") && --prof == 0) break;
                }
                return Voir(k + 1).EstSymbole(":");
            }
            return false;
        }

        /// <summary>Lit une ligne de déclaration ; renvoie les affectations des valeurs initiales (null s'il n'y en a pas).</summary>
        private List<Instruction> LireLigneDeclaration(List<Declaration> cible)
        {
            // Forme « Tableau t[5] : entier » ou « t[5] : entier »
            bool formeTableau = EstMot("tableau", "array") && Voir(1).Type == TypeJeton.Mot && Voir(2).EstSymbole("[");
            if (formeTableau || (Courant.Type == TypeJeton.Mot && Voir(1).EstSymbole("[")))
            {
                if (formeTableau) Avancer();
                var nom = AttendreNom("pour le tableau");
                var (dims, nb) = LireDimensions(false);
                if (EstSymbole(":")) Avancer();
                else if (EstMot("de", "of")) Avancer();
                else throw Erreur(Courant, $"« : » attendu après « {nom.Texte}[…] ».", "Exemple : t : tableau[10] de entier");
                var elem = LireTypeElement();
                var typeTableau = TypeAlgo.Tableau(elem, dims, nb);
                cible.Add(new Declaration { Nom = nom.Texte, Type = typeTableau, Position = nom.Position });
                var initiales = LireValeurInitiale(new List<Jeton> { nom }, typeTableau);
                FinInstruction($"la déclaration de « {nom.Texte} »");
                return initiales;
            }

            var noms = new List<Jeton> { AttendreNom("dans la déclaration") };
            while (EstSymbole(",")) { Avancer(); noms.Add(AttendreNom("après la virgule")); }
            AttendreSymbole(":", $"après « {string.Join(", ", noms.Select(n => n.Texte))} »", "Exemple : age : entier");
            var type = LireType(false);
            var valeurs = LireValeurInitiale(noms, type);
            foreach (var n in noms)
                cible.Add(new Declaration { Nom = n.Texte, Type = type, Position = n.Position });
            FinInstruction($"la déclaration de « {noms[0].Texte} »");
            return valeurs;
        }

        /// <summary>Type d'une variable ou d'un paramètre.</summary>
        private TypeAlgo LireType(bool pourParametre)
        {
            // Version 5 : liste (taille variable), pile et file sont des listes
            if (EstMot("liste", "list", "pile", "stack", "file", "queue") && EstMot(Voir(1), "de", "of", "d"))
            {
                Avancer(); Avancer();
                var element = LireTypeElement();
                return TypeAlgo.Liste(element);
            }
            if (EstMot("tableau", "array", "vecteur", "matrice"))
            {
                var mot = Avancer();
                List<Expression> dims; int nb;
                // Sans taille : permis pour un paramètre, ou si les valeurs suivent (« t : tableau de entier <- {1, 2, 3} »)
                if (EstSymbole("[") && !(Voir(1).EstSymbole("]") && !pourParametre)) (dims, nb) = LireDimensions(pourParametre);
                else { if (EstSymbole("[")) { Avancer(); Avancer(); } dims = new List<Expression>(); nb = 1; }
                if (EstMot("de", "of", "d")) Avancer();
                else throw Erreur(Courant, $"« de » attendu après « {mot.Texte}[…] ».", "Exemple : tableau[10] de entier");
                var elem = LireTypeElement();
                return TypeAlgo.Tableau(elem, dims, nb);
            }
            return LireTypeElement();
        }

        private TypeAlgo LireTypeElement()
        {
            if (Courant.Type != TypeJeton.Mot)
                throw Erreur(Courant, $"Type attendu, mais on trouve {Decrire(Courant)}.", "Types possibles : entier, reel, chaine, booleen, ou le nom d'une structure.");
            var j = Avancer();
            switch (j.Norme)
            {
                case "entier": case "entiers": case "integer": case "int": case "naturel": case "long":
                    return TypeAlgo.Entier;
                case "reel": case "reels": case "real": case "float": case "double": case "decimal": case "nombre":
                    return TypeAlgo.Reel;
                case "chaine": case "chaines": case "string": case "texte": case "caractere": case "caracteres": case "char": case "car":
                    if (j.Norme.StartsWith("chaine") && EstMot("de") && EstMot(Voir(1), "caractere", "caracteres")) { Avancer(); Avancer(); }
                    return TypeAlgo.Chaine;
                case "chainedecaracteres":
                    return TypeAlgo.Chaine;
                case "booleen": case "booleens": case "boolean": case "bool": case "logique":
                    return TypeAlgo.Booleen;
                case "tableau": case "array":
                    throw Erreur(j, "Un tableau ne peut pas contenir d'autres tableaux.", "Utilisez un tableau à plusieurs dimensions : tableau[3, 4] de entier");
                default:
                    if (EstMotOperateur(j)) throw Erreur(j, $"« {j.Texte} » n'est pas un type.");
                    return TypeAlgo.DeStructure(j.Texte, j.Position);
            }
        }

        private (List<Expression>, int) LireDimensions(bool pourParametre)
        {
            AttendreSymbole("[", "pour la taille du tableau");
            var dims = new List<Expression>();
            int nb = 1;
            if (pourParametre && (EstSymbole("]") || EstSymbole(",")))
            {
                while (EstSymbole(",")) { Avancer(); nb++; }
                AttendreSymbole("]", "à la fin des dimensions");
                return (dims, nb);
            }
            dims.Add(LireTaille());
            while (EstSymbole(",") || (EstSymbole("]") && Voir(1).EstSymbole("[")))
            {
                if (EstSymbole("]")) Avancer();
                Avancer();
                dims.Add(LireTaille());
            }
            AttendreSymbole("]", "après la taille du tableau");
            return (dims, dims.Count);
        }

        private Expression LireTaille()
        {
            var e = LireExpression();
            if (EstSymbole(".."))
                throw Erreur(Courant, "Les bornes « début..fin » ne sont pas prises en charge.",
                    "Donnez le nombre de cases : tableau[10] de entier (indices de 0 à 9).");
            return e;
        }

        private void LireStructure()
        {
            var debut = Avancer();   // Structure / Type / Enregistrement
            var nom = AttendreNom("après « Structure »");
            if (EstSymbole("=")) Avancer();
            if (EstMot("structure", "enregistrement", "record")) Avancer();
            FinInstruction($"« Structure {nom.Texte} »");
            var def = new StructureDef { Nom = nom.Texte, Position = nom.Position };
            while (true)
            {
                SauterFinsLigne();
                if (DetecterFermeture(out int n, out _) == "structure") { for (int i = 0; i < n; i++) Avancer(); break; }
                if (Courant.Type == TypeJeton.FinFichier)
                    throw Erreur(debut, $"« FinStructure » manquant pour la structure « {nom.Texte} ».");
                if (!RessembleADeclaration())
                    throw Erreur(Courant, $"Champ attendu dans la structure « {nom.Texte} », mais on trouve {Decrire(Courant)}.", "Exemple : x : reel");
                var signeValeur = Courant;
                if (LireLigneDeclaration(def.Champs) != null)
                    throw Erreur(signeValeur, "Une valeur initiale ne peut pas être donnée à un champ de structure.",
                        "Donnez la valeur après « Début » : p.x <- …");
            }
            if (EstMot(nom.Norme)) Avancer();
            FinInstruction("« FinStructure »");
            _prog.Structures.Add(def);
        }

        private void LireRoutine(bool estFonction)
        {
            var motCle = Avancer();
            if (_routineCourante != null)
                throw Erreur(motCle, $"Impossible de définir une {(estFonction ? "fonction" : "procédure")} à l'intérieur de « {_routineCourante.Nom} ».",
                    $"Placez-la avant ou après « {_routineCourante.Nom} ».");
            var nom = AttendreNom(estFonction ? "après « Fonction »" : "après « Procédure »");
            var r = new Routine { Nom = nom.Texte, Position = nom.Position };

            if (EstSymbole("("))
            {
                Avancer();
                if (!EstSymbole(")")) LireParametres(r);
                AttendreSymbole(")", "à la fin des paramètres");
            }
            if (EstSymbole(":") || EstMot("retourne", "retourner", "renvoie", "returns", "return") || EstSymbole("-"))
            {
                if (EstSymbole("-")) { Avancer(); AttendreSymbole(">", "dans « -> »"); }
                else Avancer();
                if (!estFonction)
                    throw Erreur(Courant, $"Une procédure ne renvoie pas de valeur : « {nom.Texte} » ne peut pas avoir de type de retour.",
                        "Utilisez « Fonction » si elle doit renvoyer un résultat.");
                r.TypeRetour = LireType(false);
                if (r.TypeRetour.EstTableau)
                    throw Erreur(nom, "Une fonction ne peut pas renvoyer un tableau.", "Passez le tableau en paramètre à une procédure qui le remplit.");
            }
            else if (estFonction)
            {
                throw Erreur(Courant, $"Type de retour manquant pour la fonction « {nom.Texte} ».",
                    $"Exemple : Fonction {nom.Texte}(n : entier) : entier");
            }
            FinInstruction($"l'en-tête de « {nom.Texte} »");

            _routineCourante = r;
            var sauvegarde = _declarationsCourantes;
            _declarationsCourantes = r.Locales;
            try
            {
                SauterFinsLigne();
                while (EstMot("variables", "variable", "var", "vars", "declarations", "lexique"))
                {
                    Avancer(); if (EstSymbole(":")) Avancer();
                    FinInstruction("« Variables »");
                    LireSectionDeclarations(r.Locales);
                    SauterFinsLigne();
                }
                bool avecDebut = false;
                if (EstMot("debut", "begin", "debutfonction", "debutprocedure"))
                {
                    avecDebut = true; Avancer(); FinInstruction("« Début »");
                }
                string genre = estFonction ? "fonction" : "procedure";
                r.Corps = avecDebut
                    ? LireBloc(motCle.Position, estFonction ? "Fonction" : "Procédure", genre, "fin")
                    : LireBloc(motCle.Position, estFonction ? "Fonction" : "Procédure", genre);
                string ferme = DetecterFermeture(out int n, out _);
                for (int i = 0; i < n; i++) Avancer();
                if (ferme == "fin")
                {
                    // « Début … Fin » puis éventuellement « FinFonction »
                    while (!EstFinLigne) Avancer();
                    int sauve = _p;
                    SauterFinsLigne();
                    if (DetecterFermeture(out int n2, out _) == genre) { for (int i = 0; i < n2; i++) Avancer(); }
                    else _p = sauve;
                }
                if (EstMot(nom.Norme)) Avancer();
                FinInstruction($"la fin de « {nom.Texte} »");
            }
            finally
            {
                _routineCourante = null;
                _declarationsCourantes = sauvegarde;
            }
            PlacerInitialisations(r.Locales, r.Corps);
            _prog.Routines.Add(r);
        }

        private void LireParametres(Routine r)
        {
            while (true)
            {
                // Mode de passage : « E x » (valeur, par défaut), « S x » (sortie), « E/S x », « var x », « ref x » (référence)
                ModePassage mode = ModePassage.Entree;
                bool explicite = false;
                if (EstMot("e") && Voir(1).EstSymbole("/") && EstMot(Voir(2), "s") && Voir(3).Type == TypeJeton.Mot)
                { Avancer(); Avancer(); Avancer(); mode = ModePassage.EntreeSortie; explicite = true; }
                else if (EstMot("es", "var", "ref", "entreesortie", "inout", "modifie", "modifiable") && Voir(1).Type == TypeJeton.Mot)
                { Avancer(); mode = ModePassage.EntreeSortie; explicite = true; }
                else if (EstMot("s", "sortie", "out", "resultat") && Voir(1).Type == TypeJeton.Mot)
                { Avancer(); mode = ModePassage.Sortie; explicite = true; }
                else if (EstMot("e", "entree", "donnee", "in", "val", "valeur") && Voir(1).Type == TypeJeton.Mot)
                { Avancer(); explicite = true; }

                var noms = new List<Jeton> { AttendreNom("pour le paramètre") };
                while (EstSymbole(",") && Voir(1).Type == TypeJeton.Mot && (Voir(2).EstSymbole(",") || Voir(2).EstSymbole(":") || Voir(2).EstSymbole(")")))
                {
                    Avancer();
                    noms.Add(AttendreNom("après la virgule"));
                }
                TypeAlgo type = TypeAlgo.Entier;   // type par défaut, comme l'ancien interpréteur
                if (EstSymbole(":")) { Avancer(); type = LireType(true); }
                foreach (var n in noms)
                    r.Parametres.Add(new Parametre { Nom = n.Texte, Type = type, Position = n.Position, Mode = mode, ModeExplicite = explicite });
                if (EstSymbole(",") || EstSymbole(";")) { Avancer(); continue; }
                if (Courant.Type == TypeJeton.FinLigne && Voir(1).Type == TypeJeton.Mot)
                {
                    // « a : entier; b : reel » : le « ; » est lu comme une fin de ligne par l'analyseur lexical
                    Avancer(); continue;
                }
                return;
            }
        }

        // ── Blocs et instructions ────────────────────────────────────────────

        /// <summary>Lit des instructions jusqu'à l'un des mots de fermeture attendus (non consommé).</summary>
        private Bloc LireBloc(Position ouverture, string nomOuverture, params string[] fermetures)
        {
            var bloc = new Bloc { Position = Courant.Position, LigneDebut = ouverture.Ligne };
            while (true)
            {
                SauterFinsLigne();
                bloc.LigneFin = Courant.Type == TypeJeton.FinFichier ? int.MaxValue : Courant.Position.Ligne;
                if (Courant.Type == TypeJeton.FinFichier)
                {
                    if (nomOuverture == null) return bloc;
                    string fermeture = NomFermeture(fermetures[0]);
                    throw new ErreurAlgo(ouverture, $"« {fermeture} » manquant pour « {nomOuverture} » (ligne {ouverture.Ligne}).",
                        $"Chaque « {nomOuverture} » doit être fermé par « {fermeture} ».")
                        .Avec(fermetures[0] == "jusqua" ? null : Correctif.InsererLigneAvant(0, fermeture, ouverture.Ligne, $"Ajouter « {fermeture} » à la fin"));
                }
                string f = DetecterFermeture(out _, out var jf);
                if (f != null)
                {
                    if (fermetures.Contains(f)) return bloc;
                    if (f == "sinon" || f == "sinonsi")
                        throw Erreur(jf, $"« {jf.Texte} » sans « Si » correspondant.",
                            "« Sinon » ne peut apparaître qu'entre « Si … Alors » et « FinSi ».");
                    var erreur = Erreur(jf, $"« {jf.Texte} » inattendu" +
                        (nomOuverture != null ? $" : le bloc « {nomOuverture} » ouvert ligne {ouverture.Ligne} attend « {NomFermeture(fermetures[0])} »." : "."),
                        nomOuverture == null || fermetures[0] == "fin"
                            ? $"Aucun bloc ouvert ne se ferme par « {jf.Texte} » : il est en trop, ou le début de son bloc manque."
                            : $"Fermez d'abord « {nomOuverture} » (ligne {ouverture.Ligne}) avec « {NomFermeture(fermetures[0])} ».");
                    // Bloc resté ouvert : on propose de le fermer juste avant ; mot de fermeture en trop : de le retirer
                    if (nomOuverture != null && fermetures[0] != "fin" && fermetures[0] != "jusqua")
                        erreur.Avec(Correctif.InsererLigneAvant(jf.Position.Ligne, NomFermeture(fermetures[0]), ouverture.Ligne,
                            $"Fermer « {nomOuverture} » : ajouter « {NomFermeture(fermetures[0])} » avant la ligne {jf.Position.Ligne}"));
                    if (f != "fin")
                        erreur.Avec(Correctif.SupprimerLigne(jf.Position.Ligne, $"Supprimer la ligne {jf.Position.Ligne} (« {jf.Texte} » en trop)"));
                    throw erreur;
                }
                var instr = LireInstruction();
                if (instr != null) bloc.Instructions.Add(instr);
                if (_enAttente.Count > 0) { bloc.Instructions.AddRange(_enAttente); _enAttente.Clear(); }
            }
        }

        private void AttendreFermeture(string genre, string nomOuverture, Position ouverture)
        {
            string f = DetecterFermeture(out int n, out var j);
            if (f != genre)
                throw Erreur(j, $"« {NomFermeture(genre)} » attendu pour fermer « {nomOuverture} » (ligne {ouverture.Ligne}).")
                    .Avec(genre == "jusqua" ? null : Correctif.InsererLigneAvant(j.Type == TypeJeton.FinFichier ? 0 : j.Position.Ligne, NomFermeture(genre), ouverture.Ligne));
            for (int i = 0; i < n; i++) Avancer();
        }

        /// <summary>« a, b : entier &lt;- 5 » dans un bloc donne deux affectations : la suite attend ici.</summary>
        private readonly List<Instruction> _enAttente = new List<Instruction>();

        private Instruction LireInstruction()
        {
            var j = Courant;

            if (j.Type != TypeJeton.Mot)
            {
                if (j.Type == TypeJeton.Chaine)
                    throw Erreur(j, "Un texte seul n'est pas une instruction.", $"Pour l'afficher : Ecrire(\"{j.Texte}\")")
                        .Avec(Correctif.Envelopper(j.Position, "Ecrire({0})", "Afficher ce texte avec Ecrire(…)"));
                throw Erreur(j, $"Instruction attendue, mais on trouve {Decrire(j)}.");
            }

            // Définitions et déclarations rencontrées dans un bloc
            if (LireDefinitionOuSection()) return null;
            if (RessembleADeclaration())
            {
                // Déclaration au milieu des instructions : sa valeur est donnée à cet endroit
                var valeurs = LireLigneDeclaration(_declarationsCourantes);
                if (valeurs == null) return null;
                foreach (Affectation v in valeurs) v.DansDeclaration = false;
                _enAttente.AddRange(valeurs.Skip(1));
                return valeurs[0];
            }

            // Une variable qui porte le nom d'un mot-clé (« debut <- 0 », « fin[i] <- 1 ») ou une routine de l'utilisateur
            if (EstDebutAffectation(_p) && !EstMot("retour", "retourne", "retourner", "return", "renvoyer", "renvoie"))
                return LireAppelOuAffectation();
            if (_nomsRoutines.Contains(j.Norme) && (Voir(1).EstSymbole("(") || Voir(1).Type == TypeJeton.FinLigne || Voir(1).Type == TypeJeton.FinFichier))
                return LireAppelOuAffectation();

            switch (j.Norme)
            {
                case "si": case "if":
                    return LireSi();
                case "pour": case "for":
                    // « Pour Chaque x Dans t » (« For Each x In t »)
                    if (EstMot(Voir(1), "chaque", "each") && Voir(2).Type == TypeJeton.Mot && EstMot(Voir(3), "dans", "in", "de", "of"))
                        return LirePourChaque();
                    if (Voir(1).Type == TypeJeton.Mot && !Voir(1).EstSymbole("<-")) return LirePour();
                    break;
                case "tantque": case "while":
                    return LireTantQue(1);
                case "tant":
                    if (EstMot(Voir(1), "que")) return LireTantQue(2);
                    break;
                case "repeter": case "repeat":
                    if (Voir(1).Type == TypeJeton.FinLigne) return LireRepeter();
                    if (!Voir(1).EstSymbole("<-") && !Voir(1).EstSymbole("(")) return LireRepeterFois();
                    break;
                case "sortir": case "break": case "quitter":
                    if (Voir(1).Type == TypeJeton.FinLigne || Voir(1).Type == TypeJeton.FinFichier || EstMot(Voir(1), "de", "boucle"))
                        return LireInterruption(false);
                    break;
                case "continuer": case "continue":
                    if (Voir(1).Type == TypeJeton.FinLigne || Voir(1).Type == TypeJeton.FinFichier) return LireInterruption(true);
                    break;
                case "ecrire": case "afficher": case "print": case "write": case "writeln": case "ecrireln": case "printf": case "println":
                    if (!Voir(1).EstSymbole("<-")) return LireEcriture();
                    break;
                case "lire": case "saisir": case "read": case "input": case "readln": case "scanf":
                    if (!Voir(1).EstSymbole("<-")) return LireLecture();
                    break;
                case "retourne": case "retourner": case "renvoyer": case "renvoie": case "return": case "retour":
                    return LireRetour();
                case "appeler": case "call": case "executer":
                    if (Voir(1).Type == TypeJeton.Mot) { Avancer(); return LireAppelOuAffectation(); }
                    break;
                case "debut": case "begin":
                    throw Erreur(j, "« Début » inattendu ici.", "« Début » ne s'écrit qu'une fois, avant les instructions de l'algorithme.");
                case "alors": case "then":
                    throw Erreur(j, "« Alors » inattendu : il doit suivre la condition d'un « Si » sur la même ligne.");
            }
            return LireAppelOuAffectation();
        }

        private Instruction LireAppelOuAffectation()
        {
            var debut = Courant;
            var cible = LirePostfixe();

            if (EstSymbole("<-"))
            {
                var fleche = Avancer();
                if (!(cible is VariableExpr || cible is IndexExpr || cible is ChampExpr))
                    throw Erreur(debut, "On ne peut affecter une valeur qu'à une variable, une case de tableau ou un champ.");
                if (EstFinLigne) throw Erreur(fleche, $"Valeur manquante après « <- ».", "Exemple : x <- 5");
                var valeur = LireValeur();
                FinInstruction("l'affectation");
                return new Affectation { Cible = cible, Valeur = valeur, Position = debut.Position };
            }
            if (EstSymbole("=") && (cible is VariableExpr || cible is IndexExpr || cible is ChampExpr))
                throw Erreur(Courant, "« = » compare deux valeurs ; pour affecter, utilisez la flèche « <- ».",
                    $"Exemple : {debut.Texte} <- …")
                    .Avec(Correctif.Remplacer(Courant.Position, Courant.Texte, "<-"));
            if (cible is AppelExpr appel)
            {
                FinInstruction($"l'appel de « {appel.Nom} »");
                return new AppelInstruction { Appel = appel, Position = debut.Position };
            }
            if (cible is VariableExpr v && EstFinLigneOuFermeture())
            {
                // Procédure sans parenthèses : « Afficher »
                FinInstruction($"« {v.Nom} »");
                return new AppelInstruction { Appel = new AppelExpr { Nom = v.Nom, Position = v.Position }, Position = debut.Position };
            }
            if (debut.Type == TypeJeton.Mot && (Courant.Type == TypeJeton.Mot || Courant.Type == TypeJeton.Chaine || Courant.Type == TypeJeton.Entier))
            {
                string proche = Suggestions.Meilleur(debut.Texte, MotsInstructions);
                string conseil = proche != null ? $"Vouliez-vous dire « {proche} » ?" : "Vérifiez l'orthographe de l'instruction.";
                throw Erreur(debut, $"Instruction « {debut.Texte} » inconnue.", conseil)
                    .Avec(proche != null ? Correctif.Remplacer(debut.Position, debut.Texte, proche) : null);
            }
            throw Erreur(Courant, $"Instruction incomplète : {Decrire(Courant)} inattendu après « {debut.Texte} ».",
                "Une affectation s'écrit : variable <- valeur");
        }

        private bool EstFinLigneOuFermeture() => EstFinLigne || DetecterFermeture(out _, out _) != null;

        private static readonly string[] MotsInstructions =
        {
            "Ecrire", "Lire", "Si", "Sinon", "FinSi", "Pour", "FinPour", "TantQue", "FinTantQue", "Repeter", "Jusqua",
            "FinRepeter", "Sortir", "Continuer", "Chaque", "Retourne", "Fonction", "FinFonction", "Procedure", "FinProcedure", "Variables", "Debut", "Fin", "Structure"
        };

        private Si LireSi()
        {
            var motSi = Avancer();
            _anglais = motSi.Norme == "if";
            var si = new Si { Position = motSi.Position };
            var cond = LireCondition("Si");
            si.Branches.Add(new BrancheSi { Condition = cond, Position = motSi.Position, Bloc = LireBloc(motSi.Position, "Si", "si", "sinon", "sinonsi") });

            while (true)
            {
                string f = DetecterFermeture(out int n, out var jf);
                if (f == "sinonsi")
                {
                    for (int i = 0; i < n; i++) Avancer();
                    var c = LireCondition("SinonSi");
                    si.Branches.Add(new BrancheSi { Condition = c, Position = jf.Position, Bloc = LireBloc(motSi.Position, "Si", "si", "sinon", "sinonsi") });
                    continue;
                }
                if (f == "sinon")
                {
                    Avancer();
                    if (EstSymbole(":")) Avancer();
                    si.Sinon = LireBloc(motSi.Position, "Si", "si");
                    if (DetecterFermeture(out _, out var autre) != "si")
                        throw Erreur(autre, "Un seul « Sinon » par « Si ».");
                }
                break;
            }
            AttendreFermeture("si", "Si", motSi.Position);
            FinInstruction("« FinSi »");
            return si;
        }

        private Expression LireCondition(string motCle)
        {
            if (EstFinLigne || EstMot("alors", "then"))
                throw Erreur(Courant, $"Condition manquante après « {motCle} ».", $"Exemple : {motCle} x > 0 Alors");
            var cond = LireExpression();
            if (EstMot("alors", "then")) { Avancer(); if (EstSymbole(":")) Avancer(); return cond; }
            if (EstSymbole("<-"))
                throw Erreur(Courant, "Une condition compare des valeurs avec « = », pas avec « <- ».", "Exemple : Si x = 0 Alors")
                    .Avec(Correctif.Remplacer(Courant.Position, Courant.Texte, "="));
            string alors = _anglais ? "Then" : "Alors";
            var manque = Erreur(Courant, $"« Alors » attendu après la condition du « {motCle} », mais on trouve {Decrire(Courant)}.",
                $"Exemple : {motCle} x > 0 Alors");
            if (EstFinLigne) manque.Avec(Correctif.AjouterEnFinDeLigne(Courant.Position.Ligne, " " + alors, $"Ajouter « {alors} » en fin de ligne"));
            else if (EstMot("faire", "do")) manque.Avec(Correctif.Remplacer(Courant.Position, Courant.Texte, alors));
            throw manque;
        }

        private Pour LirePour()
        {
            var motPour = Avancer();
            var nom = AttendreNom("après « Pour »");
            var compteur = new VariableExpr { Nom = nom.Texte, Position = nom.Position };

            if (EstMot("allant") || EstMot("variant")) { Avancer(); if (EstMot("de", "from")) Avancer(); }
            else if (EstMot("de", "from", "in", "dans") || EstSymbole("<-") || EstSymbole("=")) Avancer();
            else throw Erreur(Courant, $"« allant de » attendu après « Pour {nom.Texte} ».", $"Exemple : Pour {nom.Texte} allant de 1 à 10 Faire");

            var debut = LireExpression();
            if (EstMot("a", "jusqua", "to", "jusque", "until") || EstMot("au")) Avancer();
            else throw Erreur(Courant, $"« à » attendu après la valeur de départ de la boucle, mais on trouve {Decrire(Courant)}.",
                $"Exemple : Pour {nom.Texte} allant de 1 à 10 Faire");
            var fin = LireExpression();

            Expression pas = null;
            if (EstMot("pas", "step", "par"))
            {
                Avancer();
                if (EstMot("de")) Avancer();
                pas = LireExpression();
            }
            if (EstMot("faire", "do")) Avancer();
            FinInstruction("l'en-tête de la boucle « Pour »");

            var corps = LireBloc(motPour.Position, "Pour", "pour");
            string f = DetecterFermeture(out int n, out var jf);
            for (int i = 0; i < n; i++) Avancer();
            if ((jf.Norme == "suivant" || jf.Norme == "next" || n == 2) && Courant.Type == TypeJeton.Mot && Courant.Norme == nom.Norme) Avancer();
            FinInstruction("« FinPour »");
            _ = f;
            return new Pour { Compteur = compteur, Debut = debut, Fin = fin, Pas = pas, Corps = corps, Position = motPour.Position };
        }

        /// <summary>« Pour Chaque x Dans t Faire … FinPour » : x prend tour à tour la valeur de chaque case de t (ou de chaque lettre d'un texte).</summary>
        private Pour LirePourChaque()
        {
            var motPour = Avancer();
            Avancer();   // Chaque / Each
            var nom = AttendreNom("après « Pour Chaque »");
            Avancer();   // Dans / In
            if (EstFinLigne || EstMot("faire", "do"))
                throw Erreur(Courant, $"Tableau ou texte attendu après « Pour Chaque {nom.Texte} Dans ».", $"Exemple : Pour Chaque {nom.Texte} Dans notes Faire");
            var collection = LireExpression();
            if (EstMot("faire", "do")) Avancer();
            FinInstruction("l'en-tête de la boucle « Pour Chaque »");

            var corps = LireBloc(motPour.Position, "Pour Chaque", "pour");
            DetecterFermeture(out int n, out _);
            for (int i = 0; i < n; i++) Avancer();
            if (n == 2 && Courant.Type == TypeJeton.Mot && Courant.Norme == nom.Norme) Avancer();
            FinInstruction("« FinPour »");
            return new Pour
            {
                Forme = FormePour.Chaque,
                Element = new VariableExpr { Nom = nom.Texte, Position = nom.Position },
                Collection = collection,
                Compteur = new VariableExpr { Nom = "indice_" + nom.Texte, Position = nom.Position },
                Debut = new Litteral { Valeur = 0, Texte = "0", Position = collection.Position },
                Corps = corps,
                Position = motPour.Position
            };
        }

        /// <summary>« Répéter n Fois … FinRépéter » : le bloc est exécuté n fois (aucune fois si n ≤ 0).</summary>
        private Pour LireRepeterFois()
        {
            var motRep = Avancer();
            var nb = LireExpression();
            if (EstMot("fois", "times")) Avancer();
            else throw Erreur(Courant, $"« Fois » attendu après le nombre de tours, mais on trouve {Decrire(Courant)}.",
                "Exemple : Répéter 5 Fois … FinRépéter (ou « Répéter » seul … « Jusqu'à condition »)");
            if (EstMot("faire", "do")) Avancer();
            FinInstruction("« Répéter … Fois »");
            var corps = LireBloc(motRep.Position, "Répéter … Fois", "repeter");
            AttendreFermeture("repeter", "Répéter … Fois", motRep.Position);
            FinInstruction("« FinRépéter »");
            return new Pour
            {
                Forme = FormePour.Fois,
                NbFois = nb,
                Compteur = new VariableExpr { Nom = "tour", Position = motRep.Position },
                Debut = new Litteral { Valeur = 1, Texte = "1", Position = nb.Position },
                Fin = nb,
                Corps = corps,
                Position = motRep.Position
            };
        }

        /// <summary>« Sortir » (quitte la boucle) ou « Continuer » (passe au tour suivant).</summary>
        private Interruption LireInterruption(bool continuer)
        {
            var mot = Avancer();
            if (!continuer)
            {
                // « Sortir de la boucle » est aussi accepté
                if (EstMot("de")) Avancer();
                if (EstMot("la")) Avancer();
                if (EstMot("boucle")) Avancer();
            }
            FinInstruction($"« {mot.Texte} »");
            return new Interruption { Continuer = continuer, Position = mot.Position };
        }

        private TantQue LireTantQue(int nbMots)
        {
            var motTq = Avancer();
            for (int i = 1; i < nbMots; i++) Avancer();
            if (EstFinLigne || EstMot("faire", "do"))
                throw Erreur(Courant, "Condition manquante après « Tant que ».", "Exemple : TantQue i < 10 Faire");
            var cond = LireExpression();
            if (EstMot("faire", "do")) Avancer();
            FinInstruction("la condition du « TantQue »");
            var corps = LireBloc(motTq.Position, "TantQue", "tantque");
            AttendreFermeture("tantque", "TantQue", motTq.Position);
            FinInstruction("« FinTantQue »");
            return new TantQue { Condition = cond, Corps = corps, Position = motTq.Position };
        }

        private Repeter LireRepeter()
        {
            var motRep = Avancer();
            FinInstruction("« Répéter »");
            var corps = LireBloc(motRep.Position, "Répéter", "jusqua");
            AttendreFermeture("jusqua", "Répéter", motRep.Position);
            if (EstMot("ce") && EstMot(Voir(1), "que")) { Avancer(); Avancer(); }
            else if (EstMot("que")) Avancer();
            if (EstFinLigne) throw Erreur(Courant, "Condition manquante après « Jusqu'à ».", "Exemple : Jusqu'à x > 10");
            var cond = LireExpression();
            FinInstruction("la condition du « Jusqu'à »");
            return new Repeter { Corps = corps, Condition = cond, Position = motRep.Position };
        }

        private Ecriture LireEcriture()
        {
            var mot = Avancer();
            var e = new Ecriture { Position = mot.Position };
            e.Elements.AddRange(LireListeArguments($"« {mot.Texte} »"));
            FinInstruction($"« {mot.Texte}(…) »");
            return e;
        }

        private Lecture LireLecture()
        {
            var mot = Avancer();
            var l = new Lecture { Position = mot.Position };
            l.Cibles.AddRange(LireListeArguments($"« {mot.Texte} »"));
            if (l.Cibles.Count == 0)
                throw Erreur(mot, $"« {mot.Texte} » doit indiquer la variable à remplir.", "Exemple : Lire(age)");
            FinInstruction($"« {mot.Texte}(…) »");
            return l;
        }

        /// <summary>« (a, b, c) » ou « a, b, c » jusqu'à la fin de la ligne.</summary>
        private List<Expression> LireListeArguments(string contexte)
        {
            var liste = new List<Expression>();
            if (EstSymbole("("))
            {
                int sauve = _p;
                Avancer();
                if (EstSymbole(")")) { Avancer(); if (EstFinLigneOuFermeture()) return liste; _p = sauve; }
                else
                {
                    var essai = new List<Expression> { LireExpression() };
                    while (EstSymbole(",")) { Avancer(); essai.Add(LireExpression()); }
                    if (EstSymbole(")"))
                    {
                        Avancer();
                        if (EstFinLigneOuFermeture()) return essai;
                    }
                    else if (EstFinLigne)
                        throw Erreur(Courant, $"Parenthèse fermante « ) » manquante pour {contexte}.");
                    _p = sauve;   // ex. Ecrire (a + b) * 2 : la parenthèse fait partie de l'expression
                }
            }
            if (EstFinLigneOuFermeture()) return liste;
            liste.Add(LireExpression());
            while (EstSymbole(",")) { Avancer(); liste.Add(LireExpression()); }
            return liste;
        }

        private Retour LireRetour()
        {
            var mot = Avancer();
            if (EstSymbole("<-")) Avancer();
            var r = new Retour { Position = mot.Position };
            if (!EstFinLigneOuFermeture()) r.Valeur = LireExpression();
            FinInstruction("« Retourne »");
            return r;
        }

        // ── Expressions ──────────────────────────────────────────────────────

        public Expression LireExpression() => LireOu();

        private Expression LireOu()
        {
            var g = LireEt();
            while (EstMot("ou", "or") || EstSymbole("||"))
            {
                var op = Avancer();
                g = new BinaireExpr { Operateur = "ou", Gauche = g, Droite = LireEt(), Position = op.Position };
            }
            return g;
        }

        private Expression LireEt()
        {
            var g = LireNon();
            while (EstMot("et", "and"))
            {
                var op = Avancer();
                g = new BinaireExpr { Operateur = "et", Gauche = g, Droite = LireNon(), Position = op.Position };
            }
            return g;
        }

        private Expression LireNon()
        {
            if (EstMot("non", "not"))
            {
                var op = Avancer();
                return new UnaireExpr { Operateur = "non", Operande = LireNon(), Position = op.Position };
            }
            return LireComparaison();
        }

        private static readonly string[] _comparaisons = { "=", "<>", "<", ">", "<=", ">=" };

        private Expression LireComparaison()
        {
            var g = LireAddition();
            if (Courant.Type == TypeJeton.Symbole && _comparaisons.Contains(Courant.Norme))
            {
                var op = Avancer();
                var d = LireAddition();
                g = new BinaireExpr { Operateur = op.Norme, Gauche = g, Droite = d, Position = op.Position };
                if (Courant.Type == TypeJeton.Symbole && _comparaisons.Contains(Courant.Norme))
                    throw Erreur(Courant, "Deux comparaisons à la suite ne sont pas permises.", "Écrivez par exemple : (a < b) ET (b < c)");
            }
            return g;
        }

        private Expression LireAddition()
        {
            var g = LireMultiplication();
            while (EstSymbole("+") || EstSymbole("-") || EstSymbole("&"))
            {
                var op = Avancer();
                g = new BinaireExpr { Operateur = op.Norme, Gauche = g, Droite = LireMultiplication(), Position = op.Position };
            }
            return g;
        }

        private Expression LireMultiplication()
        {
            var g = LireUnaire();
            while (EstSymbole("*") || EstSymbole("/") || EstSymbole("%") || EstMot("div", "mod", "modulo"))
            {
                var op = Avancer();
                string o = op.Norme switch { "%" => "mod", "modulo" => "mod", _ => op.Norme };
                g = new BinaireExpr { Operateur = o, Gauche = g, Droite = LireUnaire(), Position = op.Position };
            }
            return g;
        }

        private Expression LireUnaire()
        {
            if (EstSymbole("-"))
            {
                var op = Avancer();
                var e = LireUnaire();
                // -5 reste un littéral (utile pour les traductions et les pas de boucle)
                if (e is Litteral l && l.Valeur is int i) return new Litteral { Valeur = -i, Texte = "-" + l.Texte, Position = op.Position };
                if (e is Litteral l2 && l2.Valeur is double d) return new Litteral { Valeur = -d, Texte = "-" + l2.Texte, Position = op.Position };
                return new UnaireExpr { Operateur = "-", Operande = e, Position = op.Position };
            }
            if (EstSymbole("+")) { Avancer(); return LireUnaire(); }
            return LirePuissance();
        }

        private Expression LirePuissance()
        {
            var b = LirePostfixe();
            if (EstSymbole("^"))
            {
                var op = Avancer();
                return new BinaireExpr { Operateur = "^", Gauche = b, Droite = LireUnaire(), Position = op.Position };   // associatif à droite
            }
            return b;
        }

        private Expression LirePostfixe()
        {
            var e = LirePrimaire();
            while (true)
            {
                if (EstSymbole("["))
                {
                    var ouv = Avancer();
                    var idx = new IndexExpr { Objet = e, Position = e.Position };
                    idx.Indices.Add(LireExpression());
                    while (EstSymbole(",")) { Avancer(); idx.Indices.Add(LireExpression()); }
                    AttendreSymbole("]", "pour fermer l'indice", $"Exemple : t[i]");
                    // t[i][j] = t[i, j]
                    while (EstSymbole("[") )
                    {
                        Avancer();
                        idx.Indices.Add(LireExpression());
                        while (EstSymbole(",")) { Avancer(); idx.Indices.Add(LireExpression()); }
                        AttendreSymbole("]", "pour fermer l'indice");
                    }
                    _ = ouv;
                    e = idx;
                    continue;
                }
                if (EstSymbole(".") && Voir(1).Type == TypeJeton.Mot)
                {
                    Avancer();
                    var champ = Avancer();
                    e = new ChampExpr { Objet = e, Champ = champ.Texte, Position = e.Position };
                    continue;
                }
                return e;
            }
        }

        private Expression LirePrimaire()
        {
            var j = Courant;
            switch (j.Type)
            {
                case TypeJeton.Entier:
                case TypeJeton.Reel:
                    Avancer();
                    return new Litteral { Valeur = j.Valeur, Texte = j.Texte, Position = j.Position };
                case TypeJeton.Chaine:
                    Avancer();
                    return new Litteral { Valeur = j.Valeur, Texte = j.Texte, Position = j.Position };
                case TypeJeton.Symbole:
                    if (j.EstSymbole("("))
                    {
                        Avancer();
                        var e = LireExpression();
                        AttendreSymbole(")", "pour fermer la parenthèse");
                        return e;
                    }
                    break;
                case TypeJeton.Mot:
                    if (EstMot("vrai", "true")) { Avancer(); return new Litteral { Valeur = true, Texte = j.Texte, Position = j.Position }; }
                    if (EstMot("faux", "false")) { Avancer(); return new Litteral { Valeur = false, Texte = j.Texte, Position = j.Position }; }
                    // « Modulo(a, b) » est la fonction intégrée ; « a modulo b » reste l'opérateur
                    if (EstMotOperateur(j) && !(j.Norme == "modulo" && Voir(1).EstSymbole("(")))
                        throw Erreur(j, $"Valeur attendue avant « {j.Texte} ».");
                    if (EstMot("alors", "then", "faire", "do"))
                        throw Erreur(j, $"Valeur manquante avant « {j.Texte} ».");
                    Avancer();
                    if (EstSymbole("("))
                    {
                        Avancer();
                        var appel = new AppelExpr { Nom = j.Texte, Position = j.Position };
                        if (!EstSymbole(")"))
                        {
                            appel.Arguments.Add(LireExpression());
                            while (EstSymbole(",")) { Avancer(); appel.Arguments.Add(LireExpression()); }
                        }
                        AttendreSymbole(")", $"à la fin des arguments de « {j.Texte} »");
                        return appel;
                    }
                    return new VariableExpr { Nom = j.Texte, Position = j.Position };
            }
            if (j.Type == TypeJeton.FinLigne || j.Type == TypeJeton.FinFichier)
                throw Erreur(j, "Expression incomplète : une valeur est attendue avant la fin de la ligne.");
            throw Erreur(j, $"Valeur attendue, mais on trouve {Decrire(j)}.");
        }
    }

}
