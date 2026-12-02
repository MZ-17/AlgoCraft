using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AlgoCraft.Core.Semantique;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Palette d'insertion rapide (version 4.12) : remplace les quatre groupes de boutons fixes de la version 2.
    /// Elle contient toutes les instructions et boucles, les routines, et toutes les fonctions intégrées
    /// (nombres, hasard, textes, conversions, statistiques, probabilités, dessin), par catégories paginées.
    /// Les structures arrivent avec un commentaire qui les explique, dans la langue de l'interface.
    /// </summary>
    public partial class MainForm
    {
        private PaletteInsertion _palette;

        private void InitialiserPalette()
        {
            _palette = new PaletteInsertion();
            // Les anciens groupes de boutons (concepteur) restent dans le fichier Designer mais ne sont plus affichés
            foreach (var c in new Control[] { flowInstructions, flowBoucles, flowRoutines, flowMaths,
                                              lblSectionInstructions, lblSectionBoucles, lblSectionRoutines, lblSectionMaths })
                c.Visible = false;
            pnlPalette.AutoScroll = false;
            pnlPalette.Controls.Add(_palette);
            _palette.BringToFront();
            _palette.InsertionDemandee += el =>
            {
                if (el.Modele == "@commenter") editeur.BasculerCommentaire();
                else InsererTexte(el.Modele);
                editeur.Focus();
            };
            RemplirPalette();
        }

        /// <summary>(Re)construit le contenu de la palette dans la langue courante.</summary>
        private void RemplirPalette()
        {
            if (_palette == null) return;
            bool en = _estEnAnglais;
            string T(string fr, string an) => en ? an : fr;
            PaletteInsertion.Element E(string texte, string modele, string aide) =>
                new PaletteInsertion.Element { Texte = texte, Modele = modele, Aide = aide + (modele.StartsWith("@") ? "" : "\n\n" + Apercu(modele)) };

            var categories = new List<PaletteInsertion.Categorie>();

            // ── Instructions ─────────────────────────────────────────────
            var instr = new PaletteInsertion.Categorie { Cle = "instructions", Titre = T("Instructions", "Instructions"), Couleur = t => t.SyntaxeFonction };
            instr.Elements.Add(E(T("Ecrire", "Print"), GetTraduction("EcrireText"), T("Affiche un texte ou une valeur dans la console.", "Displays a text or a value in the console.")));
            instr.Elements.Add(E(T("Lire", "Read"), GetTraduction("LireText"), T("Attend une saisie au clavier et la range dans une variable.", "Waits for keyboard input and stores it in a variable.")));
            instr.Elements.Add(E(T("Affectation ←", "Assignment ←"), GetTraduction("AffectationText"), T("Range une valeur dans une variable.", "Stores a value in a variable.")));
            instr.Elements.Add(E(T("Commentaire", "Comment"), "@commenter", T("Commente ou décommente les lignes sélectionnées (Ctrl+K).", "Comments or uncomments the selected lines (Ctrl+K).")));
            instr.Elements.Add(E(T("Si … Alors", "If … Then"), GetTraduction("SiText"), T("Exécute un bloc seulement si la condition est vraie.", "Runs a block only when the condition is true.")));
            instr.Elements.Add(E(T("Si … Sinon", "If … Else"), GetTraduction("SiSinonText"), T("Deux cas : condition vraie ou fausse.", "Two cases: condition true or false.")));
            instr.Elements.Add(E(T("Si … SinonSi", "If … ElseIf"), T(
                "// Plusieurs cas : le premier test vrai choisit le bloc exécuté ; Sinon traite tous les autres cas\nSi ${1:condition1} Alors\n\t|\nSinonSi ${2:condition2} Alors\n\t\nSinon\n\t\nFinSi\n",
                "// Several cases: the first true test chooses the block that runs; Else handles every other case\nIf ${1:condition1} Then\n\t|\nElseIf ${2:condition2} Then\n\t\nElse\n\t\nEndIf\n"),
                T("Plusieurs cas testés l'un après l'autre.", "Several cases tested one after the other.")));
            instr.Elements.Add(E("Pause", T("// Pause : l'exécution attend que l'utilisateur appuie sur Entrée\nPause()\n", "// Pause: execution waits until the user presses Enter\nPause()\n"),
                T("Suspend l'exécution jusqu'à ce que l'utilisateur appuie sur Entrée (comme PAUSE dans AlgoBox).", "Suspends execution until the user presses Enter (like PAUSE in AlgoBox).")));
            instr.Elements.Add(E(T("Retourne", "Return"), T("// Retourne renvoie le résultat de la fonction et la termine\nRetourne ${1:resultat}\n", "// Return sends back the result of the function and ends it\nReturn ${1:result}\n"),
                T("Dans une fonction : renvoie le résultat.", "In a function: returns the result.")));
            categories.Add(instr);

            // ── Boucles ──────────────────────────────────────────────────
            var boucles = new PaletteInsertion.Categorie { Cle = "boucles", Titre = T("Boucles", "Loops"), Couleur = t => t.SyntaxeControle };
            boucles.Elements.Add(E(T("Pour", "For"), GetTraduction("PourText"), T("Compteur de début à fin : nombre de tours connu.", "Counter from start to end: known number of rounds.")));
            boucles.Elements.Add(E(T("Pour … pas", "For … step"), T(
                "// Boucle Pour avec un pas : le compteur avance de « pas » à chaque tour (pas négatif = à rebours)\nPour ${1:i} allant de ${2:10} à ${3:1} pas ${4:-1} Faire\n\t|\nFinPour\n",
                "// For loop with a step: the counter moves by 'step' each round (negative step = counting down)\nFor ${1:i} from ${2:10} to ${3:1} step ${4:-1} Do\n\t|\nEndFor\n"),
                T("Boucle Pour qui avance de plusieurs unités, ou à rebours.", "For loop moving by several units, or counting down.")));
            boucles.Elements.Add(E(T("Pour Chaque", "For Each"), T(
                "// Boucle Pour Chaque : la variable prend tour à tour la valeur de chaque case du tableau (ou chaque lettre du texte)\nPour Chaque ${1:element} Dans ${2:tableau} Faire\n\t|\nFinPour\n",
                "// For Each loop: the variable takes in turn the value of each cell of the array (or each letter of the text)\nFor Each ${1:item} In ${2:array} Do\n\t|\nEndFor\n"),
                T("Parcourt chaque case d'un tableau ou chaque lettre d'un texte.", "Goes through each cell of an array or each letter of a text.")));
            boucles.Elements.Add(E(T("TantQue", "While"), GetTraduction("TantQueText"), T("Répète tant que la condition est vraie.", "Repeats as long as the condition is true.")));
            boucles.Elements.Add(E(T("Répéter … Jusqu'à", "Repeat … Until"), GetTraduction("RepeterText"), T("Au moins un tour, jusqu'à ce que la condition soit vraie.", "At least one round, until the condition is true.")));
            boucles.Elements.Add(E(T("Répéter n Fois", "Repeat n Times"), T(
                "// Boucle Répéter … Fois : exécute le bloc exactement ce nombre de fois\nRepeter ${1:5} Fois\n\t|\nFinRepeter\n",
                "// Repeat … Times loop: runs the block exactly that number of times\nRepeat ${1:5} Times\n\t|\nEndRepeat\n"),
                T("Répète le bloc un nombre de fois donné.", "Repeats the block a given number of times.")));
            boucles.Elements.Add(E(T("Sortir", "Break"), T("// Sortir : quitte immédiatement la boucle en cours\nSortir\n", "// Break: leaves the current loop immediately\nBreak\n"),
                T("Quitte la boucle en cours.", "Leaves the current loop.")));
            boucles.Elements.Add(E(T("Continuer", "Continue"), T("// Continuer : passe directement au tour suivant de la boucle\nContinuer\n", "// Continue: goes straight to the next round of the loop\nContinue\n"),
                T("Passe au tour suivant de la boucle.", "Goes to the next round of the loop.")));
            categories.Add(boucles);

            // ── Routines et types ────────────────────────────────────────
            var routines = new PaletteInsertion.Categorie { Cle = "routines", Titre = T("Routines et types", "Routines and types"), Couleur = t => t.SyntaxeStructure };
            routines.Elements.Add(E(T("Fonction", "Function"), ModeleFonction, T("Sous-programme qui calcule et renvoie un résultat.", "Sub-program that computes and returns a result.")));
            routines.Elements.Add(E(T("Procédure", "Procedure"), ModeleProcedure, T("Sous-programme qui ne renvoie rien.", "Sub-program that returns nothing.")));
            routines.Elements.Add(E(T("Procédure (E/S)", "Procedure (E/S)"), T(
                "// Paramètre E/S (entrée/sortie) : passage PAR RÉFÉRENCE, la procédure modifie la variable de l'appelant\nProcedure ${1:Doubler}(E/S ${2:x} : entier)\n\tx <- x * 2|\nFinProcedure\n",
                "// E/S (in/out) parameter: passed BY REFERENCE, the procedure changes the caller's variable\nProcedure ${1:Double}(E/S ${2:x} : integer)\n\tx <- x * 2|\nEndProcedure\n"),
                T("Procédure qui modifie la variable qu'on lui passe (passage par référence).", "Procedure that changes the variable passed to it (by reference).")));
            routines.Elements.Add(E(T("Modes E / S / E/S", "Modes E / S / E/S"), T(
                "// Modes de passage des paramètres :\n//   E   (par défaut) : passage par VALEUR, la procédure reçoit une copie\n//   S   : paramètre de SORTIE, la procédure y range un résultat (par référence)\n//   E/S : ENTRÉE/SORTIE, la procédure lit et modifie la variable de l'appelant (par référence)\nProcedure ${1:Calculer}(E ${2:a} : entier, E ${3:b} : entier, S ${4:somme} : entier, E/S ${5:compteur} : entier)\n\tsomme <- a + b\n\tcompteur <- compteur + 1|\nFinProcedure\n",
                "// Parameter passing modes:\n//   E   (default): passed BY VALUE, the procedure gets a copy\n//   S   : OUTPUT parameter, the procedure stores a result in it (by reference)\n//   E/S : IN/OUT, the procedure reads and changes the caller's variable (by reference)\nProcedure ${1:Compute}(E ${2:a} : integer, E ${3:b} : integer, S ${4:total} : integer, E/S ${5:counter} : integer)\n\ttotal <- a + b\n\tcounter <- counter + 1|\nEndProcedure\n"),
                T("Exemple des trois modes de passage : valeur (E), sortie (S), entrée/sortie (E/S).", "Example of the three passing modes: value (E), output (S), in/out (E/S).")));
            routines.Elements.Add(E(T("Tableau", "Array"), T(
                "${1:notes} : tableau[${2:10}] de ${3:entier}   // cases numérotées à partir de 0\n",
                "${1:marks} : array[${2:10}] of ${3:integer}   // cells numbered from 0\n"),
                T("Déclaration d'un tableau (dans la section Variables).", "Declaration of an array (in the Variables section).")));
            routines.Elements.Add(E(T("Structure", "Struct"), T(
                "// Structure : un type composé de plusieurs champs (accès par variable.champ)\nStructure ${1:Point}\n\t${2:x} : ${3:reel}\n\t|\nFinStructure\n",
                "// Struct: a type made of several fields (accessed with variable.field)\nStruct ${1:Point}\n\t${2:x} : ${3:real}\n\t|\nEndStruct\n"),
                T("Type composé de plusieurs champs.", "Type made of several fields.")));
            routines.Elements.Add(E(T("Constante", "Constant"), T("${1:N} = ${2:10}   // dans la section Constantes : valeur qui ne change jamais\n", "${1:N} = ${2:10}   // in the Constants section: a value that never changes\n"),
                T("Valeur fixe (dans la section Constantes).", "Fixed value (in the Constants section).")));
            routines.Elements.Add(E(T("Algorithme complet", "Full algorithm"), T(
                "// ${4:Ce que fait l'algorithme}\nAlgorithme ${1:MonAlgorithme}\n\n// Déclaration des variables : nom : type\nVariables\n\t${2:x} : ${3:entier}\n\nDebut\n\t// Instructions\n\t|\nFin\n",
                "// ${4:What the algorithm does}\nAlgorithm ${1:MyAlgorithm}\n\n// Variable declarations: name : type\nVariables\n\t${2:x} : ${3:integer}\n\nBegin\n\t// Instructions\n\t|\nEnd\n"),
                T("Squelette complet : nom, variables, Début … Fin.", "Complete skeleton: name, variables, Begin … End.")));
            // Version 5 : listes / piles / files et importation d'un autre fichier
            routines.Elements.Add(E(T("Liste", "List"), T(
                "${1:l} : liste de ${2:entier}   // vide au départ, grandit avec Ajouter(l, x)\n",
                "${1:l} : list of ${2:integer}   // empty at first, grows with Append(l, x)\n"),
                T("Tableau de taille variable : Ajouter, Inserer, Supprimer, l[i].", "Variable-size array: Append, Insert, RemoveAt, l[i].")));
            routines.Elements.Add(E(T("Pile", "Stack"), T(
                "${1:p} : pile de ${2:entier}   // Empiler, Depiler, Sommet : dernier entré, premier sorti\n",
                "${1:p} : stack of ${2:integer}   // Push, Pop, Peek: last in, first out\n"),
                T("Dernier entré, premier sorti (pile d'assiettes).", "Last in, first out (stack of plates).")));
            routines.Elements.Add(E(T("File", "Queue"), T(
                "${1:f} : file de ${2:entier}   // Enfiler, Defiler, Tete : premier entré, premier sorti\n",
                "${1:f} : queue of ${2:integer}   // Enqueue, Dequeue, Front: first in, first out\n"),
                T("Premier entré, premier sorti (file d'attente).", "First in, first out (waiting line).")));
            routines.Elements.Add(E(T("Importer un fichier", "Import a file"), T(
                "// Ajoute les routines, structures et constantes d'un autre fichier du même dossier\nImporter \"${1:outils.agc}\"\n",
                "// Adds the routines, structs and constants of another file in the same folder\nImport \"${1:tools.agc}\"\n"),
                T("Réutiliser les fonctions d'un autre fichier .agc (à placer en haut).", "Reuse the functions of another .agc file (put it at the top).")));
            categories.Add(routines);

            // ── Fonctions intégrées, par catégorie ───────────────────────
            var titres = new (string cle, string fr, string en, Func<Theme, Color> couleur)[]
            {
                ("Nombres", "Fonctions mathématiques", "Math functions", t => t.SyntaxeNombre),
                ("Hasard", "Hasard", "Random", t => t.SyntaxeLogique),
                ("Textes", "Textes", "Text", t => t.SyntaxeChaine),
                ("Conversions", "Conversions", "Conversions", t => t.SyntaxeType),
                ("Statistiques", "Statistiques (tableaux)", "Statistics (arrays)", t => t.Accent),
                ("Probabilités", "Probabilités", "Probability", t => t.Avertissement),
                ("Dessin", "Dessin (repère)", "Drawing (graph)", t => t.Succes),
                ("Listes", "Listes, piles et files", "Lists, stacks and queues", t => t.SyntaxeStructure),
                ("Fichiers", "Fichiers texte", "Text files", t => t.Info),
            };
            foreach (var (cle, fr, an, couleur) in titres)
            {
                var cat = new PaletteInsertion.Categorie { Cle = "f:" + cle, Titre = T(fr, an), Couleur = couleur };
                foreach (var f in FonctionsIntegrees.Toutes.Where(f => FonctionsIntegrees.CategorieDe(f) == cle))
                {
                    string desc = en ? f.DescriptionEn : f.Description;
                    var (nom, modele) = ModeleFonctionIntegree(desc, f.EstProcedure);
                    var el = E(nom, modele, desc);
                    int par = desc.IndexOf('(');
                    int fin = par >= 0 ? desc.IndexOf(')', par) : -1;
                    if (fin > par) el.Indication = desc.Substring(par, fin - par + 1);   // « (x, n) » affiché à droite
                    cat.Elements.Add(el);
                }
                if (cat.Elements.Count > 0) categories.Add(cat);
            }
            _palette.TexteRecherche = T("Rechercher (ex. racine, boucle, moyenne)…", "Search (e.g. sqrt, loop, mean)…");
            _palette.DefinirCategories(categories);
        }

        /// <summary>
        /// Modèle d'insertion tiré de la signature écrite dans la description : « Puissance(x, n) : … » donne
        /// « Puissance(${1:x}, ${2:n}) » ; une procédure (TracerPoint…) est insérée sur sa propre ligne.
        /// </summary>
        private static (string nom, string modele) ModeleFonctionIntegree(string description, bool procedure)
        {
            string sig = description;
            int deuxPoints = sig.IndexOf(" : ", StringComparison.Ordinal);
            if (deuxPoints > 0) sig = sig.Substring(0, deuxPoints);
            foreach (var sep in new[] { " ou ", " or ", " ; " })
            {
                int i = sig.IndexOf(sep, StringComparison.Ordinal);
                if (i > 0) sig = sig.Substring(0, i);
            }
            int p = sig.IndexOf('(');
            if (p < 0) return (sig, sig + "(|)");
            string nom = sig.Substring(0, p);
            var parametres = sig.Substring(p + 1).TrimEnd(')').Split(',').Select(x => x.Trim()).Where(x => x.Length > 0 && x != "…").ToList();
            string args = parametres.Count == 0 ? "|" : string.Join(", ", parametres.Select((x, k) => $"${{{k + 1}:{Regex.Replace(x, @"\s+", "_")}}}"));
            string modele = $"{nom}({args})";
            return (nom, procedure ? modele + "\n" : modele);
        }

        /// <summary>
        /// Édition › Corriger (Ctrl+.) : l'analyse en attente est faite tout de suite, pour que l'ampoule
        /// porte sur le code tel qu'il est maintenant, puis le menu des corrections s'ouvre.
        /// </summary>
        private void OuvrirAmpoule()
        {
            if (_minuterieAnalyse.Enabled) { _minuterieAnalyse.Stop(); AnalyserEnDirect(); }
            editeur.Focus();
            editeur.AfficherCorrectifs();
        }

        /// <summary>Aperçu lisible d'un modèle (sans les marques des champs à remplir).</summary>
        private static string Apercu(string modele) =>
            Regex.Replace(modele, @"\$\{\d+:([^}]*)\}", "$1").Replace("|", "").Replace("\t", "    ").TrimEnd();
    }
}
