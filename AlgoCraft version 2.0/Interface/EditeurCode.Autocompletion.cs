using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Autocomplétion de l'éditeur (version 3.2).
    ///
    /// Ce qui change par rapport à la version 3.1 :
    /// - <b>recherche approchée</b> : « fp » trouve FinPour, « rac » trouve Racine, « sqrt » trouve Racine (alias),
    ///   « ecr » trouve Ecrire, accents et majuscules ignorés ; les lettres retrouvées sont mises en valeur ;
    /// - <b>classement</b> : correspondance (début de mot d'abord), contexte, puis propositions déjà choisies ;
    /// - <b>liste dessinée par AlgoCraft</b> (<see cref="ListeAutocompletion"/>) : nature, type, description,
    ///   aperçu du modèle de code, aux couleurs du thème ;
    /// - <b>modèles à champs</b> : après l'insertion d'un modèle (Si, Pour, Fonction…), Tab passe au champ suivant
    ///   (condition, compteur, bornes…), Maj+Tab revient au précédent, Échap quitte le modèle ;
    /// - <b>aide aux arguments</b> : la signature s'affiche à « ( » et le paramètre en cours est mis en valeur
    ///   à chaque « , ».
    ///
    /// La liste dépend toujours de l'endroit où l'on écrit (début de ligne, expression, type, champ, boucle Pour,
    /// déclarations). Les noms du programme viennent de la dernière analyse réussie, complétés par les mots du document.
    /// </summary>
    public partial class EditeurCode
    {
        // ── Genres de propositions ─────────────────────────────────────────
        public enum GenreProposition { MotCle = 1, Modele = 2, Variable = 3, Parametre = 4, Constante = 5, Fonction = 6, Procedure = 7, Type = 8, Champ = 9, Mot = 10, FonctionIntegree = 11 }

        private sealed class Proposition
        {
            /// <summary>Mot inséré (si pas de modèle) et texte principal de recherche.</summary>
            public string Texte;
            /// <summary>Texte affiché dans la liste (par défaut, <see cref="Texte"/>).</summary>
            public string Libelle;
            public GenreProposition Genre;
            /// <summary>Signature ou phrase courte (titre du panneau de description).</summary>
            public string Detail;
            /// <summary>Texte inséré à la validation : « | » = curseur, « ${1:x} » = champ, ou null pour le mot seul.</summary>
            public string Insertion;
            /// <summary>Type affiché à droite (« entier », « → réel »…).</summary>
            public string TypeTexte;
            /// <summary>Autres noms qui retrouvent la proposition (sqrt → Racine, if → Si…).</summary>
            public string[] Alias;
            /// <summary>Ordre donné par le contexte (0 = le plus probable).</summary>
            public int Rang;
            /// <summary>Après insertion, rouvrir la liste (ex. « p. » → les champs de la structure).</summary>
            public bool RouvrirApres;
            public string Cle => (int)Genre + ":" + (Libelle ?? Texte) + ":" + (Insertion ?? "");
        }

        private sealed class Correspondance
        {
            public Proposition P;
            public int Score;
            public int[] Positions = Array.Empty<int>();
            public string Alias;
            public string TexteInsere;
            public string Libelle;
        }

        /// <summary>Symbole du programme analysé (variable, paramètre, routine…).</summary>
        private sealed class SymboleEditeur
        {
            public string Nom;
            public GenreProposition Genre;
            public string Detail;
            public string Routine;        // routine propriétaire (paramètres et variables locales), sinon null
            public string TypeStructure;  // nom de la structure si la variable en est une (champs après « . »)
            public string TypeTexte;      // « entier », « tableau[10] de reel »…
            public bool EstTableau;
            public int NbParametres;
            public string[] Parametres = Array.Empty<string>();
        }

        private readonly List<SymboleEditeur> _symboles = new List<SymboleEditeur>();
        private readonly Dictionary<string, List<string>> _champsStructures = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _lignesRoutines = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Propositions choisies pendant la session : elles remontent dans la liste.</summary>
        private static readonly Dictionary<string, int> _usages = new Dictionary<string, int>();

        /// <summary>Source supplémentaire de suggestions (base de suggestions de l'application) : préfixe → (mot, modèle de code ou null).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<string, IEnumerable<KeyValuePair<string, string>>> FournisseurSuggestions { get; set; }

        // ── État de la liste ouverte ───────────────────────────────────────
        private ListeAutocompletion _liste;
        private List<Proposition> _candidats = new List<Proposition>();
        private List<Correspondance> _resultats = new List<Correspondance>();
        private int _ancre = -1;          // début du mot remplacé
        private bool _ouverteForcee;      // ouverte par Ctrl+Espace, « . » ou « : » (liste valable sans lettre tapée)
        private int _ligneListe = -1;
        private Form _formeSuivie;

        /// <summary>Vrai quand la liste d'autocomplétion est affichée.</summary>
        [Browsable(false)]
        public bool ListeOuverte => _liste != null && !_liste.IsDisposed && _liste.Visible;

        public const int IndicateurChamp = 12;

        private void ConfigurerAutocompletion()
        {
            // La liste native de Scintilla n'est plus utilisée (voir ListeAutocompletion).
            Indicators[IndicateurChamp].Style = IndicatorStyle.RoundBox;
            Indicators[IndicateurChamp].Under = true;
            Indicators[IndicateurChamp].Alpha = 40;
            Indicators[IndicateurChamp].OutlineAlpha = 140;

            UpdateUI += SurMiseAJourAutocompletion;
            Insert += (s, e) => AjusterModele(e.Position, e.Text?.Length ?? 0);
            Delete += (s, e) => AjusterModele(e.Position, -(e.Text?.Length ?? 0));
            LostFocus += (s, e) => FermerListe();
            Disposed += (s, e) => { _liste?.Dispose(); _liste = null; };
        }

        // ══════════════════════════════════════════════════════════════════
        // Symboles du programme
        // ══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Mémorise les noms du programme analysé (appelé après chaque analyse réussie) : variables, constantes,
        /// structures et leurs champs, routines avec leur signature, paramètres et variables locales.
        /// </summary>
        /// <summary>Nom d'un type dans la langue de l'interface (« entier » ou « integer »).</summary>
        private string NomType(TypeAlgo t) =>
            t == null ? null : Anglais ? AlgoCraft.Core.Diagnostics.TraductionMessages.Fragment(t.ToString()) : t.ToString();

        public void DefinirProgramme(Programme p)
        {
            if (p == null) return;
            _symboles.Clear();
            _champsStructures.Clear();
            _lignesRoutines.Clear();

            foreach (var s in p.Structures)
            {
                _symboles.Add(new SymboleEditeur { Nom = s.Nom, Genre = GenreProposition.Type, TypeTexte = "structure",
                    Detail = $"Structure {s.Nom} ({string.Join(", ", s.Champs.Select(c => c.Nom + " : " + NomType(c.Type)))})" });
                _champsStructures[s.Nom] = s.Champs.Select(c => c.Nom + "\u0001" + c.Type).ToList();
            }
            foreach (var c in p.Constantes)
                _symboles.Add(new SymboleEditeur { Nom = c.Nom, Genre = GenreProposition.Constante, Detail = (Anglais ? "Constant " : "Constante ") + c.Nom, TypeTexte = Anglais ? "constant" : "constante" });
            foreach (var v in p.Variables.Where(v => !v.Cache))   // sans les compteurs cachés de Pour Chaque / Répéter n Fois
                _symboles.Add(new SymboleEditeur
                {
                    Nom = v.Nom, Genre = GenreProposition.Variable, Detail = $"Variable {v.Nom} : {NomType(v.Type)}",
                    TypeStructure = NomStructure(v.Type), TypeTexte = NomType(v.Type), EstTableau = v.Type != null && v.Type.EstTableau
                });
            foreach (var r in p.Routines)
            {
                string signature = Signature(r);
                if (r.FichierOrigine == null) _lignesRoutines[r.Nom] = r.Position.Ligne;   // routine importée : ligne d'un autre fichier
                _symboles.Add(new SymboleEditeur
                {
                    Nom = r.Nom, Genre = r.EstFonction ? GenreProposition.Fonction : GenreProposition.Procedure,
                    Detail = signature, NbParametres = r.Parametres.Count, Parametres = r.Parametres.Select(x => x.Nom).ToArray(),
                    TypeTexte = r.EstFonction ? "→ " + NomType(r.TypeRetour) : (Anglais ? "procedure" : "procédure")
                });
                foreach (var x in r.Parametres)
                    _symboles.Add(new SymboleEditeur
                    {
                        Nom = x.Nom, Genre = GenreProposition.Parametre, Routine = r.Nom, TypeStructure = NomStructure(x.Type),
                        TypeTexte = NomType(x.Type), EstTableau = x.Type != null && x.Type.EstTableau,
                        Detail = Anglais ? $"Parameter {x.Nom} : {NomType(x.Type)} ({(x.ParReference ? "by reference, " + x.LibelleMode : "by value")}) — {r.Nom}"
                                         : $"Paramètre {x.Nom} : {x.Type} ({(x.ParReference ? "par référence, " + x.LibelleMode : "par valeur")}) — {r.Nom}"
                    });
                foreach (var x in r.Locales.Where(l => !l.Cache))
                    _symboles.Add(new SymboleEditeur
                    {
                        Nom = x.Nom, Genre = GenreProposition.Variable, Routine = r.Nom, TypeStructure = NomStructure(x.Type),
                        TypeTexte = NomType(x.Type), EstTableau = x.Type != null && x.Type.EstTableau,
                        Detail = Anglais ? $"Local variable {x.Nom} : {NomType(x.Type)} — {r.Nom}" : $"Variable locale {x.Nom} : {x.Type} — {r.Nom}"
                    });
            }

            var nouvelles = new HashSet<string>(p.Routines.Select(r => Normaliser(r.Nom)));
            if (!nouvelles.SetEquals(_nomsRoutines))
            {
                _nomsRoutines = nouvelles;
                Colorize(0, TextLength);
            }
        }

        /// <summary>Compatibilité (version 3.0) : noms connus sans détail.</summary>
        public void DefinirSymboles(IEnumerable<string> identifiants, IEnumerable<string> routines)
        {
            var r = new HashSet<string>((routines ?? Enumerable.Empty<string>()).Select(Normaliser));
            foreach (var n in identifiants ?? Enumerable.Empty<string>())
                if (!_symboles.Any(s => s.Nom.Equals(n, StringComparison.OrdinalIgnoreCase)))
                    _symboles.Add(new SymboleEditeur { Nom = n, Genre = r.Contains(Normaliser(n)) ? GenreProposition.Procedure : GenreProposition.Variable });
            if (!r.SetEquals(_nomsRoutines)) { _nomsRoutines = r; Colorize(0, TextLength); }
        }

        private static string NomStructure(TypeAlgo t)
        {
            while (t != null && t.Genre == GenreType.Tableau) t = t.Element;
            return t != null && t.Genre == GenreType.Structure ? (t.Structure?.Nom ?? t.NomStructure) : null;
        }

        private string Signature(Routine r)
        {
            // Version 5 : le mode de passage est toujours affiché (E = par valeur, S / E/S = par référence)
            string ps = string.Join(", ", r.Parametres.Select(x => (x.ParReference || x.ModeExplicite ? x.LibelleMode + " " : "") + x.Nom + " : " + NomType(x.Type)));
            if (Anglais) return r.EstFonction ? $"Function {r.Nom}({ps}) : {NomType(r.TypeRetour)}" : $"Procedure {r.Nom}({ps})";
            return r.EstFonction ? $"Fonction {r.Nom}({ps}) : {r.TypeRetour}" : $"Procédure {r.Nom}({ps})";
        }

        /// <summary>Conservé pour <see cref="AppliquerTheme"/> : la liste reprend les couleurs du thème à sa prochaine ouverture.</summary>
        private void EnregistrerIconesAutocompletion(Theme t)
        {
            if (ListeOuverte) FermerListe();
        }

        // ══════════════════════════════════════════════════════════════════
        // Vocabulaire
        // ══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Instructions proposées en début de ligne. Modèle : « \t » = un niveau d'indentation, « | » = curseur final,
        /// « ${n:texte} » = champ n° n (Tab passe au suivant).
        /// </summary>
        private static readonly (string fr, string en, string libelleFr, string libelleEn, string modeleFr, string modeleEn, string detail)[] Instructions =
        {
            ("Si", "If", null, null, "// Si la condition est vraie, on exécute le bloc\nSi ${1:condition} Alors\n\t|\nFinSi", "// If the condition is true, the block runs\nIf ${1:condition} Then\n\t|\nEndIf", "Structure conditionnelle Si … Alors … FinSi"),
            ("Si", "If", "Si … Sinon", "If … Else", "// Deux cas : condition vraie (premier bloc) ou fausse (bloc Sinon)\nSi ${1:condition} Alors\n\t|\nSinon\n\t\nFinSi", "// Two cases: condition true (first block) or false (Else block)\nIf ${1:condition} Then\n\t|\nElse\n\t\nEndIf", "Deux cas : condition vraie, condition fausse"),
            ("Pour", "For", null, null, "// Boucle Pour : le compteur prend chaque valeur du début à la fin, et le bloc est exécuté à chaque fois\nPour ${1:i} allant de ${2:1} à ${3:n} Faire\n\t|\nFinPour", "// For loop: the counter takes each value from start to end, and the block runs each time\nFor ${1:i} from ${2:1} to ${3:n} Do\n\t|\nEndFor", "Boucle Pour (nombre de tours connu)"),
            ("Pour", "For", "Pour … pas", "For … step", "// Boucle Pour avec un pas : le compteur avance de « pas » à chaque tour (pas négatif = à rebours)\nPour ${1:i} allant de ${2:n} à ${3:1} pas ${4:-1} Faire\n\t|\nFinPour", "// For loop with a step: the counter moves by 'step' each round (negative step = counting down)\nFor ${1:i} from ${2:n} to ${3:1} step ${4:-1} Do\n\t|\nEndFor", "Boucle Pour avec un pas (ex. compte à rebours)"),
            ("TantQue", "While", null, null, "// Boucle TantQue : répète le bloc tant que la condition est vraie (pensez à la faire changer dans le bloc)\nTantQue ${1:condition} Faire\n\t|\nFinTantQue", "// While loop: repeats the block as long as the condition is true (remember to change it inside the block)\nWhile ${1:condition} Do\n\t|\nEndWhile", "Boucle Tant que (condition testée avant chaque tour)"),
            ("Repeter", "Repeat", null, null, "// Boucle Répéter : exécute le bloc au moins une fois, jusqu'à ce que la condition devienne vraie\nRepeter\n\t|\nJusqu'à ${1:condition}", "// Repeat loop: runs the block at least once, until the condition becomes true\nRepeat\n\t|\nUntil ${1:condition}", "Boucle Répéter … Jusqu'à (au moins un tour)"),
            ("Pour", "For", "Pour Chaque", "For Each", "// Boucle Pour Chaque : la variable prend tour à tour la valeur de chaque case du tableau (ou chaque lettre du texte)\nPour Chaque ${1:element} Dans ${2:tableau} Faire\n\t|\nFinPour", "// For Each loop: the variable takes in turn the value of each cell of the array (or each letter of the text)\nFor Each ${1:item} In ${2:array} Do\n\t|\nEndFor", "Parcourt chaque case d'un tableau (ou chaque lettre d'un texte)"),
            ("Repeter", "Repeat", "Répéter … Fois", "Repeat … Times", "// Boucle Répéter … Fois : exécute le bloc exactement ce nombre de fois\nRepeter ${1:5} Fois\n\t|\nFinRepeter", "// Repeat … Times loop: runs the block exactly that number of times\nRepeat ${1:5} Times\n\t|\nEndRepeat", "Répète le bloc un nombre de fois donné"),
            ("Sortir", "Break", null, null, "Sortir", "Break", "Quitte immédiatement la boucle en cours"),
            ("Continuer", "Continue", null, null, "Continuer", "Continue", "Passe directement au tour suivant de la boucle"),
            ("Ecrire", "Print", null, null, "Ecrire(|)", "Print(|)", "Affiche des valeurs puis passe à la ligne"),
            ("Lire", "Read", null, null, "Lire(|)", "Read(|)", "Lit une valeur tapée dans la console"),
            ("Retourne", "Return", null, null, "Retourne |", "Return |", "Renvoie la valeur de la fonction"),
            ("Fonction", "Function", null, null, "// Fonction : reçoit des paramètres et renvoie un résultat avec Retourne\nFonction ${1:Nom}(${2:x} : ${3:entier}) : ${4:entier}\n\t|\n\tRetourne ${5:x}\nFinFonction", "// Function: receives parameters and returns a result with Return\nFunction ${1:Name}(${2:x} : ${3:integer}) : ${4:integer}\n\t|\n\tReturn ${5:x}\nEndFunction", "Déclare une fonction (renvoie une valeur)"),
            ("Procedure", "Procedure", null, null, "// Procédure : regroupe des instructions sous un nom (ne renvoie pas de valeur)\nProcedure ${1:Nom}(${2:x} : ${3:entier})\n\t|\nFinProcedure", "// Procedure: groups instructions under a name (returns no value)\nProcedure ${1:Name}(${2:x} : ${3:integer})\n\t|\nEndProcedure", "Déclare une procédure"),
            ("Structure", "Struct", null, null, "// Structure : un type composé de plusieurs champs (accès par variable.champ)\nStructure ${1:Nom}\n\t${2:champ} : ${3:entier}\nFinStructure", "// Struct: a type made of several fields (accessed with variable.field)\nStruct ${1:Name}\n\t${2:field} : ${3:integer}\nEndStruct", "Déclare un type composé de champs"),
            ("Variables", "Variables", null, null, null, null, "Bloc de déclaration des variables"),
            ("Constantes", "Constants", null, null, null, null, "Bloc de déclaration des constantes (N = 10)"),
            ("Debut", "Begin", null, null, null, null, "Début des instructions"),
            ("Algorithme", "Algorithm", null, null, "Algorithme ${1:Nom}", "Algorithm ${1:Name}", "Nom de l'algorithme (première ligne)"),
            ("Algorithme", "Algorithm", "Algorithme (squelette complet)", "Algorithm (full skeleton)",
                "// ${4:Ce que fait l'algorithme}\nAlgorithme ${1:Nom}\n\n// Déclaration des variables : nom : type\nVariables\n\t${2:x} : ${3:entier}\n\nDebut\n\t// Instructions\n\t|\nFin", "// ${4:What the algorithm does}\nAlgorithm ${1:Name}\n\n// Variable declarations: name : type\nVariables\n\t${2:x} : ${3:integer}\n\nBegin\n\t// Instructions\n\t|\nEnd",
                "Algorithme complet : nom, variables, Debut … Fin"),
        };

        /// <summary>Descriptions des propositions en anglais (texte français → anglais).</summary>
        private static readonly Dictionary<string, string> DetailsAnglais = new Dictionary<string, string>
        {
            ["Structure conditionnelle Si … Alors … FinSi"] = "Conditional structure If … Then … EndIf",
            ["Deux cas : condition vraie, condition fausse"] = "Two cases: condition true, condition false",
            ["Boucle Pour (nombre de tours connu)"] = "For loop (known number of rounds)",
            ["Boucle Pour avec un pas (ex. compte à rebours)"] = "For loop with a step (e.g. countdown)",
            ["Boucle Tant que (condition testée avant chaque tour)"] = "While loop (condition checked before each round)",
            ["Boucle Répéter … Jusqu'à (au moins un tour)"] = "Repeat … Until loop (at least one round)",
            ["Parcourt chaque case d'un tableau (ou chaque lettre d'un texte)"] = "Goes through each cell of an array (or each letter of a text)",
            ["Répète le bloc un nombre de fois donné"] = "Repeats the block a given number of times",
            ["Quitte immédiatement la boucle en cours"] = "Leaves the current loop immediately",
            ["Passe directement au tour suivant de la boucle"] = "Goes straight to the next round of the loop",
            ["Affiche des valeurs puis passe à la ligne"] = "Displays values, then goes to a new line",
            ["Lit une valeur tapée dans la console"] = "Reads a value typed in the console",
            ["Renvoie la valeur de la fonction"] = "Returns the value of the function",
            ["Déclare une fonction (renvoie une valeur)"] = "Declares a function (returns a value)",
            ["Déclare une procédure"] = "Declares a procedure",
            ["Déclare un type composé de champs"] = "Declares a type made of fields",
            ["Bloc de déclaration des variables"] = "Variable declaration block",
            ["Bloc de déclaration des constantes (N = 10)"] = "Constant declaration block (N = 10)",
            ["Début des instructions"] = "Start of the instructions",
            ["Nom de l'algorithme (première ligne)"] = "Name of the algorithm (first line)",
            ["Algorithme complet : nom, variables, Debut … Fin"] = "Complete algorithm: name, variables, Begin … End",
            ["Nombre entier : -3, 0, 42"] = "Whole number: -3, 0, 42",
            ["Nombre décimal : 3.14"] = "Decimal number: 3.14",
            ["Texte entre guillemets"] = "Text in quotes",
            ["Vrai ou Faux"] = "True or False",
            ["Un seul caractère"] = "A single character",
            ["tableau[n] de type — indices de 0 à n-1"] = "array[n] of type — indices from 0 to n-1",
            ["liste de type — vide au départ, taille variable"] = "list of type — empty at first, variable size",
            ["pile de type — dernier entré, premier sorti"] = "stack of type — last in, first out",
            ["file de type — premier entré, premier sorti"] = "queue of type — first in, first out",
            ["Les deux conditions sont vraies"] = "Both conditions are true",
            ["Au moins une condition est vraie"] = "At least one condition is true",
            ["Négation d'une condition"] = "Negation of a condition",
            ["Booléen vrai"] = "Boolean true",
            ["Booléen faux"] = "Boolean false",
            ["Division entière : 7 div 2 = 3"] = "Integer division: 7 div 2 = 3",
            ["Reste de la division : 7 mod 2 = 1"] = "Remainder of the division: 7 mod 2 = 1",
        };

        private static string Detail(string fr, bool en) => en && fr != null && DetailsAnglais.TryGetValue(fr, out var d) ? d : fr;

        /// <summary>Fermeture (et intermédiaires) attendue selon le bloc ouvert.</summary>
        private static readonly Dictionary<string, (string[] fr, string[] en)> Fermetures = new Dictionary<string, (string[], string[])>
        {
            ["si"] = (new[] { "FinSi", "Sinon", "SinonSi" }, new[] { "EndIf", "Else", "ElseIf" }),
            ["if"] = (new[] { "FinSi", "Sinon", "SinonSi" }, new[] { "EndIf", "Else", "ElseIf" }),
            ["sinon"] = (new[] { "FinSi" }, new[] { "EndIf" }),
            ["sinonsi"] = (new[] { "FinSi", "Sinon", "SinonSi" }, new[] { "EndIf", "Else", "ElseIf" }),
            ["else"] = (new[] { "FinSi" }, new[] { "EndIf" }),
            ["elseif"] = (new[] { "FinSi", "Sinon", "SinonSi" }, new[] { "EndIf", "Else", "ElseIf" }),
            ["pour"] = (new[] { "FinPour" }, new[] { "EndFor" }),
            ["for"] = (new[] { "FinPour" }, new[] { "EndFor" }),
            ["tantque"] = (new[] { "FinTantQue" }, new[] { "EndWhile" }),
            ["tant"] = (new[] { "FinTantQue" }, new[] { "EndWhile" }),
            ["while"] = (new[] { "FinTantQue" }, new[] { "EndWhile" }),
            ["repeter"] = (new[] { "Jusqu'à", "FinRepeter" }, new[] { "Until", "EndRepeat" }),
            ["repeat"] = (new[] { "Jusqu'à", "FinRepeter" }, new[] { "Until", "EndRepeat" }),
            ["fonction"] = (new[] { "FinFonction", "Retourne" }, new[] { "EndFunction", "Return" }),
            ["function"] = (new[] { "FinFonction", "Retourne" }, new[] { "EndFunction", "Return" }),
            ["procedure"] = (new[] { "FinProcedure" }, new[] { "EndProcedure" }),
            ["structure"] = (new[] { "FinStructure" }, new[] { "EndStruct" }),
            ["struct"] = (new[] { "FinStructure" }, new[] { "EndStruct" }),
            ["debut"] = (new[] { "Fin" }, new[] { "End" }),
            ["begin"] = (new[] { "Fin" }, new[] { "End" }),
        };

        private static readonly (string fr, string en, string detail)[] TypesSimples =
        {
            ("entier", "integer", "Nombre entier : -3, 0, 42"),
            ("reel", "real", "Nombre décimal : 3.14"),
            ("chaine", "string", "Texte entre guillemets"),
            ("booleen", "boolean", "Vrai ou Faux"),
            ("caractere", "char", "Un seul caractère"),
            ("tableau", "array", "tableau[n] de type — indices de 0 à n-1"),
            ("liste", "list", "liste de type — vide au départ, taille variable"),
            ("pile", "stack", "pile de type — dernier entré, premier sorti"),
            ("file", "queue", "file de type — premier entré, premier sorti"),
        };

        private static readonly (string fr, string en, string detail)[] MotsExpression =
        {
            ("et", "and", "Les deux conditions sont vraies"), ("ou", "or", "Au moins une condition est vraie"),
            ("non", "not", "Négation d'une condition"), ("Vrai", "True", "Booléen vrai"), ("Faux", "False", "Booléen faux"),
            ("div", "div", "Division entière : 7 div 2 = 3"), ("mod", "mod", "Reste de la division : 7 mod 2 = 1"),
        };

        /// <summary>Formes accentuées proposées quand l'utilisateur commence un mot par une lettre accentuée.</summary>
        private static readonly Dictionary<string, string> FormesAccentuees = new Dictionary<string, string>
        {
            ["Debut"] = "Début", ["Repeter"] = "Répéter", ["FinRepeter"] = "FinRépéter", ["Procedure"] = "Procédure", ["reel"] = "réel",
            ["booleen"] = "booléen", ["chaine"] = "chaîne", ["caractere"] = "caractère", ["FinProcedure"] = "FinProcédure",
        };

        private static readonly Dictionary<string, string> AnglaisVersFrancais = new Dictionary<string, string>
        {
            ["if"] = "Si", ["then"] = "Alors", ["else"] = "Sinon", ["endif"] = "FinSi", ["for"] = "Pour", ["endfor"] = "FinPour",
            ["while"] = "TantQue", ["endwhile"] = "FinTantQue", ["do"] = "Faire", ["repeat"] = "Repeter", ["until"] = "Jusqua",
            ["function"] = "Fonction", ["procedure"] = "Procedure", ["return"] = "Retourne", ["print"] = "Ecrire", ["read"] = "Lire",
            ["integer"] = "entier", ["real"] = "reel", ["string"] = "chaine", ["boolean"] = "booleen", ["array"] = "tableau",
            ["true"] = "Vrai", ["false"] = "Faux", ["and"] = "et", ["or"] = "ou", ["not"] = "non", ["begin"] = "Debut", ["end"] = "Fin",
            ["algorithm"] = "Algorithme", ["variables"] = "Variables", ["struct"] = "Structure", ["elseif"] = "SinonSi",
            ["endfunction"] = "FinFonction", ["endprocedure"] = "FinProcedure", ["endstruct"] = "FinStructure", ["constants"] = "Constantes",
            ["each"] = "Chaque", ["in"] = "Dans", ["times"] = "Fois", ["endrepeat"] = "FinRepeter", ["break"] = "Sortir", ["continue"] = "Continuer",
        };

        private static readonly Dictionary<string, string> FrancaisVersAnglais =
            AnglaisVersFrancais.GroupBy(kv => Normaliser(kv.Value)).ToDictionary(g => g.Key, g => g.First().Key);

        /// <summary>Le nom dans l'autre langue (« Si » ↔ « if »), utilisé comme alias de recherche.</summary>
        private string[] AliasLangue(string mot)
        {
            string n = Normaliser(mot);
            if (Anglais) return AnglaisVersFrancais.TryGetValue(n, out var fr) ? new[] { fr } : null;
            return FrancaisVersAnglais.TryGetValue(n, out var en) ? new[] { en } : null;
        }

        // ══════════════════════════════════════════════════════════════════
        // Ouverture de la liste
        // ══════════════════════════════════════════════════════════════════

        private enum Contexte { Aucun, DebutLigne, Expression, Type, Champ, Declaration, BouclePour }

        private void SurCaractereAutocompletion(char c)
        {
            if (c == '(' || c == ',') { AfficherSignature(); }
            else if (c == ')') { if (ParentheseOuverte(out _, out _) < 0) CallTipCancel(); else AfficherSignature(); }

            if (ListeOuverte) return;   // la liste se met à jour d'elle-même (SurMiseAJourAutocompletion)
            if (c == '.')
            {
                if (ContexteCourant(out _) == Contexte.Champ) OuvrirAutocompletion(forcer: true);
                return;
            }
            if (c == ' ')
            {
                // « x : » suivi d'un espace → les types ; « tableau[5] de » → les types
                string avant = TexteAvantCurseur().TrimEnd();
                if (avant.EndsWith(":") || Regex.IsMatch(avant, @"\]\s*(de|of)$", RegexOptions.IgnoreCase))
                    OuvrirAutocompletion(forcer: true);
                return;
            }
            if (char.IsLetter(c) || c == '_') OuvrirAutocompletion(forcer: false);
        }

        private string TexteAvantCurseur()
        {
            int pos = CurrentPosition;
            int debutLigne = Lines[LineFromPosition(pos)].Position;
            return GetTextRange(debutLigne, pos - debutLigne);
        }

        /// <summary>Ctrl+Espace : ouvre la liste même sans lettre tapée ; si elle est ouverte, affiche ou masque les détails.</summary>
        private void OuvrirAutocompletionForcee()
        {
            if (ListeOuverte) { _liste.AfficherDetail = !_liste.AfficherDetail; PlacerListe(); return; }
            OuvrirAutocompletion(forcer: true);
        }

        private void OuvrirAutocompletion(bool forcer)
        {
            int pos = CurrentPosition;
            if (SelectionStart != SelectionEnd) return;
            int debutMot = WordStartPosition(pos, true);
            int longueur = pos - debutMot;
            if (!forcer && longueur < 1) return;
            if (pos > 0)
            {
                int style = GetStyleAt(Math.Max(0, pos - 1));
                if (style == S_CHAINE || style == S_COMMENTAIRE || style == S_COMMENTAIRE_BLOC) return;
            }
            string prefixe = longueur > 0 ? GetTextRange(debutMot, longueur) : "";
            if (prefixe.Length > 0 && char.IsDigit(prefixe[0])) return;

            var contexte = ContexteCourant(out string structure);
            if (contexte == Contexte.Aucun) return;

            _candidats = Proposer(contexte, structure, prefixe);
            for (int i = 0; i < _candidats.Count; i++) _candidats[i].Rang = i;
            _ancre = debutMot;
            _ouverteForcee = forcer;
            _ligneListe = LineFromPosition(pos);
            if (!Filtrer(prefixe)) { FermerListe(); return; }
            AfficherListe();
        }

        /// <summary>Met la liste à jour après une frappe, un effacement ou un déplacement du curseur.</summary>
        private void SurMiseAJourAutocompletion(object sender, UpdateUIEventArgs e)
        {
            if (_modele != null && (e.Change & UpdateChange.Selection) != 0) VerifierSortieModele();
            if (!ListeOuverte) return;
            if ((e.Change & (UpdateChange.VScroll | UpdateChange.HScroll)) != 0) { FermerListe(); return; }
            if ((e.Change & (UpdateChange.Content | UpdateChange.Selection)) == 0) return;

            int pos = CurrentPosition;
            if (SelectionStart != SelectionEnd || pos < _ancre || LineFromPosition(pos) != _ligneListe) { FermerListe(); return; }
            if (WordStartPosition(pos, true) != _ancre) { FermerListe(); return; }
            string prefixe = GetTextRange(_ancre, pos - _ancre);
            if (prefixe.Length == 0 && !_ouverteForcee) { FermerListe(); return; }
            if (!Filtrer(prefixe)) { FermerListe(); return; }
            AfficherListe();
        }

        /// <summary>Filtre et classe les candidats ; faux s'il ne reste rien d'utile à proposer.</summary>
        private bool Filtrer(string prefixe)
        {
            bool accent = prefixe.Any(ch => ch > 127);
            var res = new List<Correspondance>();
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool motComplet = false;
            foreach (var p in _candidats)
            {
                string texte = p.Texte;
                if (string.IsNullOrEmpty(texte)) continue;
                string insere = texte;
                if (accent && FormesAccentuees.TryGetValue(texte, out var acc)) insere = acc;
                string libelle = p.Libelle ?? insere;

                if (!Correspond(prefixe, insere, out int score, out int[] positions))
                {
                    // Recherche par alias (sqrt → Racine, if → Si…)
                    string trouve = null;
                    if (p.Alias != null)
                        foreach (var a in p.Alias)
                            if (!string.IsNullOrEmpty(a) && Correspond(prefixe, a, out int sa, out _) && sa > score) { score = sa - 150; trouve = a; }
                    if (trouve == null) continue;
                    positions = Array.Empty<int>();
                    res.Add(new Correspondance { P = p, Score = score, Positions = positions, Alias = trouve, TexteInsere = insere, Libelle = libelle });
                    continue;
                }
                // Le mot exact déjà tapé n'apporte rien… sauf s'il ouvre un modèle (Si → Si … Alors … FinSi).
                // Le mot est alors complet : la liste se ferme, pour qu'Entrée passe simplement à la ligne (« Fin », « Sinon »…).
                if (string.IsNullOrEmpty(p.Insertion) && Normaliser(insere) == Normaliser(prefixe)) { motComplet = true; continue; }
                // Les lettres retrouvées sont repérées dans le libellé affiché
                if (p.Libelle != null && !p.Libelle.StartsWith(insere, StringComparison.Ordinal)) positions = Array.Empty<int>();
                if (!vus.Add(libelle + "\u0001" + (p.Insertion ?? ""))) continue;
                res.Add(new Correspondance { P = p, Score = score, Positions = positions, TexteInsere = insere, Libelle = libelle });
            }
            if (res.Count == 0 || motComplet) return false;

            int Groupe(int s) => s >= 900 ? 4 : s >= 760 ? 3 : s >= 620 ? 2 : s >= 400 ? 1 : 0;
            int Usage(Proposition p) => _usages.TryGetValue(p.Cle, out int n) ? n : 0;
            _resultats = res
                .OrderByDescending(c => prefixe.Length == 0 ? 0 : Groupe(c.Score))
                .ThenByDescending(c => Math.Min(Usage(c.P), 8))
                .ThenBy(c => c.P.Rang)
                .ThenByDescending(c => c.Score)
                .Take(200)
                .ToList();
            return true;
        }

        private void AfficherListe()
        {
            try
            {
                if (_liste == null || _liste.IsDisposed)
                {
                    _liste = new ListeAutocompletion();
                    _liste.Validation += i => { if (i >= 0 && i < _resultats.Count) Valider(_resultats[i]); };
                }
                var t = _theme ?? ThemeManager.Courant;
                var elements = _resultats.Select(c => VersElement(c, t)).ToList();
                _liste.Definir(elements, t, Anglais);
                PlacerListe();
                SuivreFenetre();
            }
            catch (Exception ex) { Journal.Avertir("Liste d'autocomplétion", ex); }
        }

        private void PlacerListe()
        {
            if (_liste == null || _liste.IsDisposed || _ancre < 0) return;
            int ligne = LineFromPosition(_ancre);
            var coin = PointToScreen(new Point(PointXFromPosition(_ancre), PointYFromPosition(_ancre)));
            _liste.Placer(FindForm(), coin, Lines[ligne].Height);
        }

        /// <summary>La liste se ferme quand la fenêtre est déplacée, redimensionnée ou quittée.</summary>
        private void SuivreFenetre()
        {
            var f = FindForm();
            if (f == null || f == _formeSuivie) return;
            if (_formeSuivie != null)
            {
                _formeSuivie.Deactivate -= SurFenetreChangee;
                _formeSuivie.Move -= SurFenetreChangee;
                _formeSuivie.Resize -= SurFenetreChangee;
            }
            _formeSuivie = f;
            f.Deactivate += SurFenetreChangee;
            f.Move += SurFenetreChangee;
            f.Resize += SurFenetreChangee;
        }

        private void SurFenetreChangee(object sender, EventArgs e) => FermerListe();

        private void FermerListe()
        {
            _liste?.Masquer();
            _ancre = -1;
            _ouverteForcee = false;
        }

        private static readonly Dictionary<GenreProposition, (string fr, string en, string pastille)> Natures = new Dictionary<GenreProposition, (string, string, string)>
        {
            [GenreProposition.MotCle] = ("mot-clé", "keyword", "k"),
            [GenreProposition.Modele] = ("modèle", "snippet", "{ }"),
            [GenreProposition.Variable] = ("variable", "variable", "x"),
            [GenreProposition.Parametre] = ("paramètre", "parameter", "p"),
            [GenreProposition.Constante] = ("constante", "constant", "c"),
            [GenreProposition.Fonction] = ("fonction", "function", "f"),
            [GenreProposition.Procedure] = ("procédure", "procedure", "P"),
            [GenreProposition.Type] = ("type", "type", "T"),
            [GenreProposition.Champ] = ("champ", "field", "."),
            [GenreProposition.Mot] = ("mot du texte", "word", "ab"),
            [GenreProposition.FonctionIntegree] = ("fonction intégrée", "built-in", "ƒ"),
        };

        private Color CouleurNature(GenreProposition g, Theme t) => g switch
        {
            GenreProposition.MotCle => t.SyntaxeControle,
            GenreProposition.Modele => t.Accent,
            GenreProposition.Variable => t.Info,
            GenreProposition.Parametre => t.Info,
            GenreProposition.Constante => t.SyntaxeNombre,
            GenreProposition.Fonction => t.SyntaxeFonction,
            GenreProposition.Procedure => t.SyntaxeFonction,
            GenreProposition.Type => t.SyntaxeType,
            GenreProposition.Champ => t.Succes,
            GenreProposition.FonctionIntegree => t.SyntaxeFonction,
            _ => t.TexteSecondaire,
        };

        private ListeAutocompletion.Element VersElement(Correspondance c, Theme t)
        {
            var p = c.P;
            var nature = Natures.TryGetValue(p.Genre, out var n) ? n : ("", "", "?");
            string droite = !string.IsNullOrEmpty(p.TypeTexte) ? p.TypeTexte : (Anglais ? nature.Item2 : nature.Item1);

            string titre = p.Detail;
            string description = null;
            if (p.Genre == GenreProposition.MotCle || p.Genre == GenreProposition.Modele)
            {
                titre = c.Libelle;
                description = AideCourte(p.Texte) ?? p.Detail;
                if (description == titre) description = null;
                if (p.Detail != null && description != p.Detail) description = description == null ? p.Detail : p.Detail + "\n" + description;
            }
            else if (p.Genre == GenreProposition.FonctionIntegree)
            {
                titre = p.Detail;
                description = Anglais ? "Built-in function" : "Fonction fournie par AlgoCraft";
            }
            else if (p.Genre == GenreProposition.Mot)
            {
                titre = c.Libelle;
                description = Anglais ? "Word found in the document (the program has not been analysed yet)."
                                      : "Mot présent dans le document (le programme n'a pas encore pu être analysé).";
            }

            return new ListeAutocompletion.Element
            {
                Libelle = c.Libelle,
                Positions = c.Positions,
                Pastille = nature.Item3,
                Couleur = CouleurNature(p.Genre, t),
                Droite = droite,
                Titre = titre,
                Description = description,
                Apercu = ApercuModele(p.Insertion),
                Remarque = c.Alias == null ? null : (Anglais ? $"Found with « {c.Alias} »" : $"Trouvé avec « {c.Alias} »"),
            };
        }

        /// <summary>Aperçu lisible d'un modèle multiligne (champs remplacés par leur texte, curseur retiré).</summary>
        private string ApercuModele(string modele)
        {
            if (string.IsNullOrEmpty(modele) || !modele.Contains('\n')) return null;
            string s = RegexChamp.Replace(modele, m => m.Groups[2].Value).Replace("|", "");
            return s.Replace("\t", new string(' ', IndentWidth > 0 ? IndentWidth : 4)).TrimEnd('\n');
        }

        // ══════════════════════════════════════════════════════════════════
        // Recherche approchée
        // ══════════════════════════════════════════════════════════════════

        private static char Plier(char c)
        {
            c = char.ToLowerInvariant(c);
            if (c < 128) return c;
            string d = c.ToString().Normalize(NormalizationForm.FormD);
            foreach (char x in d)
                if (CharUnicodeInfo.GetUnicodeCategory(x) != UnicodeCategory.NonSpacingMark) return x;
            return c;
        }

        /// <summary>Début de « mot » dans un nom : première lettre, majuscule après une minuscule, lettre après « _ ».</summary>
        private static bool EstDebutPartie(string s, int i)
        {
            if (i == 0) return true;
            char a = s[i - 1], c = s[i];
            if (!char.IsLetterOrDigit(a)) return true;
            return char.IsUpper(c) && char.IsLower(a);
        }

        /// <summary>
        /// Vrai si <paramref name="motif"/> retrouve <paramref name="cible"/>. Score : 1000 (début exact) > 800 (début d'une
        /// partie du nom, ex. « pour » dans FinPour) > 650 (ailleurs dans le nom) > 300-600 (lettres dans l'ordre, ex. « fp »).
        /// </summary>
        private static bool Correspond(string motif, string cible, out int score, out int[] positions)
        {
            score = 0; positions = Array.Empty<int>();
            if (string.IsNullOrEmpty(motif)) { score = 1; return true; }
            if (string.IsNullOrEmpty(cible) || motif.Length > cible.Length) return false;

            var m = new char[motif.Length];
            for (int i = 0; i < motif.Length; i++) m[i] = Plier(motif[i]);
            var c = new char[cible.Length];
            for (int i = 0; i < cible.Length; i++) c[i] = Plier(cible[i]);
            string ms = new string(m), cs = new string(c);

            if (cs.StartsWith(ms, StringComparison.Ordinal))
            {
                score = 1000 - Math.Min(90, cible.Length - motif.Length);
                positions = Enumerable.Range(0, motif.Length).ToArray();
                return true;
            }
            int k = cs.IndexOf(ms, StringComparison.Ordinal);
            while (k > 0 && !EstDebutPartie(cible, k)) { int k2 = cs.IndexOf(ms, k + 1, StringComparison.Ordinal); if (k2 < 0) break; k = k2; }
            if (k > 0)
            {
                bool partie = EstDebutPartie(cible, k);
                if (motif.Length >= 2 || partie)
                {
                    score = (partie ? 800 : 650) - Math.Min(60, k) - Math.Min(30, cible.Length - motif.Length);
                    positions = Enumerable.Range(k, motif.Length).ToArray();
                    return true;
                }
            }
            if (motif.Length < 2) return false;

            // Lettres dans l'ordre : la première doit commencer le nom ou une de ses parties
            var pos = new int[m.Length];
            int j = -1, bonus = 0, ecarts = 0;
            for (int i = 0; i < m.Length; i++)
            {
                int trouve = -1;
                if (i > 0 && j + 1 < c.Length && c[j + 1] == m[i]) { trouve = j + 1; bonus += 25; }
                else
                {
                    for (int x = j + 1; x < c.Length; x++)
                        if (c[x] == m[i] && EstDebutPartie(cible, x)) { trouve = x; break; }
                    if (trouve >= 0) bonus += 40;
                    else
                        for (int x = j + 1; x < c.Length; x++)
                            if (c[x] == m[i]) { trouve = x; break; }
                }
                if (trouve < 0) return false;
                if (i == 0 && !EstDebutPartie(cible, trouve)) return false;
                if (i > 0) ecarts += trouve - j - 1;
                pos[i] = trouve; j = trouve;
            }
            score = Math.Min(600, 300 + bonus - Math.Min(120, ecarts * 4) - Math.Min(30, cible.Length - motif.Length));
            positions = pos;
            return true;
        }

        // ══════════════════════════════════════════════════════════════════
        // Clavier (appelé par ProcessCmdKey)
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Touches de la liste et des modèles à champs. Vrai si la touche a été traitée.</summary>
        private bool TraiterToucheAutocompletion(Keys touche)
        {
            if (ListeOuverte)
            {
                switch (touche)
                {
                    case Keys.Down: _liste.Deplacer(1); return true;
                    case Keys.Up: _liste.Deplacer(-1); return true;
                    case Keys.PageDown: _liste.Deplacer(8); return true;
                    case Keys.PageUp: _liste.Deplacer(-8); return true;
                    case Keys.Control | Keys.Home: _liste.PremierOuDernier(true); return true;
                    case Keys.Control | Keys.End: _liste.PremierOuDernier(false); return true;
                    case Keys.Enter:
                    case Keys.Tab:
                        int i = _liste.Selection;
                        if (i >= 0 && i < _resultats.Count) { Valider(_resultats[i]); return true; }
                        FermerListe();
                        return false;
                    case Keys.Escape: FermerListe(); return true;
                }
                return false;
            }
            if (_modele != null)
            {
                switch (touche)
                {
                    case Keys.Tab: ChampSuivant(1); return true;
                    case Keys.Shift | Keys.Tab: ChampSuivant(-1); return true;
                    case Keys.Escape: TerminerModele(); return true;
                }
            }
            return false;
        }

        // ══════════════════════════════════════════════════════════════════
        // Insertion
        // ══════════════════════════════════════════════════════════════════

        private void Valider(Correspondance c)
        {
            int debut = _ancre;
            FermerListe();
            if (debut < 0) return;
            int fin = Math.Max(CurrentPosition, WordEndPosition(CurrentPosition, true));
            var p = c.P;
            _usages[p.Cle] = (_usages.TryGetValue(p.Cle, out int n) ? n : 0) + 1;

            int ligne = LineFromPosition(debut);
            bool debutLigne = Lines[ligne].IndentPosition == debut;
            string insertion = p.Insertion;
            if (insertion != null && insertion.Contains('\n') && !debutLigne) insertion = null;   // un bloc ne s'insère qu'en début de ligne
            if (insertion != null && c.TexteInsere != p.Texte) insertion = insertion.Replace(p.Texte, c.TexteInsere);

            BeginUndoAction();
            try
            {
                DeleteRange(debut, fin - debut);
                SetEmptySelection(debut);
                if (string.IsNullOrEmpty(insertion))
                {
                    InsertText(debut, c.TexteInsere);
                    SetEmptySelection(debut + c.TexteInsere.Length);
                    // Une fermeture (FinSi, Sinon, Fin…) s'aligne sur l'ouverture de son bloc
                    if (debutLigne) DesindenterSiFermant(ligne);
                }
                else
                {
                    InsererModele(insertion);
                    if (debutLigne && (p.Texte.StartsWith("Sinon") || p.Texte.StartsWith("Else"))) DesindenterSiFermant(ligne);
                }
            }
            finally { EndUndoAction(); }

            if (p.Genre == GenreProposition.Fonction || p.Genre == GenreProposition.Procedure || p.Genre == GenreProposition.FonctionIntegree)
                BeginInvoke(new Action(AfficherSignature));
            if (p.RouvrirApres)
                BeginInvoke(new Action(() => OuvrirAutocompletion(forcer: true)));
        }

        // ══════════════════════════════════════════════════════════════════
        // Modèles à champs
        // ══════════════════════════════════════════════════════════════════

        private static readonly Regex RegexChamp = new Regex(@"\$\{(\d+):([^}]*)\}", RegexOptions.Compiled);

        private sealed class Arret { public int Ordre; public int Debut; public int Longueur; }

        private sealed class SessionModele
        {
            public List<Arret> Arrets = new List<Arret>();   // champs triés, puis l'arrêt final (Ordre = int.MaxValue)
            public int Index;
            public int PremiereLigne, DerniereLigne;
        }

        private SessionModele _modele;

        /// <summary>
        /// Insère un modèle de code au curseur en respectant l'indentation de la ligne.
        /// « \t » = un niveau d'indentation, « | » = position du curseur après insertion, « ${1:texte} » = champ
        /// (sélectionné ; Tab passe au champ suivant). Sans champ ni curseur, le premier mot de remplissage
        /// (condition, message, valeur…) est sélectionné.
        /// </summary>
        public void InsererModele(string modele)
        {
            if (string.IsNullOrEmpty(modele)) return;
            TerminerModele();
            int ligne = CurrentLine;
            int indentBase = Lines[ligne].Indentation;
            string marge = new string(' ', indentBase);
            string unNiveau = new string(' ', IndentWidth);

            var lignes = modele.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            var sb = new StringBuilder();
            for (int i = 0; i < lignes.Length; i++)
            {
                if (i > 0) sb.Append("\r\n").Append(marge);
                sb.Append(lignes[i].Replace("\t", unNiveau));
            }
            string brut = sb.ToString();

            // Insérer sur une ligne vide : on supprime ses espaces pour que l'indentation du modèle s'applique
            int pos = CurrentPosition;
            if (lignes.Length > 1 && Lines[ligne].Text.Trim().Length == 0)
            {
                DeleteRange(Lines[ligne].Position, Lines[ligne].EndPosition - Lines[ligne].Position - LongueurFinLigne(ligne));
                pos = Lines[ligne].Position;
                brut = marge + brut;
            }

            // Champs « ${n:texte} » et curseur « | » : positions calculées sur le texte final
            var arrets = new List<Arret>();
            var texte = new StringBuilder();
            int curseur = -1;
            for (int i = 0; i < brut.Length; i++)
            {
                if (brut[i] == '$' && i + 1 < brut.Length && brut[i + 1] == '{')
                {
                    var m = RegexChamp.Match(brut, i);
                    if (m.Success && m.Index == i)
                    {
                        arrets.Add(new Arret { Ordre = int.Parse(m.Groups[1].Value), Debut = texte.Length, Longueur = m.Groups[2].Value.Length });
                        texte.Append(m.Groups[2].Value);
                        i += m.Length - 1;
                        continue;
                    }
                }
                if (brut[i] == '|' && curseur < 0) { curseur = texte.Length; continue; }
                texte.Append(brut[i]);
            }
            string final = texte.ToString();

            InsertText(pos, final);

            if (arrets.Count > 0)
            {
                var session = new SessionModele();
                foreach (var a in arrets.OrderBy(a => a.Ordre)) { a.Debut += pos; session.Arrets.Add(a); }
                session.Arrets.Add(new Arret { Ordre = int.MaxValue, Debut = pos + (curseur >= 0 ? curseur : final.Length), Longueur = 0 });
                session.PremiereLigne = LineFromPosition(pos);
                session.DerniereLigne = LineFromPosition(pos + final.Length);
                _modele = session;
                AllerAuChamp(0);
                ScrollCaret();
                Focus();
                return;
            }

            if (curseur >= 0) { SetEmptySelection(pos + curseur); }
            else
            {
                // Sélectionner le premier mot à remplacer
                foreach (var m in new[] { "condition", "message", "valeur", "variable", "value", "expression", "Nom_Procedure", "Nom_Fonction" })
                {
                    int k = final.IndexOf(m, StringComparison.Ordinal);
                    if (k >= 0) { SetSelection(pos + k + m.Length, pos + k); ScrollCaret(); Focus(); return; }
                }
                SetEmptySelection(pos + final.Length);
            }
            ScrollCaret();
            Focus();
        }

        private void AllerAuChamp(int index)
        {
            var s = _modele;
            if (s == null) return;
            if (index < 0) index = 0;
            if (index >= s.Arrets.Count) { TerminerModele(); return; }
            s.Index = index;
            var a = s.Arrets[index];
            _deplacementModele = true;
            try
            {
                if (a.Longueur > 0) SetSelection(a.Debut + a.Longueur, a.Debut);
                else SetEmptySelection(a.Debut);
            }
            finally { _deplacementModele = false; }
            DessinerChamps();
            // L'arrêt final termine le modèle
            if (a.Ordre == int.MaxValue) TerminerModele();
        }

        private bool _deplacementModele;

        private void ChampSuivant(int sens) => AllerAuChamp((_modele?.Index ?? 0) + sens);

        private void TerminerModele()
        {
            if (_modele == null) return;
            _modele = null;
            IndicatorCurrent = IndicateurChamp;
            IndicatorClearRange(0, TextLength);
        }

        /// <summary>Le modèle se termine quand le curseur quitte ses lignes.</summary>
        private void VerifierSortieModele()
        {
            if (_modele == null || _deplacementModele) return;
            int l = CurrentLine;
            if (l < _modele.PremiereLigne || l > _modele.DerniereLigne) TerminerModele();
        }

        /// <summary>Suit la position des champs quand le texte change (frappe dans un champ, ailleurs…).</summary>
        private void AjusterModele(int position, int delta)
        {
            var s = _modele;
            if (s == null || delta == 0) return;
            if (delta > 0)
            {
                foreach (var a in s.Arrets)
                {
                    if (position < a.Debut) a.Debut += delta;
                    else if (position <= a.Debut + a.Longueur) a.Longueur += delta;
                }
            }
            else
            {
                int lg = -delta, finSuppr = position + lg;
                foreach (var a in s.Arrets)
                {
                    int fin = a.Debut + a.Longueur;
                    int nd = a.Debut <= position ? a.Debut : (a.Debut >= finSuppr ? a.Debut - lg : position);
                    int nf = fin <= position ? fin : (fin >= finSuppr ? fin - lg : position);
                    a.Debut = nd; a.Longueur = Math.Max(0, nf - nd);
                }
            }
            if (IsHandleCreated) BeginInvoke(new Action(() =>
            {
                if (_modele == null) return;
                try
                {
                    _modele.PremiereLigne = LineFromPosition(Math.Min(TextLength, _modele.Arrets.Min(a => a.Debut)));
                    _modele.DerniereLigne = LineFromPosition(Math.Min(TextLength, _modele.Arrets.Max(a => a.Debut + a.Longueur)));
                    DessinerChamps();
                }
                catch (Exception ex) { Journal.Avertir("Champs du modèle", ex); }
            }));
        }

        private void DessinerChamps()
        {
            IndicatorCurrent = IndicateurChamp;
            IndicatorClearRange(0, TextLength);
            Indicators[IndicateurChamp].ForeColor = (_theme ?? ThemeManager.Courant).Accent;
            if (_modele == null) return;
            for (int i = _modele.Index; i < _modele.Arrets.Count; i++)
            {
                var a = _modele.Arrets[i];
                if (a.Longueur > 0 && a.Debut >= 0 && a.Debut + a.Longueur <= TextLength) IndicatorFillRange(a.Debut, a.Longueur);
            }
        }

        private int LongueurFinLigne(int ligne)
        {
            string t = Lines[ligne].Text;
            if (t.EndsWith("\r\n")) return 2;
            if (t.EndsWith("\n") || t.EndsWith("\r")) return 1;
            return 0;
        }

        // ══════════════════════════════════════════════════════════════════
        // Contexte
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Détermine ce que l'utilisateur est en train d'écrire.</summary>
        private Contexte ContexteCourant(out string structure)
        {
            structure = null;
            int pos = CurrentPosition;
            int debutMot = WordStartPosition(pos, true);
            int ligne = LineFromPosition(pos);
            int debutLigne = Lines[ligne].Position;
            string avant = GetTextRange(debutLigne, debutMot - debutLigne);
            string avantTrim = avant.TrimEnd();

            // Champ : « p. » / « pts[i]. »
            var m = Regex.Match(avant, @"([\p{L}_][\p{L}\p{N}_]*)\s*(\[[^\]]*\])*\.\s*$");
            if (m.Success)
            {
                string nom = m.Groups[1].Value;
                var s = TrouverSymbole(nom, ligne);
                structure = s?.TypeStructure;
                return structure != null && _champsStructures.ContainsKey(structure) ? Contexte.Champ : Contexte.Aucun;
            }

            // Type : après « : » ou « tableau[…] de »
            if (avantTrim.EndsWith(":") || Regex.IsMatch(avantTrim, @"\]\s*(de|of)$", RegexOptions.IgnoreCase))
                return Contexte.Type;

            string premier = PremierMot(avant);
            if (avantTrim.Length == 0)
                return DansDeclarations(ligne) ? Contexte.Declaration : Contexte.DebutLigne;

            // Nom d'une nouvelle variable dans une ligne de déclaration (« a, b » avant le « : ») : pas de liste
            if (DansDeclarations(ligne) && !avant.Contains(":")) return Contexte.Aucun;
            // Nom d'une nouvelle routine
            if ((premier == "fonction" || premier == "function" || premier == "procedure" || premier == "structure" ||
                 premier == "algorithme" || premier == "algorithm") && !avant.Contains("(")) return Contexte.Aucun;

            if (premier == "pour" || premier == "for")
            {
                // « Pour i » : le compteur est un nom choisi par l'utilisateur
                int mots = Regex.Matches(avant, @"[\p{L}_][\p{L}\p{N}_']*").Count;
                return mots >= 2 ? Contexte.BouclePour : Contexte.Expression;
            }
            return Contexte.Expression;
        }

        /// <summary>Vrai si la ligne est dans un bloc Variables / Constantes / Structure (avant « Debut »).</summary>
        private bool DansDeclarations(int ligne)
        {
            for (int l = ligne - 1; l >= 0 && l >= ligne - 300; l--)
            {
                string t = Lines[l].Text.Trim();
                if (t.Length == 0 || t.StartsWith("//") || t.StartsWith("#")) continue;
                string mot = PremierMot(t);
                if (EntetesDeclarations.Contains(Normaliser(t)) || mot == "structure" || mot == "struct" || mot == "type") return true;
                // Une ligne « nom : type » : on continue de remonter
                if (Regex.IsMatch(t, @"^[\p{L}_][\p{L}\p{N}_]*(\s*,\s*[\p{L}_][\p{L}\p{N}_]*)*\s*:") || Regex.IsMatch(t, @"^[\p{L}_][\p{L}\p{N}_]*\s*=")) continue;
                return false;
            }
            return false;
        }

        /// <summary>Mot-clé qui ouvre le bloc dans lequel se trouve la ligne (« si », « pour », « fonction »…), ou null.</summary>
        private string MotOuvertureBloc(int ligne) => MotOuvertureBloc(ligne, out _);

        /// <summary>Fermetures à proposer pour le bloc ouvert : « Répéter … Fois » se ferme par FinRepeter (pas par Jusqu'à).</summary>
        private (string[] fr, string[] en)? FermeturesDuBloc(int ligne, out string ouverture)
        {
            ouverture = MotOuvertureBloc(ligne, out int l);
            if (ouverture == null || !Fermetures.TryGetValue(ouverture, out var f)) return null;
            if ((ouverture == "repeter" || ouverture == "repeat") && l >= 0 &&
                Regex.IsMatch(Lines[l].Text, @"\b(fois|times)\b", RegexOptions.IgnoreCase))
                return (new[] { "FinRepeter" }, new[] { "EndRepeat" });
            return f;
        }

        private string MotOuvertureBloc(int ligne, out int ligneOuverture)
        {
            ligneOuverture = -1;
            int profondeur = 0;
            for (int l = ligne - 1; l >= 0; l--)
            {
                var g = Analyser(Lines[l].Text);
                string mot = PremierMot(Lines[l].Text);
                if (mot == "tant") mot = "tantque";
                if (g == GenreLigne.Fermant) profondeur++;
                else if (g == GenreLigne.Ouvrant || g == GenreLigne.Intermediaire)
                {
                    if (profondeur == 0) { ligneOuverture = l; return mot; }
                    if (g == GenreLigne.Ouvrant) profondeur--;
                }
            }
            return null;
        }

        /// <summary>Routine dans laquelle se trouve la ligne (la plus proche au-dessus, si on n'est pas dans le corps principal).</summary>
        private string RoutineCourante(int ligne)
        {
            string meilleure = null; int meilleureLigne = -1;
            foreach (var kv in _lignesRoutines)
                if (kv.Value - 1 <= ligne && kv.Value > meilleureLigne) { meilleure = kv.Key; meilleureLigne = kv.Value; }
            if (meilleure == null) return null;
            for (int l = meilleureLigne; l < ligne && l < Lines.Count; l++)
            {
                string mot = PremierMot(Lines[l].Text.Trim());
                if (mot == "finfonction" || mot == "finprocedure" || mot == "endfunction" || mot == "endprocedure") return null;
            }
            return meilleure;
        }

        private SymboleEditeur TrouverSymbole(string nom, int ligne)
        {
            string routine = RoutineCourante(ligne);
            return _symboles.FirstOrDefault(s => s.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase) && s.Routine != null && s.Routine == routine)
                ?? _symboles.FirstOrDefault(s => s.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase) && s.Routine == null);
        }

        // ══════════════════════════════════════════════════════════════════
        // Construction de la liste selon le contexte
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Modèle d'appel « Nom(${1:a}, ${2:b}) » à partir des noms de paramètres.</summary>
        private static string ModeleAppel(string nom, IReadOnlyList<string> parametres)
        {
            if (parametres == null || parametres.Count == 0) return nom + "()";
            return nom + "(" + string.Join(", ", parametres.Select((x, i) => "${" + (i + 1) + ":" + x + "}")) + ")";
        }

        /// <summary>Paramètres lus dans la description d'une fonction intégrée : « Puissance(x, n) : … » → x, n.</summary>
        private static string[] ParametresIntegree(FonctionIntegree f, bool anglais = false)
        {
            var m = Regex.Match((anglais ? f.DescriptionEn : f.Description) ?? "", @"^\s*[\p{L}\p{N}_]+\(([^)]*)\)");
            if (!m.Success) return Array.Empty<string>();
            return m.Groups[1].Value.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0 && x != "…" && x != "...").ToArray();
        }

        private List<Proposition> Proposer(Contexte contexte, string structure, string prefixe)
        {
            var l = new List<Proposition>();
            int ligne = CurrentLine;
            string routine = RoutineCourante(ligne);
            bool en = Anglais;

            Proposition Ajouter(string texte, GenreProposition genre, string detail, string insertion = null, string libelle = null, string type = null, string[] alias = null)
            {
                var p = new Proposition { Texte = texte, Genre = genre, Detail = detail, Insertion = insertion, Libelle = libelle, TypeTexte = type, Alias = alias ?? AliasLangue(texte) };
                l.Add(p);
                return p;
            }

            IEnumerable<SymboleEditeur> Visibles() =>
                _symboles.Where(s => s.Routine == null || s.Routine == routine)
                         .OrderBy(s => s.Routine == routine && routine != null ? 0 : 1);

            void AjouterValeurs()
            {
                foreach (var s in Visibles().Where(s => s.Genre == GenreProposition.Parametre || s.Genre == GenreProposition.Variable || s.Genre == GenreProposition.Constante))
                {
                    var p = Ajouter(s.Nom, s.Genre, s.Detail, type: s.TypeTexte);
                    if (s.TypeStructure != null && !s.EstTableau) { p.Insertion = s.Nom + ".|"; p.RouvrirApres = true; }
                }
                foreach (var s in _symboles.Where(s => s.Genre == GenreProposition.Fonction))
                    Ajouter(s.Nom, s.Genre, s.Detail, ModeleAppel(s.Nom, s.Parametres), type: s.TypeTexte);
                foreach (var f in AlgoCraft.Core.Semantique.FonctionsIntegrees.Toutes.Where(x => !x.EstProcedure))
                {
                    string nom = en ? NomAnglais(f) : f.Nom;
                    var ps = ParametresIntegree(f, en);
                    var alias = f.Alias.Concat(en ? new[] { f.Nom } : Array.Empty<string>()).Where(a => !a.Equals(nom, StringComparison.OrdinalIgnoreCase)).ToArray();
                    Ajouter(nom, GenreProposition.FonctionIntegree, en ? f.DescriptionEn : f.Description, f.AriteMax == 0 ? nom + "()" : ModeleAppel(nom, ps), alias: alias);
                }
                foreach (var m in MotsExpression) Ajouter(en ? m.en : m.fr, GenreProposition.MotCle, Detail(m.detail, en));
            }

            void AjouterValeursFonctions()
            {
                foreach (var s in _symboles.Where(s => s.Genre == GenreProposition.Fonction))
                    Ajouter(s.Nom, s.Genre, s.Detail, ModeleAppel(s.Nom, s.Parametres), type: s.TypeTexte);
                foreach (var f in AlgoCraft.Core.Semantique.FonctionsIntegrees.Toutes.Where(x => !x.EstProcedure))
                {
                    string nom = en ? NomAnglais(f) : f.Nom;
                    var alias = f.Alias.Concat(en ? new[] { f.Nom } : Array.Empty<string>()).Where(a => !a.Equals(nom, StringComparison.OrdinalIgnoreCase)).ToArray();
                    Ajouter(nom, GenreProposition.FonctionIntegree, en ? f.DescriptionEn : f.Description,
                            f.AriteMax == 0 ? nom + "()" : ModeleAppel(nom, ParametresIntegree(f, en)), alias: alias);
                }
            }

            void AjouterMotsDuDocument()
            {
                // Noms présents dans le texte (utile tant que l'algorithme contient une erreur)
                if (prefixe.Length < 1) return;
                var connus = new HashSet<string>(l.Select(p => p.Texte), StringComparer.OrdinalIgnoreCase);
                foreach (var mot in MotsDuDocument(prefixe))
                    if (!connus.Contains(mot)) Ajouter(mot, GenreProposition.Mot, mot);
            }

            switch (contexte)
            {
                case Contexte.Champ:
                    if (structure != null && _champsStructures.TryGetValue(structure, out var champs))
                        foreach (var c in champs)
                        {
                            var parts = c.Split('\u0001');
                            Ajouter(parts[0], GenreProposition.Champ, $"Champ {parts[0]} : {parts[1]} — {structure}", type: parts[1]);
                        }
                    break;

                case Contexte.Type:
                    foreach (var t in TypesSimples)
                        Ajouter(en ? t.en : t.fr, GenreProposition.Type, Detail(t.detail, en),
                            t.fr == "tableau" ? (en ? "array[${1:10}] of |" : "tableau[${1:10}] de |") : null,
                            alias: new[] { en ? t.fr : t.en });
                    foreach (var s in _symboles.Where(s => s.Genre == GenreProposition.Type)) Ajouter(s.Nom, GenreProposition.Type, s.Detail, type: "structure");
                    break;

                case Contexte.Declaration:
                    foreach (var i in Instructions.Where(i => i.fr == "Debut" || i.fr == "Variables" || i.fr == "Constantes" || i.fr == "Fonction" || i.fr == "Procedure" || i.fr == "Structure"))
                        Ajouter(en ? i.en : i.fr, i.modeleFr != null ? GenreProposition.Modele : GenreProposition.MotCle, Detail(i.detail, en), en ? i.modeleEn : i.modeleFr, en ? i.libelleEn : i.libelleFr);
                    if (FermeturesDuBloc(ligne, out string o) is { } fd)
                        foreach (var f in en ? fd.en : fd.fr) Ajouter(f, GenreProposition.MotCle, (en ? "Closes the « " : "Ferme le bloc « ") + o + " »");
                    break;

                case Contexte.DebutLigne:
                    // 1. La fermeture du bloc ouvert, en premier
                    var fermeturesBloc = FermeturesDuBloc(ligne, out string ouverture);
                    if (fermeturesBloc is { } fermetures)
                        foreach (var f in en ? fermetures.en : fermetures.fr)
                            Ajouter(f, GenreProposition.MotCle,
                                f.StartsWith("Fin") || f.StartsWith("End") ? (en ? $"Closes the « {ouverture} » block" : $"Ferme le bloc « {ouverture} »") : AideCourte(f),
                                f == "SinonSi" || f == "ElseIf" ? (en ? "ElseIf ${1:condition} Then" : "SinonSi ${1:condition} Alors") :
                                (f == "Retourne" || f == "Return" ? f + " |" : (f == "Jusqu'à" || f == "Until" ? f + " ${1:condition}" : null)));
                    // 2. Les instructions, avec leur modèle
                    foreach (var i in Instructions)
                    {
                        if (i.fr == "Retourne" && (routine == null || !_symboles.Any(s => s.Nom == routine && s.Genre == GenreProposition.Fonction))) continue;
                        if (i.fr == "Algorithme" && ligne > 2) continue;
                        bool declaration = i.fr == "Fonction" || i.fr == "Procedure" || i.fr == "Structure" || i.fr == "Variables" || i.fr == "Constantes" || i.fr == "Debut";
                        if (declaration && ouverture != null) continue;   // dans un bloc, pas de déclarations
                        Ajouter(en ? i.en : i.fr, i.modeleFr != null ? GenreProposition.Modele : GenreProposition.MotCle, Detail(i.detail, en), en ? i.modeleEn : i.modeleFr, en ? i.libelleEn : i.libelleFr);
                    }
                    // 3. Variables (affectation : « x <- »), cases de tableau, structures, procédures (appel)
                    foreach (var s in Visibles().Where(s => s.Genre == GenreProposition.Variable || s.Genre == GenreProposition.Parametre))
                    {
                        string insertion = s.EstTableau ? s.Nom + "[${1:i}] <- |"
                                         : s.TypeStructure != null ? s.Nom + ".|"
                                         : s.Nom + " <- |";
                        var p = Ajouter(s.Nom, s.Genre, s.Detail, insertion, type: s.TypeTexte);
                        p.RouvrirApres = s.TypeStructure != null && !s.EstTableau;
                    }
                    foreach (var s in _symboles.Where(s => s.Genre == GenreProposition.Procedure))
                        Ajouter(s.Nom, s.Genre, s.Detail, ModeleAppel(s.Nom, s.Parametres), type: s.TypeTexte);
                    // 4. Procédures intégrées (version 4.12) : Pause, TracerPoint, TracerSegment, EffacerDessin
                    foreach (var f in AlgoCraft.Core.Semantique.FonctionsIntegrees.Toutes.Where(x => x.EstProcedure))
                    {
                        string nom = en ? NomAnglais(f) : f.Nom;
                        var ps = ParametresIntegree(f, en);
                        Ajouter(nom, GenreProposition.Procedure, en ? f.DescriptionEn : f.Description, ps.Length == 0 ? nom + "()" : ModeleAppel(nom, ps),
                                alias: f.Alias.Where(a => !a.Equals(nom, StringComparison.OrdinalIgnoreCase)).ToArray());
                    }
                    // 5. Fonctions (du programme puis intégrées) : « Pgcd » en début de ligne doit aussi être trouvé
                    //    (le résultat s'utilise ensuite : x <- Pgcd(a, b), Ecrire(…) ; l'ampoule le propose aussi).
                    AjouterValeursFonctions();
                    AjouterMotsDuDocument();
                    break;

                case Contexte.BouclePour:
                    if (Regex.IsMatch(TexteAvantCurseur(), @"^\s*(pour|for)\s+(chaque|each)\b", RegexOptions.IgnoreCase))
                    {
                        // Pour Chaque x Dans t Faire
                        bool aDans = Regex.IsMatch(TexteAvantCurseur(), @"\b(dans|in)\b", RegexOptions.IgnoreCase);
                        string aide = en ? "For Each loop: For Each item In array Do" : "Boucle Pour Chaque : Pour Chaque element Dans tableau Faire";
                        if (!aDans) Ajouter(en ? "In" : "Dans", GenreProposition.MotCle, aide, en ? "In |" : "Dans |");
                        else Ajouter(en ? "Do" : "Faire", GenreProposition.MotCle, aide);
                        AjouterValeurs();
                        AjouterMotsDuDocument();
                        break;
                    }
                    foreach (var w in en ? new[] { "from", "to", "step", "Do" } : new[] { "allant", "de", "à", "pas", "Faire" })
                        Ajouter(w, GenreProposition.MotCle, en ? "For loop: For i from start to end [step s] Do" : "Boucle Pour : Pour i allant de début à fin [pas p] Faire",
                            w == "allant" ? "allant de " : null);
                    AjouterValeurs();
                    AjouterMotsDuDocument();
                    break;

                case Contexte.Expression:
                    // Mots qui terminent une condition sur la même ligne (en premier : « Al » doit donner « Alors », pas « Alea »)
                    string premier = PremierMot(TexteAvantCurseur());
                    if (premier == "si" || premier == "sinonsi" || premier == "if" || premier == "elseif") Ajouter(en ? "Then" : "Alors", GenreProposition.MotCle, en ? "Ends the condition" : "Termine la condition");
                    if (premier == "tantque" || premier == "tant" || premier == "while") Ajouter(en ? "Do" : "Faire", GenreProposition.MotCle, en ? "Ends the condition" : "Termine la condition");
                    // « Pour ▮ » : Chaque (Pour Chaque … Dans … Faire) ou le nom du compteur
                    if ((premier == "pour" || premier == "for") && Regex.Matches(TexteAvantCurseur(), @"[\p{L}_][\p{L}\p{N}_']*").Count <= 2)
                        Ajouter(en ? "Each" : "Chaque", GenreProposition.Modele, en ? "For Each loop: goes through each cell of an array (or each letter of a text)" : "Boucle Pour Chaque : parcourt chaque case d'un tableau (ou chaque lettre d'un texte)",
                                en ? "Each ${1:item} In ${2:array} Do" : "Chaque ${1:element} Dans ${2:tableau} Faire",
                                en ? "Each … In … Do" : "Chaque … Dans … Faire");
                    // « Répéter 5 ▮ » : Fois
                    if ((premier == "repeter" || premier == "repeat") && Regex.IsMatch(TexteAvantCurseur(), @"^\s*\S+\s+\S"))
                        Ajouter(en ? "Times" : "Fois", GenreProposition.MotCle, en ? "Repeat … Times loop: runs the block exactly n times" : "Boucle Répéter … Fois : exécute le bloc exactement n fois");
                    AjouterValeurs();
                    AjouterMotsDuDocument();
                    break;
            }

            // Suggestions de la base de données de l'application (modèles de code), en complément
            if (FournisseurSuggestions != null && (contexte == Contexte.DebutLigne || contexte == Contexte.Expression) && prefixe.Length > 0)
            {
                try
                {
                    foreach (var s in FournisseurSuggestions(prefixe) ?? Enumerable.Empty<KeyValuePair<string, string>>())
                    {
                        if (string.IsNullOrWhiteSpace(s.Key) || s.Key.Contains(' ')) continue;
                        if (l.Any(p => p.Texte.Equals(s.Key, StringComparison.OrdinalIgnoreCase))) continue;
                        bool modele = !string.IsNullOrWhiteSpace(s.Value) && contexte == Contexte.DebutLigne;
                        Ajouter(s.Key, modele ? GenreProposition.Modele : GenreProposition.MotCle, en ? "Suggestion" : "Suggestion de la base AlgoCraft", modele ? s.Value : null);
                    }
                }
                catch (Exception ex) { Journal.Avertir("Suggestions (base de données)", ex); }
            }
            return l;
        }

        private static readonly Dictionary<string, string> _nomsAnglais = new Dictionary<string, string>();

        /// <summary>Nom anglais d'une fonction intégrée (Racine → Sqrt), calculé une fois.</summary>
        private static string NomAnglais(FonctionIntegree f)
        {
            if (_nomsAnglais.TryGetValue(f.Nom, out var deja)) return deja;
            string en = AlgoCraft.Core.Lexique.TraducteurMotsCles.VersAnglais(f.Nom + "(1)");
            string nom = en.EndsWith("(1)") ? en.Substring(0, en.Length - 3) : f.Nom;
            _nomsAnglais[f.Nom] = nom;
            return nom;
        }

        private static readonly Regex MotRegex = new Regex(@"[\p{L}_][\p{L}\p{N}_]*", RegexOptions.Compiled);

        private IEnumerable<string> MotsDuDocument(string prefixe)
        {
            var mots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string texte = TextLength > 200_000 ? GetTextRange(0, 200_000) : Text;
            texte = Regex.Replace(texte, "\"[^\"\\r\\n]*\"|//[^\\r\\n]*|#[^\\r\\n]*", " ");   // sans chaînes ni commentaires
            int pos = CurrentPosition;
            char premiere = Plier(prefixe[0]);
            foreach (Match m in MotRegex.Matches(texte))
            {
                if (m.Length < 2 || Plier(m.Value[0]) != premiere) continue;
                if (m.Index <= pos && m.Index + m.Length >= pos) continue;   // le mot en cours de frappe
                string n = Normaliser(m.Value);
                if (MotsStructure.Contains(n) || MotsControle.Contains(n) || MotsType.Contains(n) || MotsLogique.Contains(n) ||
                    MotsEntreesSorties.Contains(n) || MotsBoucleContextuels.Contains(n)) continue;
                mots.Add(m.Value);
                if (mots.Count > 60) break;
            }
            return mots;
        }

        private string AideCourte(string mot)
        {
            string n = Normaliser(mot);
            if (AnglaisVersFrancais.TryGetValue(n, out var fr)) n = Normaliser(fr);
            var aide = Anglais ? AideContextuelleEn : AideContextuelle;
            foreach (var kv in aide)
                if (Normaliser(kv.Key) == n) return kv.Value;
            return null;
        }

        // ══════════════════════════════════════════════════════════════════
        // Aide aux arguments et aide au survol
        // ══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Position de la parenthèse ouverte (non refermée) qui précède le curseur sur la ligne, ou -1.
        /// <paramref name="argument"/> = numéro de l'argument en cours (0 = le premier).
        /// </summary>
        private int ParentheseOuverte(out int argument, out string nom)
        {
            argument = 0; nom = null;
            int pos = CurrentPosition;
            int debutLigne = Lines[LineFromPosition(pos)].Position;
            string avant = GetTextRange(debutLigne, pos - debutLigne);
            int profondeur = 0, virgules = 0;
            bool dansChaine = false;
            for (int i = avant.Length - 1; i >= 0; i--)
            {
                char c = avant[i];
                if (c == '"') { dansChaine = !dansChaine; continue; }
                if (dansChaine) continue;
                if (c == ')' || c == ']') profondeur++;
                else if (c == '[') { if (profondeur > 0) profondeur--; }
                else if (c == '(')
                {
                    if (profondeur > 0) { profondeur--; continue; }
                    int j = i - 1;
                    while (j >= 0 && avant[j] == ' ') j--;
                    int fin = j + 1;
                    while (j >= 0 && (char.IsLetterOrDigit(avant[j]) || avant[j] == '_')) j--;
                    nom = avant.Substring(j + 1, fin - j - 1);
                    argument = virgules;
                    return debutLigne + i;
                }
                else if (c == ',' && profondeur == 0) virgules++;
            }
            return -1;
        }

        /// <summary>Signature de la fonction dont on écrit les arguments, avec le paramètre en cours mis en valeur.</summary>
        private void AfficherSignature()
        {
            try
            {
                int ouverture = ParentheseOuverte(out int argument, out string mot);
                if (ouverture < 0 || string.IsNullOrEmpty(mot)) { CallTipCancel(); return; }
                string texte = null;
                var s = _symboles.FirstOrDefault(x => (x.Genre == GenreProposition.Fonction || x.Genre == GenreProposition.Procedure)
                                                      && x.Nom.Equals(mot, StringComparison.OrdinalIgnoreCase));
                if (s != null) texte = s.Detail;
                else { var fi = AlgoCraft.Core.Semantique.FonctionsIntegrees.Trouver(Normaliser(mot)); texte = Anglais ? fi?.DescriptionEn : fi?.Description; }
                if (texte == null) { CallTipCancel(); return; }

                CallTipSetPosition(true);   // au-dessus : la liste d'autocomplétion s'ouvre en dessous
                CallTipShow(ouverture, texte);

                // Paramètre en cours : n-ième élément entre les parenthèses de la signature
                int p1 = texte.IndexOf('('), p2 = p1 >= 0 ? texte.IndexOf(')', p1) : -1;
                if (p1 >= 0 && p2 > p1)
                {
                    int debut = p1 + 1, n = 0;
                    for (int i = p1 + 1; i <= p2; i++)
                    {
                        if (i == p2 || texte[i] == ',')
                        {
                            if (n == argument)
                            {
                                while (debut < i && texte[debut] == ' ') debut++;
                                if (i > debut) CallTipSetHlt(debut, i);
                                break;
                            }
                            n++; debut = i + 1;
                        }
                    }
                }
            }
            catch (Exception ex) { Journal.Avertir("Aide aux arguments", ex); }
        }

        private void SurSurvolDebut(object sender, DwellEventArgs e)
        {
            if (e.Position < 0 || ListeOuverte) return;
            // Une erreur sous la souris ?
            foreach (var ind in new[] { IndicateurErreur, IndicateurAvertissement })
            {
                if (Indicators[ind].ValueAt(e.Position) != 0)
                {
                    int ligne = LineFromPosition(e.Position);
                    var d = _diagnostics.FirstOrDefault(x => x.Ligne - 1 == ligne);
                    if (d != null) { CallTipSetPosition(false); CallTipShow(e.Position, d.ToString()); return; }
                }
            }
            string mot = GetWordFromPosition(e.Position);
            if (string.IsNullOrWhiteSpace(mot)) return;
            int st = GetStyleAt(e.Position);
            if (st == S_CHAINE || st == S_COMMENTAIRE || st == S_COMMENTAIRE_BLOC) return;
            int debut = WordStartPosition(e.Position, true);
            CallTipSetPosition(false);

            // Nom du programme : variable, paramètre, routine…
            var s = TrouverSymbole(mot, LineFromPosition(e.Position));
            if (s != null && st != S_STRUCTURE && st != S_CONTROLE && !string.IsNullOrEmpty(s.Detail)) { CallTipShow(debut, s.Detail); return; }

            string aide = AideCourte(mot);
            if (aide != null) { CallTipShow(debut, aide); return; }
            var f = AlgoCraft.Core.Semantique.FonctionsIntegrees.Trouver(Normaliser(mot));
            if (f != null) CallTipShow(debut, Anglais ? f.DescriptionEn : f.Description);
        }
    }
}
