using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Lexique;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Éditeur de pseudo-code AlgoCraft, construit sur Scintilla (Scintilla5.NET).
    /// Remplace la RichTextBox « rtbCode » et le panneau de numéros « pnlNbLignes » :
    /// - coloration syntaxique incrémentale (mots-clés FR/EN, types, fonctions, chaînes, nombres, commentaires) ;
    /// - numéros de ligne, ligne courante surlignée, guides d'indentation, repli des blocs (Si, Pour, Fonction…) ;
    /// - indentation automatique (après Alors, Faire, Repeter… et désindentation de FinSi, Sinon, FinPour…) ;
    /// - erreurs soulignées en vague à la ligne et à la colonne exactes, avec marque dans la marge et message sous la ligne ;
    /// - autocomplétion (recherche approchée, mots-clés, fonctions intégrées, variables et routines du programme,
    ///   modèles de code à champs ; voir EditeurCode.Autocompletion.cs et ListeAutocompletion.cs) ;
    /// - aide au survol des mots-clés, appariement des parenthèses, zoom Ctrl+molette.
    /// Toute l'utilisation de l'API Scintilla est regroupée ici : un écart de version ne touche que ce fichier.
    /// </summary>
    [ToolboxItem(true)]
    public partial class EditeurCode : Scintilla, IControleTheme
    {
        // ── Styles (indices Scintilla) ─────────────────────────────────────
        private const int S_DEFAUT = 0, S_COMMENTAIRE = 1, S_COMMENTAIRE_BLOC = 2, S_CHAINE = 3, S_NOMBRE = 4,
                          S_STRUCTURE = 5, S_CONTROLE = 6, S_TYPE = 7, S_FONCTION = 8, S_LOGIQUE = 9,
                          S_OPERATEUR = 10, S_IDENTIFIANT = 11, S_ROUTINE = 12,
                          S_ANNOT_ERREUR = 40, S_ANNOT_AVERT = 41;

        // ── Indicateurs, marqueurs et marges ───────────────────────────────
        public const int IndicateurErreur = 8, IndicateurAvertissement = 9, IndicateurRecherche = 10, IndicateurOccurrence = 11;

        /// <summary>
        /// Indicateur réservé à la minimap (zone visible). Les valeurs d'indicateur appartiennent au DOCUMENT Scintilla,
        /// partagé par l'éditeur et la minimap : la minimap doit donc utiliser un numéro que l'éditeur n'emploie pas
        /// (sinon sa zone visible apparaissait soulignée comme une erreur dans l'éditeur), et l'éditeur le masque.
        /// </summary>
        public const int IndicateurMinimap = 13;
        private const int MARQUEUR_ERREUR = 1, MARQUEUR_AVERT = 2, MARQUEUR_EXECUTION = 3, MARQUEUR_FOND_EXECUTION = 4;
        private const int MARGE_NUMEROS = 0, MARGE_SYMBOLES = 1, MARGE_REPLI = 2;

        // ── Vocabulaire (formes normalisées : minuscules, sans accents ni apostrophes) ─
        private static readonly HashSet<string> MotsStructure = new HashSet<string>
        {
            "algorithme", "algorithm", "variables", "variable", "constantes", "constante", "const", "debut", "fin", "begin", "end",
            "structure", "finstructure", "struct", "endstruct", "fintype", "fonction", "function", "procedure",
            "debutfonction", "finfonction", "debutprocedure", "finprocedure", "beginfunction", "endfunction",
            "beginprocedure", "endprocedure", "var", "ref", "es", "importer", "import", "inclure", "include"
        };
        private static readonly HashSet<string> MotsControle = new HashSet<string>
        {
            "si", "alors", "sinon", "sinonsi", "finsi", "if", "then", "else", "elseif", "endif",
            "pour", "finpour", "for", "endfor", "tantque", "tant", "fintantque", "while", "endwhile",
            "repeter", "repeat", "jusqua", "until", "faire", "do",
            "retourne", "retourner", "renvoyer", "retour", "return",
            "chaque", "each", "fois", "times", "finrepeter", "endrepeat", "sortir", "break", "continuer", "continue"
        };
        /// <summary>Mots qui ne sont des mots-clés que dans une ligne Pour / Tant que / Jusqu'à (sinon : noms de variables possibles).</summary>
        private static readonly HashSet<string> MotsBoucleContextuels = new HashSet<string>
        {
            "allant", "de", "a", "jusqua", "pas", "to", "from", "step", "que", "ce", "downto", "dans", "in"
        };
        private static readonly HashSet<string> MotsType = new HashSet<string>
        {
            "entier", "reel", "chaine", "booleen", "caractere", "texte", "logique", "tableau",
            "integer", "int", "real", "float", "double", "string", "boolean", "bool", "char", "array", "of",
            "liste", "pile", "file", "list", "stack", "queue"   // version 5 : types à taille variable
        };
        private static readonly HashSet<string> MotsLogique = new HashSet<string>
        {
            "et", "ou", "non", "div", "mod", "vrai", "faux", "and", "or", "not", "true", "false", "xor"
        };
        private static readonly HashSet<string> MotsEntreesSorties = new HashSet<string>
        {
            "ecrire", "lire", "afficher", "saisir", "print", "read", "write", "input", "output"
        };
        private static readonly HashSet<string> FonctionsIntegrees =
            new HashSet<string>(AlgoCraft.Core.Semantique.FonctionsIntegrees.Toutes.SelectMany(f => f.Alias));

        // Ouvertures / fermetures de blocs (indentation automatique et repli)
        private static readonly HashSet<string> Ouvrants = new HashSet<string>
        {
            "si", "if", "pour", "for", "tantque", "tant", "while", "repeter", "repeat",
            "fonction", "function", "procedure", "structure", "struct", "type", "debut", "begin"
        };
        private static readonly HashSet<string> Fermants = new HashSet<string>
        {
            "finsi", "endif", "finpour", "endfor", "fintantque", "endwhile", "jusqua", "until", "finrepeter", "endrepeat",
            "finfonction", "endfunction", "finprocedure", "endprocedure", "finstructure", "endstruct", "fintype", "fin", "end"
        };
        private static readonly HashSet<string> Intermediaires = new HashSet<string> { "sinon", "sinonsi", "else", "elseif" };

        /// <summary>Aide affichée au survol d'un mot-clé (reprend le dictionnaire d'aide contextuelle de la version 2).</summary>
        public static readonly Dictionary<string, string> AideContextuelle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Algorithme"] = "Algorithme <nom>\nDéclare le début de l'algorithme et lui donne son nom.",
            ["Variables"] = "Variables\nBloc de déclaration des variables.\nSyntaxe : <nom> : <type>",
            ["Debut"] = "Debut\nMarque le début du corps exécutable de l'algorithme.",
            ["Fin"] = "Fin\nMarque la fin du corps de l'algorithme.",
            ["Si"] = "Si <condition> Alors\n  ...\nSinon\n  ...\nFinSi\n\nStructure conditionnelle. Sinon est facultatif.",
            ["Alors"] = "Mot-clé de la structure Si ... Alors ... FinSi.",
            ["Sinon"] = "Branche alternative de la structure Si ... Alors ... Sinon ... FinSi.",
            ["FinSi"] = "Ferme la structure conditionnelle Si ... Alors ... FinSi.",
            ["TantQue"] = "TantQue <condition> Faire\n  ...\nFinTantQue\n\nBoucle tant que la condition est vraie (peut ne pas s'exécuter).",
            ["Faire"] = "Mot-clé des boucles TantQue et Pour.",
            ["FinTantQue"] = "Ferme la boucle TantQue.",
            ["Pour"] = "Pour <var> allant de <début> à <fin> [Pas <pas>] Faire\n  ...\nFinPour\n\nBoucle à nombre d'itérations connu.",
            ["FinPour"] = "Ferme la boucle Pour.",
            ["Repeter"] = "Repeter\n  ...\nJusqua <condition>\n\nBoucle répétée jusqu'à ce que la condition soit vraie (s'exécute au moins une fois).",
            ["Jusqua"] = "Mot-clé final de la boucle Repeter ... Jusqua <condition>.",
            ["Chaque"] = "Pour Chaque <element> Dans <tableau ou texte> Faire\n  ...\nFinPour\n\nParcourt toutes les cases d'un tableau (ou toutes les lettres d'un texte), de la première à la dernière.\nEx : Pour Chaque note Dans notes Faire",
            ["Dans"] = "Mot-clé de la boucle Pour Chaque <element> Dans <tableau> Faire.",
            ["Fois"] = "Repeter <n> Fois\n  ...\nFinRepeter\n\nRépète le bloc exactement n fois (aucune fois si n ≤ 0).",
            ["FinRepeter"] = "Ferme la boucle Repeter <n> Fois.",
            ["Sortir"] = "Sortir\nQuitte immédiatement la boucle en cours (Pour, Pour Chaque, TantQue, Répéter).\nSouvent utilisé dans un Si : Si trouve Alors Sortir FinSi",
            ["Continuer"] = "Continuer\nPasse directement au tour suivant de la boucle en cours, sans exécuter la fin du bloc.",
            ["Ecrire"] = "Ecrire(<valeur>, ...)\nAffiche des valeurs puis passe à la ligne.",
            ["Lire"] = "Lire(<variable>)\nLit une valeur saisie par l'utilisateur et la stocke dans la variable.",
            ["Fonction"] = "Fonction <nom>(<param> : <type>) : <typeRetour>\n  ...\n  Retourne <valeur>\nFinFonction\n\nDéclare une fonction qui renvoie une valeur.",
            ["Procedure"] = "Procedure <nom>(<param> : <type>)\n  ...\nFinProcedure\n\nDéclare une procédure. Un paramètre qu'elle modifie est modifié chez l'appelant.",
            ["Retourne"] = "Retourne <expression>\nRenvoie une valeur depuis une fonction.",
            ["entier"] = "Type entier — nombres entiers relatifs (ex : -3, 0, 42).",
            ["reel"] = "Type reel — nombres décimaux (ex : 3.14, -2.7).",
            ["chaine"] = "Type chaine — texte entre guillemets (ex : \"Bonjour\").",
            ["booleen"] = "Type booleen — valeur logique : Vrai ou Faux.",
            ["tableau"] = "tableau[<n>] de <type>\nTableau de n cases, indices de 0 à n-1.",
            ["Vrai"] = "Constante booléenne — vrai.",
            ["Faux"] = "Constante booléenne — faux.",
            ["et"] = "Opérateur logique ET (les deux conditions doivent être vraies).",
            ["ou"] = "Opérateur logique OU (au moins une condition doit être vraie).",
            ["non"] = "Opérateur logique NON (négation d'une condition).",
            ["mod"] = "Opérateur modulo — reste de la division entière.\nEx : 10 mod 3 = 1",
            ["div"] = "Opérateur division entière.\nEx : 10 div 3 = 3",
        };

        /// <summary>Aide au survol en anglais (mêmes clés : les mots-clés anglais sont ramenés à leur forme française).</summary>
        public static readonly Dictionary<string, string> AideContextuelleEn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Algorithme"] = "Algorithm <name>\nStarts the algorithm and gives it a name.",
            ["Variables"] = "Variables\nVariable declaration block.\nSyntax: <name> : <type>",
            ["Debut"] = "Begin\nMarks the start of the executable body of the algorithm.",
            ["Fin"] = "End\nMarks the end of the body of the algorithm.",
            ["Si"] = "If <condition> Then\n  ...\nElse\n  ...\nEndIf\n\nConditional structure. Else is optional.",
            ["Alors"] = "Keyword of the If ... Then ... EndIf structure.",
            ["Sinon"] = "Alternative branch of the If ... Then ... Else ... EndIf structure.",
            ["FinSi"] = "Closes the If ... Then ... EndIf structure.",
            ["TantQue"] = "While <condition> Do\n  ...\nEndWhile\n\nLoops as long as the condition is true (may run zero times).",
            ["Faire"] = "Keyword of the While and For loops.",
            ["FinTantQue"] = "Closes the While loop.",
            ["Pour"] = "For <var> from <start> to <end> [Step <step>] Do\n  ...\nEndFor\n\nLoop with a known number of rounds.",
            ["FinPour"] = "Closes the For loop.",
            ["Repeter"] = "Repeat\n  ...\nUntil <condition>\n\nLoop repeated until the condition is true (runs at least once).",
            ["Jusqua"] = "Final keyword of the Repeat ... Until <condition> loop.",
            ["Chaque"] = "For Each <item> In <array or text> Do\n  ...\nEndFor\n\nGoes through every cell of an array (or every letter of a text), from the first to the last.\nE.g.: For Each mark In marks Do",
            ["Dans"] = "Keyword of the For Each <item> In <array> Do loop.",
            ["Fois"] = "Repeat <n> Times\n  ...\nEndRepeat\n\nRepeats the block exactly n times (zero times if n ≤ 0).",
            ["FinRepeter"] = "Closes the Repeat <n> Times loop.",
            ["Sortir"] = "Break\nLeaves the current loop immediately (For, For Each, While, Repeat).\nOften used in an If: If found Then Break EndIf",
            ["Continuer"] = "Continue\nGoes straight to the next round of the current loop, skipping the end of the block.",
            ["Ecrire"] = "Print(<value>, ...)\nDisplays values, then goes to a new line.",
            ["Lire"] = "Read(<variable>)\nReads a value typed by the user and stores it in the variable.",
            ["Fonction"] = "Function <name>(<param> : <type>) : <returnType>\n  ...\n  Return <value>\nEndFunction\n\nDeclares a function that returns a value.",
            ["Procedure"] = "Procedure <name>(<param> : <type>)\n  ...\nEndProcedure\n\nDeclares a procedure. A parameter it changes is changed for the caller too.",
            ["Retourne"] = "Return <expression>\nReturns a value from a function.",
            ["entier"] = "integer type — whole numbers (e.g. -3, 0, 42).",
            ["reel"] = "real type — decimal numbers (e.g. 3.14, -2.7).",
            ["chaine"] = "string type — text in quotes (e.g. \"Hello\").",
            ["booleen"] = "boolean type — logical value: True or False.",
            ["tableau"] = "array[<n>] of <type>\nArray of n cells, indices from 0 to n-1.",
            ["Vrai"] = "Boolean constant — true.",
            ["Faux"] = "Boolean constant — false.",
            ["et"] = "Logical operator AND (both conditions must be true).",
            ["ou"] = "Logical operator OR (at least one condition must be true).",
            ["non"] = "Logical operator NOT (negates a condition).",
            ["mod"] = "Modulo operator — remainder of the integer division.\nE.g.: 10 mod 3 = 1",
            ["div"] = "Integer division operator.\nE.g.: 10 div 3 = 3",
        };

        // ── État ───────────────────────────────────────────────────────────
        private Theme _theme = Theme.Clair;
        private readonly List<Diagnostic> _diagnostics = new List<Diagnostic>();
        private HashSet<string> _nomsRoutines = new HashSet<string>();
        private int _ligneAutoDesindentee = -1, _indentAvantDesindentation;
        private int _derniereLargeurMarge;

        /// <summary>Mots-clés proposés à l'autocomplétion en anglais plutôt qu'en français.</summary>
        [DefaultValue(false)]
        public bool Anglais { get; set; }

        /// <summary>Afficher le message d'erreur sous la ligne concernée.</summary>
        [DefaultValue(true)]
        public bool AnnotationsErreurs { get; set; } = true;


        /// <summary>Nom de la police à chasse fixe effectivement utilisée.</summary>
        public static string PoliceCode { get; } = ChoisirPolice();

        /// <summary>Rendu DirectWrite (réglé au démarrage d'après les préférences ; faux en bureau à distance et en mode sans échec).</summary>
        public static bool RenduAccelere { get; set; }

        /// <summary>Change le moteur de rendu à chaud (Affichage › Compatibilité d'affichage).</summary>
        public void ChangerRendu(bool accelere)
        {
            var t = accelere ? Technology.DirectWrite : Technology.Default;
            if (Technology != t) { Technology = t; Invalidate(); }
        }

        public EditeurCode()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            Configurer();
        }

        private static string ChoisirPolice()
        {
            try
            {
                using var polices = new InstalledFontCollection();
                var noms = new HashSet<string>(polices.Families.Select(f => f.Name));
                foreach (var p in new[] { "Cascadia Mono", "Cascadia Code", "JetBrains Mono", "Consolas" })
                    if (noms.Contains(p)) return p;
            }
            catch (Exception ex) { Journal.Avertir("Police de l'éditeur", ex); }
            return "Consolas";
        }

        private void Configurer()
        {
            BorderStyle = ScintillaNET.BorderStyle.None;
            // GDI par défaut (fiable partout) ; DirectWrite seulement si l'utilisateur l'a choisi (Affichage › Compatibilité)
            Technology = RenduAccelere ? Technology.DirectWrite : Technology.Default;
            FontQuality = FontQuality.LcdOptimized;
            WrapMode = WrapMode.None;
            EolMode = Eol.CrLf;
            PasteConvertEndings = true;
            IndentWidth = 4;
            TabWidth = 4;
            UseTabs = false;
            TabIndents = true;
            BackspaceUnindents = true;
            IndentationGuides = IndentView.LookBoth;
            // Ligne courante : affichée dès que CaretLineBackColor est définie (AppliquerTheme)
            CaretWidth = 2;
            MultipleSelection = true;
            AdditionalSelectionTyping = true;
            ScrollWidthTracking = true;
            ScrollWidth = 1;
            ExtraAscent = 1;
            ExtraDescent = 1;
            MouseDwellTime = 500;

            // Lexer « conteneur » : la coloration est calculée ici (événement StyleNeeded)
            LexerName = null;
            StyleNeeded += SurStyleNecessaire;

            // Marges : numéros | symboles d'erreur | repli
            Margins[MARGE_NUMEROS].Type = MarginType.Number;
            Margins[MARGE_NUMEROS].Mask = 0;
            Margins[MARGE_SYMBOLES].Type = MarginType.Symbol;
            Margins[MARGE_SYMBOLES].Width = 16;
            Margins[MARGE_SYMBOLES].Mask = (1u << MARQUEUR_ERREUR) | (1u << MARQUEUR_AVERT) | (1u << MARQUEUR_EXECUTION);
            Margins[MARGE_SYMBOLES].Sensitive = true;
            Margins[MARGE_REPLI].Type = MarginType.Symbol;
            Margins[MARGE_REPLI].Mask = Marker.MaskFolders;
            Margins[MARGE_REPLI].Sensitive = true;
            Margins[MARGE_REPLI].Width = 14;
            for (int m = 3; m < Margins.Count; m++) Margins[m].Width = 0;

            Markers[MARQUEUR_ERREUR].Symbol = MarkerSymbol.Circle;
            Markers[MARQUEUR_AVERT].Symbol = MarkerSymbol.Circle;
            Markers[MARQUEUR_EXECUTION].Symbol = MarkerSymbol.ShortArrow;
            Markers[MARQUEUR_FOND_EXECUTION].Symbol = MarkerSymbol.Background;

            Markers[Marker.Folder].Symbol = MarkerSymbol.BoxPlus;
            Markers[Marker.FolderOpen].Symbol = MarkerSymbol.BoxMinus;
            Markers[Marker.FolderEnd].Symbol = MarkerSymbol.BoxPlusConnected;
            Markers[Marker.FolderMidTail].Symbol = MarkerSymbol.TCorner;
            Markers[Marker.FolderOpenMid].Symbol = MarkerSymbol.BoxMinusConnected;
            Markers[Marker.FolderSub].Symbol = MarkerSymbol.VLine;
            Markers[Marker.FolderTail].Symbol = MarkerSymbol.LCorner;
            AutomaticFold = AutomaticFold.Show | AutomaticFold.Click | AutomaticFold.Change;
            SetFoldFlags(FoldFlags.LineAfterContracted);

            // Indicateurs
            Indicators[IndicateurErreur].Style = IndicatorStyle.Squiggle;
            Indicators[IndicateurErreur].Under = true;
            Indicators[IndicateurAvertissement].Style = IndicatorStyle.Squiggle;
            Indicators[IndicateurAvertissement].Under = true;
            Indicators[IndicateurRecherche].Style = IndicatorStyle.RoundBox;
            Indicators[IndicateurRecherche].Under = true;
            Indicators[IndicateurRecherche].Alpha = 90;
            Indicators[IndicateurRecherche].OutlineAlpha = 160;
            Indicators[IndicateurOccurrence].Style = IndicatorStyle.RoundBox;
            Indicators[IndicateurOccurrence].Under = true;
            Indicators[IndicateurOccurrence].Alpha = 45;
            Indicators[IndicateurOccurrence].OutlineAlpha = 90;
            // La zone visible de la minimap est remplie dans le document partagé : jamais dessinée dans l'éditeur
            Indicators[IndicateurMinimap].Style = IndicatorStyle.Hidden;

            AnnotationVisible = Annotation.Boxed;

            ConfigurerAutocompletion();
            ConfigurerOutils();

            CharAdded += SurCaractereAjoute;
            UpdateUI += SurMiseAJourUI;
            DwellStart += SurSurvolDebut;
            DwellEnd += (s, e) => CallTipCancel();
            TextChanged += (s, e) => AjusterMargeNumeros();
            ZoomChanged += (s, e) => AjusterMargeNumeros(force: true);
            MarginClick += SurClicMarge;

            // Raccourcis : Ctrl+D dupliquer la ligne, Ctrl+Maj+K supprimer la ligne, Ctrl+/ commenter
            ClearCmdKey(Keys.Control | Keys.D);
            ClearCmdKey(Keys.Control | Keys.OemQuestion);

            AppliquerTheme(ThemeManager.Courant);
        }

        // ══════════════════════════════════════════════════════════════════
        // Thème et police
        // ══════════════════════════════════════════════════════════════════

        private float _taillePolice = 11f;

        /// <summary>Taille de la police en points (le zoom Ctrl+molette s'y ajoute).</summary>
        [DefaultValue(11f)]
        public float TaillePolice
        {
            get => _taillePolice;
            set { _taillePolice = Math.Max(6f, Math.Min(40f, value)); AppliquerTheme(_theme); }
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t ?? Theme.Clair;
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            var d = Styles[Style.Default];
            d.Font = PoliceCode;
            d.SizeF = _taillePolice;
            d.BackColor = t.EditeurFond;
            d.ForeColor = t.EditeurTexte;
            StyleClearAll();

            void S(int index, Color couleur, bool gras = false, bool italique = false)
            {
                Styles[index].ForeColor = couleur;
                Styles[index].BackColor = t.EditeurFond;
                Styles[index].Bold = gras;
                Styles[index].Italic = italique;
            }
            S(S_DEFAUT, t.EditeurTexte);
            S(S_IDENTIFIANT, t.EditeurTexte);
            S(S_COMMENTAIRE, t.SyntaxeCommentaire, italique: true);
            S(S_COMMENTAIRE_BLOC, t.SyntaxeCommentaire, italique: true);
            S(S_CHAINE, t.SyntaxeChaine);
            S(S_NOMBRE, t.SyntaxeNombre);
            S(S_STRUCTURE, t.SyntaxeStructure, gras: true);
            S(S_CONTROLE, t.SyntaxeControle, gras: true);
            S(S_TYPE, t.SyntaxeType);
            S(S_FONCTION, t.SyntaxeFonction);
            S(S_ROUTINE, t.SyntaxeFonction, italique: false);
            S(S_LOGIQUE, t.SyntaxeLogique, gras: true);
            S(S_OPERATEUR, t.SyntaxeOperateur);

            Styles[Style.LineNumber].BackColor = t.MargeFond;
            Styles[Style.LineNumber].ForeColor = t.MargeTexte;
            Styles[Style.LineNumber].Font = PoliceCode;
            Styles[Style.LineNumber].SizeF = Math.Max(7f, _taillePolice - 1.5f);
            Styles[Style.IndentGuide].ForeColor = t.GuideIndentation;
            Styles[Style.IndentGuide].BackColor = t.EditeurFond;
            Styles[Style.BraceLight].ForeColor = t.Accent;
            Styles[Style.BraceLight].BackColor = t.FondSelection;
            Styles[Style.BraceLight].Bold = true;
            Styles[Style.BraceBad].ForeColor = t.Erreur;
            Styles[Style.BraceBad].Bold = true;
            Styles[Style.CallTip].Font = "Segoe UI";
            Styles[Style.CallTip].SizeF = 9.5f;
            Styles[Style.CallTip].ForeColor = t.Texte;
            Styles[Style.CallTip].BackColor = t.FondBarre;

            Styles[S_ANNOT_ERREUR].Font = "Segoe UI";
            Styles[S_ANNOT_ERREUR].SizeF = Math.Max(8f, _taillePolice - 2f);
            Styles[S_ANNOT_ERREUR].ForeColor = t.Erreur;
            Styles[S_ANNOT_ERREUR].BackColor = t.FondAnnotationErreur;
            Styles[S_ANNOT_AVERT].Font = "Segoe UI";
            Styles[S_ANNOT_AVERT].SizeF = Math.Max(8f, _taillePolice - 2f);
            Styles[S_ANNOT_AVERT].ForeColor = t.Avertissement;
            Styles[S_ANNOT_AVERT].BackColor = t.FondAnnotationAvertissement;

            CaretForeColor = t.EditeurCurseur;
            CaretLineBackColor = t.EditeurLigneCourante;
            SelectionBackColor = t.EditeurSelection;   // le texte sélectionné garde sa coloration
            SelectionAdditionalBackColor = t.EditeurSelection;

            Margins[MARGE_SYMBOLES].BackColor = t.MargeFond;
            Margins[MARGE_REPLI].BackColor = t.MargeFond;
            SetFoldMarginColor(true, t.MargeFond);
            SetFoldMarginHighlightColor(true, t.MargeFond);
            for (int i = 25; i <= 31; i++)
            {
                Markers[i].SetForeColor(t.MargeFond);
                Markers[i].SetBackColor(t.MargeTexte);
            }
            Markers[MARQUEUR_ERREUR].SetBackColor(t.Erreur);
            Markers[MARQUEUR_ERREUR].SetForeColor(t.Erreur);
            Markers[MARQUEUR_AVERT].SetBackColor(t.Avertissement);
            Markers[MARQUEUR_AVERT].SetForeColor(t.Avertissement);
            Markers[MARQUEUR_EXECUTION].SetBackColor(t.Succes);
            Markers[MARQUEUR_EXECUTION].SetForeColor(t.Succes);
            Markers[MARQUEUR_FOND_EXECUTION].SetBackColor(t.FondSelection);

            Indicators[IndicateurErreur].ForeColor = t.Erreur;
            Indicators[IndicateurAvertissement].ForeColor = t.Avertissement;
            Indicators[IndicateurRecherche].ForeColor = t.Avertissement;
            Indicators[IndicateurOccurrence].ForeColor = t.TexteSecondaire;

            AutocompleteListBackColor = t.FondBarre;
            AutocompleteListTextColor = t.Texte;
            AutocompleteListSelectedBackColor = t.Accent;
            AutocompleteListSelectedTextColor = t.TexteSurAccent;

            EnregistrerIconesAutocompletion(t);
            AppliquerThemeOutils(t);
            AjusterMargeNumeros(force: true);
            Colorize(0, TextLength);
        }

        private void AjusterMargeNumeros(bool force = false)
        {
            int chiffres = Math.Max(3, Lines.Count.ToString().Length);
            if (!force && chiffres == _derniereLargeurMarge) return;
            _derniereLargeurMarge = chiffres;
            Margins[MARGE_NUMEROS].Width = TextWidth(Style.LineNumber, new string('9', chiffres + 1)) + 6;
        }

        // ══════════════════════════════════════════════════════════════════
        // Coloration syntaxique (lexer conteneur)
        // ══════════════════════════════════════════════════════════════════

        private void SurStyleNecessaire(object sender, StyleNeededEventArgs e)
        {
            try
            {
                int ligneDebut = LineFromPosition(GetEndStyled());
                int debut = Lines[ligneDebut].Position;
                int fin = e.Position;
                if (fin <= debut) { fin = Math.Min(TextLength, Lines[ligneDebut].EndPosition); }

                // Sommes-nous à l'intérieur d'un commentaire /* … */ commencé plus haut ?
                bool dansBloc = debut > 0 && GetStyleAt(debut - 1) == S_COMMENTAIRE_BLOC
                                && !GetTextRange(Math.Max(0, debut - 3), Math.Min(3, debut)).TrimEnd('\r', '\n').EndsWith("*/");

                Colorer(debut, fin, dansBloc);
                CalculerReplis(ligneDebut, LineFromPosition(fin));
            }
            catch (Exception ex)
            {
                Journal.Avertir("Coloration syntaxique", ex);
            }
        }

        private void Colorer(int debut, int fin, bool dansBloc)
        {
            string texte = GetTextRange(debut, fin - debut);
            StartStyling(debut);
            int i = 0, n = texte.Length;
            string premierMot = null;   // premier mot de la ligne (pour les mots de boucle contextuels)

            void Poser(int longueur, int style) { if (longueur > 0) SetStyling(longueur, style); }

            while (i < n)
            {
                char c = texte[i];
                if (dansBloc)
                {
                    int f = texte.IndexOf("*/", i, StringComparison.Ordinal);
                    int lg = f < 0 ? n - i : f + 2 - i;
                    Poser(lg, S_COMMENTAIRE_BLOC);
                    i += lg;
                    dansBloc = f < 0;
                    continue;
                }
                if (c == '\n' || c == '\r') { Poser(1, S_DEFAUT); i++; premierMot = null; continue; }
                if (char.IsWhiteSpace(c)) { int j = i; while (j < n && char.IsWhiteSpace(texte[j]) && texte[j] != '\n' && texte[j] != '\r') j++; Poser(j - i, S_DEFAUT); i = j; continue; }

                // Commentaires
                if ((c == '/' && i + 1 < n && texte[i + 1] == '/') || c == '#')
                {
                    int j = i; while (j < n && texte[j] != '\n' && texte[j] != '\r') j++;
                    Poser(j - i, S_COMMENTAIRE); i = j; continue;
                }
                if (c == '/' && i + 1 < n && texte[i + 1] == '*') { dansBloc = true; continue; }

                // Chaînes "…" (le guillemet doublé "" et \" restent dans la chaîne)
                if (c == '"' || c == '“' || c == '«')
                {
                    int j = i + 1;
                    while (j < n && texte[j] != '\n' && texte[j] != '\r')
                    {
                        if (texte[j] == '\\' && j + 1 < n && texte[j + 1] == '"') { j += 2; continue; }
                        if (texte[j] == '"' && j + 1 < n && texte[j + 1] == '"') { j += 2; continue; }
                        if (texte[j] == '"' || texte[j] == '”' || texte[j] == '»') { j++; break; }
                        j++;
                    }
                    Poser(j - i, S_CHAINE); i = j; continue;
                }

                // Nombres
                if (char.IsDigit(c))
                {
                    int j = i; while (j < n && (char.IsDigit(texte[j]) || (texte[j] == '.' && j + 1 < n && char.IsDigit(texte[j + 1])))) j++;
                    Poser(j - i, S_NOMBRE); i = j; continue;
                }

                // Mots
                if (char.IsLetter(c) || c == '_')
                {
                    int j = i;
                    while (j < n && (char.IsLetterOrDigit(texte[j]) || texte[j] == '_' ||
                           ((texte[j] == '\'' || texte[j] == '’') && j + 1 < n && char.IsLetter(texte[j + 1]) && EstPrefixeApostrophe(texte, i, j))))
                        j++;
                    string mot = Normaliser(texte.Substring(i, j - i));
                    int k = j; while (k < n && (texte[k] == ' ' || texte[k] == '\t')) k++;
                    bool suiviAffectation = k < n && (texte[k] == '<' && k + 1 < n && texte[k + 1] == '-' || texte[k] == '←' || texte[k] == '[' ||
                                                      (texte[k] == ':' && k + 1 < n && texte[k + 1] == '='));
                    premierMot ??= mot;
                    Poser(j - i, Classer(mot, premierMot, suiviAffectation, k < n && texte[k] == '('));
                    i = j; continue;
                }

                // Opérateurs et ponctuation
                Poser(1, S_OPERATEUR);
                i++;
            }
        }

        private static bool EstPrefixeApostrophe(string texte, int debutMot, int positionApostrophe)
        {
            string avant = Normaliser(texte.Substring(debutMot, positionApostrophe - debutMot));
            return avant == "jusqu" || avant == "d" || avant == "l" || avant == "qu";
        }

        /// <summary>Forme normalisée d'un mot : minuscules, sans accents, sans apostrophe (« Jusqu'à » → « jusqua »).</summary>
        public static string Normaliser(string mot) => AnalyseurLexical.Normaliser(mot).Replace("'", "").Replace("’", "");

        private int Classer(string mot, string premierMot, bool suiviAffectation, bool suiviParenthese)
        {
            if (MotsLogique.Contains(mot)) return S_LOGIQUE;
            // « debut <- 0 », « fin <- 10 », « t[3] » : nom de variable, pas un mot-clé
            if (suiviAffectation) return S_IDENTIFIANT;
            if (MotsStructure.Contains(mot)) return S_STRUCTURE;
            if (MotsControle.Contains(mot)) return S_CONTROLE;
            if (MotsBoucleContextuels.Contains(mot) &&
                (premierMot == "pour" || premierMot == "for" || premierMot == "tant" || premierMot == "jusqua" || premierMot == "until"))
                return S_CONTROLE;
            if (mot == "que" && premierMot == "tant") return S_CONTROLE;
            if (MotsType.Contains(mot)) return S_TYPE;
            if (MotsEntreesSorties.Contains(mot)) return S_FONCTION;
            if (FonctionsIntegrees.Contains(mot) && suiviParenthese) return S_FONCTION;
            if (suiviParenthese && _nomsRoutines.Contains(mot)) return S_ROUTINE;
            return S_IDENTIFIANT;
        }

        // ── Repli des blocs ──────────────────────────────────────────────

        /// <summary>Aligne : DebutFonction / DebutProcedure, alignés sur l'en-tête de la routine sans ouvrir de bloc.</summary>
        private enum GenreLigne { Neutre, Ouvrant, Fermant, Intermediaire, Aligne }

        private static readonly HashSet<string> MotsAlignes = new HashSet<string> { "debutfonction", "debutprocedure", "beginfunction", "beginprocedure" };

        /// <summary>
        /// Comme <see cref="Analyser(string)"/>, mais « Debut » à l'intérieur d'une fonction ou d'une procédure
        /// (niveau &gt; 0) n'ouvre pas de nouveau bloc : « Fonction … Debut … FinFonction » ne forme qu'un bloc.
        /// </summary>
        private static GenreLigne Analyser(string ligne, int niveau)
        {
            var g = Analyser(ligne);
            if (g == GenreLigne.Ouvrant && niveau > 0)
            {
                string mot = PremierMot(ligne);
                if (mot == "debut" || mot == "begin") return GenreLigne.Neutre;
            }
            return g;
        }

        internal static string PremierMot(string ligne)
        {
            string t = ligne.TrimStart();
            int j = 0;
            while (j < t.Length && char.IsLetter(t[j])) j++;
            return Normaliser(t.Substring(0, j));
        }

        private static GenreLigne Analyser(string ligne)
        {
            string t = ligne.TrimStart();
            if (t.Length == 0 || t.StartsWith("//") || t.StartsWith("#")) return GenreLigne.Neutre;
            int j = 0;
            while (j < t.Length && (char.IsLetter(t[j]) || t[j] == '\'' || t[j] == '’' || t[j] == '_')) j++;
            if (j == 0) return GenreLigne.Neutre;
            string mot = Normaliser(t.Substring(0, j));
            string reste = t.Substring(j).TrimStart();
            if (reste.StartsWith("<-") || reste.StartsWith("←") || reste.StartsWith(":=") || reste.StartsWith("[") ||
                reste.StartsWith("=") || reste.StartsWith(":") && !reste.StartsWith(":="))
                return GenreLigne.Neutre;   // affectation ou déclaration d'une variable nommée « debut », « fin »…

            // Fermants en plusieurs mots : « Fin Si », « End If », « Fin Tant Que »
            if (mot == "fin" || mot == "end")
            {
                return GenreLigne.Fermant;
            }
            if (Fermants.Contains(mot)) return GenreLigne.Fermant;
            if (Intermediaires.Contains(mot)) return GenreLigne.Intermediaire;
            if (MotsAlignes.Contains(mot)) return GenreLigne.Aligne;
            if (mot == "tant" && Normaliser(reste).StartsWith("que")) return GenreLigne.Ouvrant;
            if (Ouvrants.Contains(mot) && mot != "tant") return GenreLigne.Ouvrant;
            return GenreLigne.Neutre;
        }

        private void CalculerReplis(int premiere, int derniere)
        {
            int niveau = premiere > 0 ? NiveauSuivant(premiere - 1) : 0;
            for (int l = premiere; l <= derniere && l < Lines.Count; l++)
            {
                var genre = Analyser(Lines[l].Text, niveau);
                int niveauLigne = niveau, drapeaux = 0;
                switch (genre)
                {
                    case GenreLigne.Ouvrant: drapeaux = (int)FoldLevelFlags.Header; niveau++; break;
                    case GenreLigne.Fermant: niveau = Math.Max(0, niveau - 1); break;
                    case GenreLigne.Intermediaire: niveauLigne = Math.Max(0, niveau - 1); drapeaux = (int)FoldLevelFlags.Header; break;
                }
                int valeur = ((int)FoldLevelFlags.Base + niveauLigne) | drapeaux;
                DirectMessage(SciApi.SCI_SETFOLDLEVEL, new IntPtr(l), new IntPtr(valeur));
            }
            // Si le niveau de sortie a changé, les lignes suivantes doivent être recalculées
            if (derniere + 1 < Lines.Count)
            {
                int actuel = Lines[derniere + 1].FoldLevel - (int)FoldLevelFlags.Base;
                var genreSuiv = Analyser(Lines[derniere + 1].Text, niveau);
                int attendu = genreSuiv == GenreLigne.Intermediaire ? Math.Max(0, niveau - 1) : niveau;
                if (actuel != attendu) CalculerReplis(derniere + 1, Math.Min(Lines.Count - 1, derniere + 200));
            }
        }

        private int NiveauSuivant(int ligne)
        {
            int brut = DirectMessage(SciApi.SCI_GETFOLDLEVEL, new IntPtr(ligne)).ToInt32();
            int niveau = (brut & (int)FoldLevelFlags.NumberMask) - (int)FoldLevelFlags.Base;
            var genre = Analyser(Lines[ligne].Text, niveau);
            if (genre == GenreLigne.Ouvrant) return niveau + 1;
            if (genre == GenreLigne.Fermant) return Math.Max(0, niveau - 1);   // la ligne fermante appartient encore au bloc
            if (genre == GenreLigne.Intermediaire) return niveau + 1;
            return Math.Max(0, niveau);
        }

        private void SurClicMarge(object sender, MarginClickEventArgs e)
        {
            // Clic dans la marge des symboles (à gauche des numéros) : point d'arrêt, comme dans Visual Studio
            if (e.Margin == MARGE_SYMBOLES)
                BasculerPointArret(LineFromPosition(e.Position));
        }

        // ══════════════════════════════════════════════════════════════════
        // Indentation automatique
        // ══════════════════════════════════════════════════════════════════

        private void SurCaractereAjoute(object sender, CharAddedEventArgs e)
        {
            try
            {
                char c = (char)e.Char;
                int ligne = CurrentLine;

                if (c == '\n' || c == '\r')
                {
                    if (c == '\r' && EolMode == Eol.CrLf) return;   // on traite le \n qui suit
                    _ligneAutoDesindentee = -1;
                    if (ligne == 0) return;
                    int precedente = ligne - 1;
                    int indent = Lines[precedente].Indentation;
                    var genre = Analyser(Lines[precedente].Text);
                    if (genre == GenreLigne.Ouvrant || genre == GenreLigne.Intermediaire || genre == GenreLigne.Aligne)
                    {
                        // « Fonction … » suivie de DebutFonction : pas d'indentation supplémentaire avant DebutFonction
                        indent += IndentWidth;
                    }
                    Lines[ligne].Indentation = indent;
                    GotoPosition(Lines[ligne].IndentPosition);
                    return;
                }

                if (char.IsLetter(c)) DesindenterSiFermant(ligne);
                SurCaractereAutocompletion(c);
            }
            catch (Exception ex)
            {
                Journal.Avertir("Saisie dans l'éditeur", ex);
            }
        }

        /// <summary>Quand la ligne devient « FinSi », « Sinon », « FinPour »… elle est alignée sur l'ouverture du bloc.</summary>
        private void DesindenterSiFermant(int ligne)
        {
            var genre = Analyser(Lines[ligne].Text);
            bool fermant = genre == GenreLigne.Fermant || genre == GenreLigne.Intermediaire || genre == GenreLigne.Aligne;
            string mot = Lines[ligne].Text.Trim();

            if (fermant && _ligneAutoDesindentee != ligne)
            {
                int cible = IndentationOuverture(ligne);
                if (cible >= 0 && cible < Lines[ligne].Indentation)
                {
                    int decalage = CurrentPosition - Lines[ligne].IndentPosition;
                    _indentAvantDesindentation = Lines[ligne].Indentation;
                    _ligneAutoDesindentee = ligne;
                    Lines[ligne].Indentation = cible;
                    GotoPosition(Lines[ligne].IndentPosition + Math.Max(0, decalage));
                }
            }
            else if (!fermant && _ligneAutoDesindentee == ligne)
            {
                // « fin » devenu « finale » : c'était un nom de variable, on rétablit l'indentation
                int decalage = CurrentPosition - Lines[ligne].IndentPosition;
                Lines[ligne].Indentation = _indentAvantDesindentation;
                GotoPosition(Lines[ligne].IndentPosition + Math.Max(0, decalage));
                _ligneAutoDesindentee = -1;
            }
        }

        /// <summary>Indentation de la ligne qui ouvre le bloc fermé par <paramref name="ligne"/>, ou -1.</summary>
        private int IndentationOuverture(int ligne)
        {
            int profondeur = 0;
            for (int l = ligne - 1; l >= 0; l--)
            {
                var g = Analyser(Lines[l].Text);
                if (g == GenreLigne.Fermant) profondeur++;
                else if (g == GenreLigne.Ouvrant || g == GenreLigne.Intermediaire)
                {
                    if (profondeur == 0) return Lines[l].Indentation;
                    if (g == GenreLigne.Ouvrant) profondeur--;
                }
            }
            return -1;
        }

        private static readonly HashSet<string> EntetesDeclarations = new HashSet<string> { "variables", "variable", "constantes", "constante", "const", "var" };

        /// <summary>
        /// Réindente tout le document selon les blocs (menu Édition › Réindenter) ;
        /// les déclarations qui suivent « Variables » ou « Constantes » sont décalées d'un niveau.
        /// </summary>
        public void Reindenter()
        {
            BeginUndoAction();
            try
            {
                int niveau = 0;
                bool dansDeclarations = false;
                for (int l = 0; l < Lines.Count; l++)
                {
                    string texte = Lines[l].Text.Trim();
                    var g = Analyser(Lines[l].Text, niveau);
                    bool entete = texte.Length > 0 && EntetesDeclarations.Contains(Normaliser(texte));
                    if (g != GenreLigne.Neutre || entete) dansDeclarations = false;

                    if (g == GenreLigne.Fermant) niveau = Math.Max(0, niveau - 1);
                    int n = g == GenreLigne.Intermediaire || g == GenreLigne.Aligne ? Math.Max(0, niveau - 1) : niveau;
                    if (dansDeclarations) n++;
                    if (texte.Length > 0) Lines[l].Indentation = n * IndentWidth;
                    if (g == GenreLigne.Ouvrant) niveau++;
                    if (entete) dansDeclarations = true;
                }
            }
            finally { EndUndoAction(); }
        }

        // ══════════════════════════════════════════════════════════════════
        // Parenthèses et occurrences
        // ══════════════════════════════════════════════════════════════════

        private int _dernierePositionAccolade = -1;
        private string _motSurligne;

        private void SurMiseAJourUI(object sender, UpdateUIEventArgs e)
        {
            if ((e.Change & (UpdateChange.Selection | UpdateChange.Content)) == 0) return;
            int pos = CurrentPosition;
            if (pos != _dernierePositionAccolade)
            {
                _dernierePositionAccolade = pos;
                int p = -1;
                if (pos > 0 && EstAccolade(GetCharAt(pos - 1))) p = pos - 1;
                else if (pos < TextLength && EstAccolade(GetCharAt(pos))) p = pos;
                if (p >= 0)
                {
                    int q = BraceMatch(p);
                    if (q == Scintilla.InvalidPosition) BraceBadLight(p); else BraceHighlight(p, q);
                }
                else BraceHighlight(Scintilla.InvalidPosition, Scintilla.InvalidPosition);
            }
            SurlignerOccurrences();
        }

        private static bool EstAccolade(int c) => c == '(' || c == ')' || c == '[' || c == ']';

        /// <summary>Surligne discrètement les autres occurrences du mot sélectionné.</summary>
        private void SurlignerOccurrences()
        {
            string sel = SelectedText;
            string mot = sel.Length >= 2 && sel.Length <= 40 && sel.All(ch => char.IsLetterOrDigit(ch) || ch == '_') ? sel : null;
            if (mot == _motSurligne) return;
            _motSurligne = mot;
            IndicatorCurrent = IndicateurOccurrence;
            IndicatorClearRange(0, TextLength);
            if (mot == null) return;
            string texte = Text;
            int i = 0, compte = 0;
            while ((i = texte.IndexOf(mot, i, StringComparison.OrdinalIgnoreCase)) >= 0 && compte < 500)
            {
                bool bordG = i == 0 || !(char.IsLetterOrDigit(texte[i - 1]) || texte[i - 1] == '_');
                bool bordD = i + mot.Length >= texte.Length || !(char.IsLetterOrDigit(texte[i + mot.Length]) || texte[i + mot.Length] == '_');
                if (bordG && bordD) { IndicatorFillRange(i, mot.Length); compte++; }
                i += mot.Length;
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // Erreurs et avertissements
        // ══════════════════════════════════════════════════════════════════

        public IReadOnlyList<Diagnostic> Diagnostics => _diagnostics;

        /// <summary>
        /// Souligne les erreurs et avertissements à leur ligne et colonne et marque la marge ;
        /// si <paramref name="messages"/> (et <see cref="AnnotationsErreurs"/>), écrit aussi le message sous la ligne.
        /// </summary>
        public void AfficherDiagnostics(IEnumerable<Diagnostic> diagnostics, bool messages = true)
        {
            EffacerDiagnostics();
            if (diagnostics == null) return;
            _diagnostics.AddRange(diagnostics.Where(d => d != null));

            var annotations = new Dictionary<int, (StringBuilder texte, bool erreur)>();
            foreach (var d in _diagnostics)
            {
                int ligne = d.Position.EstConnue ? d.Ligne - 1 : -1;
                if (ligne < 0 || ligne >= Lines.Count) continue;
                bool erreur = d.Gravite == Gravite.Erreur;
                var (debut, longueur) = PorteeDiagnostic(ligne, d.Colonne);
                IndicatorCurrent = erreur ? IndicateurErreur : IndicateurAvertissement;
                IndicatorFillRange(debut, longueur);
                Lines[ligne].MarkerAdd(erreur ? MARQUEUR_ERREUR : MARQUEUR_AVERT);

                if (messages && AnnotationsErreurs)
                {
                    if (!annotations.TryGetValue(ligne, out var a)) { a = (new StringBuilder(), erreur); annotations[ligne] = a; }
                    if (a.texte.Length > 0) a.texte.Append('\n');
                    a.texte.Append(erreur ? "✖ " : "⚠ ").Append(d.Message);
                    if (!string.IsNullOrEmpty(d.Conseil)) a.texte.Append("  →  ").Append(d.Conseil);
                    if (d.Correctifs.Count > 0) a.texte.Append(Libelles.Anglais ? "   [Ctrl+. : fix]" : "   [Ctrl+. : corriger]");
                    annotations[ligne] = (a.texte, a.erreur || erreur);
                }
            }
            foreach (var kv in annotations)
            {
                Lines[kv.Key].AnnotationText = kv.Value.texte.ToString();
                Lines[kv.Key].AnnotationStyle = kv.Value.erreur ? S_ANNOT_ERREUR : S_ANNOT_AVERT;
            }
        }

        /// <summary>Zone à souligner : le mot (ou le symbole) à la colonne indiquée, sinon toute la ligne.</summary>
        private (int debut, int longueur) PorteeDiagnostic(int ligne, int colonne)
        {
            var l = Lines[ligne];
            int finLigne = l.EndPosition - LongueurFinLigne(ligne);
            if (colonne <= 0)
                return (l.IndentPosition, Math.Max(1, finLigne - l.IndentPosition));
            int pos = Math.Min(l.Position + colonne - 1, Math.Max(l.Position, finLigne));
            if (pos >= finLigne)
            {
                // Erreur « en fin de ligne » : on souligne le dernier mot
                int p = Math.Max(l.Position, finLigne - 1);
                int d = WordStartPosition(p, true);
                return (Math.Min(d, p), Math.Max(1, finLigne - Math.Min(d, p)));
            }
            int fin = WordEndPosition(pos, true);
            if (fin <= pos) fin = pos + 1;
            return (pos, fin - pos);
        }

        public void EffacerDiagnostics()
        {
            _diagnostics.Clear();
            foreach (var ind in new[] { IndicateurErreur, IndicateurAvertissement })
            {
                IndicatorCurrent = ind;
                IndicatorClearRange(0, TextLength);
            }
            MarkerDeleteAll(MARQUEUR_ERREUR);
            MarkerDeleteAll(MARQUEUR_AVERT);
            AnnotationClearAll();
        }

        /// <summary>Marque (ou efface avec -1) la ligne en cours d'exécution.</summary>
        public void MarquerLigneExecution(int ligne)
        {
            MarkerDeleteAll(MARQUEUR_EXECUTION);
            MarkerDeleteAll(MARQUEUR_FOND_EXECUTION);
            if (ligne < 0 || ligne >= Lines.Count) return;
            Lines[ligne].MarkerAdd(MARQUEUR_EXECUTION);
            Lines[ligne].MarkerAdd(MARQUEUR_FOND_EXECUTION);
            Lines[ligne].EnsureVisible();
        }

        // ══════════════════════════════════════════════════════════════════
        // Commandes d'édition
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Place le curseur à la ligne et à la colonne données (comptées à partir de 1) et y fait défiler l'éditeur.</summary>
        public void AllerA(int ligne, int colonne = 1)
        {
            if (Lines.Count == 0) return;
            int l = Math.Max(0, Math.Min(Lines.Count - 1, ligne - 1));
            Lines[l].EnsureVisible();
            int pos = Math.Min(Lines[l].Position + Math.Max(0, colonne - 1), Lines[l].EndPosition);
            GotoPosition(pos);
            FirstVisibleLine = Math.Max(0, l - LinesOnScreen / 3);
            Focus();
        }

        /// <summary>Commente ou décommente les lignes sélectionnées (« // »).</summary>
        public void BasculerCommentaire()
        {
            int premiere = LineFromPosition(SelectionStart);
            int derniere = LineFromPosition(SelectionEnd);
            if (derniere > premiere && SelectionEnd == Lines[derniere].Position) derniere--;

            bool toutes = true;
            for (int l = premiere; l <= derniere; l++)
            {
                string t = Lines[l].Text.Trim();
                if (t.Length > 0 && !t.StartsWith("//")) { toutes = false; break; }
            }
            BeginUndoAction();
            try
            {
                for (int l = premiere; l <= derniere; l++)
                {
                    var ln = Lines[l];
                    if (ln.Text.Trim().Length == 0) continue;
                    int p = ln.IndentPosition;
                    if (toutes)
                    {
                        int lg = GetTextRange(p, Math.Min(3, TextLength - p)) == "// " ? 3 : 2;
                        DeleteRange(p, lg);
                    }
                    else InsertText(p, "// ");
                }
            }
            finally { EndUndoAction(); }
            SetSelection(Lines[derniere].EndPosition - LongueurFinLigne(derniere), Lines[premiere].Position);
        }

        public void DupliquerLigne()
        {
            int l = CurrentLine;
            string t = Lines[l].Text.TrimEnd('\r', '\n');
            int col = CurrentPosition - Lines[l].Position;
            InsertText(Lines[l].Position, t + "\r\n");
            GotoPosition(Lines[l + 1].Position + col);
        }

        /// <summary>Copie la ligne du curseur (avec son retour à la ligne) dans le presse-papiers.</summary>
        public void CopierLigne()
        {
            string t = Lines[CurrentLine].Text;
            if (t.Length == 0) return;
            if (!t.EndsWith("\n")) t += "\r\n";
            try { Clipboard.SetText(t); }
            catch (Exception ex) { Journal.Avertir("Presse-papiers", ex); }
        }

        public void SupprimerLigne()
        {
            int l = CurrentLine;
            DeleteRange(Lines[l].Position, Lines[l].EndPosition - Lines[l].Position);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Liste d'autocomplétion ouverte, ou modèle à champs en cours : ↑ ↓ Entrée Tab Échap leur reviennent
            if (TraiterToucheAutocompletion(keyData)) return true;
            if (TraiterToucheOutils(keyData)) return true;
            if (TraiterToucheVSCode(keyData)) return true;
            switch (keyData)
            {
                case Keys.Control | Keys.OemQuestion:
                case Keys.Control | Keys.K:
                    BasculerCommentaire(); return true;
                case Keys.Control | Keys.D:
                    DupliquerLigne(); return true;
                case Keys.Control | Keys.Shift | Keys.K:
                    SupprimerLigne(); return true;
                case Keys.Control | Keys.Space:
                    OuvrirAutocompletionForcee(); return true;
                // Sans sélection, Ctrl+C / Ctrl+X agissent sur la ligne entière (comme « Copier ligne » de la version 2)
                case Keys.Control | Keys.C when SelectionStart == SelectionEnd:
                    CopierLigne(); return true;
                case Keys.Control | Keys.X when SelectionStart == SelectionEnd && !ReadOnly:
                    CopierLigne(); SupprimerLigne(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ══════════════════════════════════════════════════════════════════
        // Recherche
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Version 5 : recherche par expression régulière (bouton « .* » de la barre de recherche, Alt+R).</summary>
        public bool RechercheRegex { get; set; }

        private SearchFlags Drapeaux(bool casse, bool motEntier) =>
            (casse ? SearchFlags.MatchCase : SearchFlags.None) | (motEntier ? SearchFlags.WholeWord : SearchFlags.None)
            | (RechercheRegex ? SearchFlags.Regex | SearchFlags.Cxx11Regex : SearchFlags.None);

        /// <summary>
        /// Version 5 — rang (à partir de 1) de l'occurrence sélectionnée parmi toutes, pour afficher « 3 sur 12 »
        /// comme VS Code ; 0 si la sélection n'est pas une occurrence.
        /// </summary>
        public int RangOccurrence(string motif, bool casse, bool motEntier)
        {
            if (string.IsNullOrEmpty(motif) || SelectionStart == SelectionEnd) return 0;
            int rang = 0, debutSel = Math.Min(SelectionStart, SelectionEnd);
            TargetWholeDocument();
            SearchFlags = Drapeaux(casse, motEntier);
            while (SearchInTarget(motif) != -1 && rang < 5000)
            {
                rang++;
                if (TargetStart == debutSel) return rang;
                if (TargetStart > debutSel || TargetEnd >= TextLength || TargetEnd == TargetStart) break;
                SetTargetRange(TargetEnd, TextLength);
            }
            return 0;
        }

        /// <summary>Surligne toutes les occurrences et renvoie leur nombre.</summary>
        public int SurlignerRecherche(string motif, bool casse, bool motEntier)
        {
            IndicatorCurrent = IndicateurRecherche;
            IndicatorClearRange(0, TextLength);
            if (string.IsNullOrEmpty(motif)) return 0;
            int compte = 0;
            TargetWholeDocument();
            SearchFlags = Drapeaux(casse, motEntier);
            while (SearchInTarget(motif) != -1 && compte < 5000)
            {
                IndicatorFillRange(TargetStart, TargetEnd - TargetStart);
                compte++;
                if (TargetEnd >= TextLength || TargetEnd == TargetStart) break;
                SetTargetRange(TargetEnd, TextLength);
            }
            return compte;
        }

        /// <summary>Sélectionne l'occurrence suivante (ou précédente) ; renvoie faux si aucune.</summary>
        public bool Rechercher(string motif, bool casse, bool motEntier, bool versLeHaut)
        {
            if (string.IsNullOrEmpty(motif)) return false;
            SearchFlags = Drapeaux(casse, motEntier);
            int depart = versLeHaut ? SelectionStart : SelectionEnd;
            if (versLeHaut) SetTargetRange(depart, 0); else SetTargetRange(depart, TextLength);
            if (SearchInTarget(motif) == -1)
            {
                // On repart de l'autre extrémité
                if (versLeHaut) SetTargetRange(TextLength, 0); else SetTargetRange(0, TextLength);
                if (SearchInTarget(motif) == -1) return false;
            }
            SetSelection(TargetEnd, TargetStart);
            ScrollCaret();
            return true;
        }

        public bool RemplacerSelection(string motif, string remplacement, bool casse, bool motEntier)
        {
            if (RechercheRegex)
            {
                // La sélection doit être exactement une occurrence de l'expression
                int a = Math.Min(SelectionStart, SelectionEnd), b = Math.Max(SelectionStart, SelectionEnd);
                SearchFlags = Drapeaux(casse, motEntier);
                SetTargetRange(a, b);
                if (b > a && SearchInTarget(motif) == a && TargetEnd == b) ReplaceTargetRe(remplacement ?? "");
            }
            else if (string.Equals(SelectedText, motif, casse ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))
                ReplaceSelection(remplacement ?? "");
            return Rechercher(motif, casse, motEntier, false);
        }

        public int RemplacerTout(string motif, string remplacement, bool casse, bool motEntier)
        {
            if (string.IsNullOrEmpty(motif)) return 0;
            int compte = 0;
            BeginUndoAction();
            try
            {
                SearchFlags = Drapeaux(casse, motEntier);
                TargetWholeDocument();
                while (SearchInTarget(motif) != -1 && compte < 100000)
                {
                    int lg = RechercheRegex ? ReplaceTargetRe(remplacement ?? "") : ReplaceTarget(remplacement ?? "");   // \1, \2… en mode regex
                    compte++;
                    SetTargetRange(TargetStart + lg, TextLength);
                }
            }
            finally { EndUndoAction(); }
            return compte;
        }

        public void EffacerRecherche()
        {
            IndicatorCurrent = IndicateurRecherche;
            IndicatorClearRange(0, TextLength);
        }
    }
}
