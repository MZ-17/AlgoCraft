using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    public partial class MainForm
    {
        // ══════════════════════════════════════════════════════════════════
        // Langue de l'interface et des mots-clés (Français / Anglais)
        // ══════════════════════════════════════════════════════════════════

        private bool _estEnAnglais;

        /// <summary>Texte de l'interface dans la langue courante.</summary>
        private static string L(string cle) => Libelles.T(cle);

        private void françaisToolStripMenuItem_Click(object sender, EventArgs e) => ChangerLangue(false);
        private void anglaisToolStripMenuItem_Click(object sender, EventArgs e) => ChangerLangue(true);
        private void btnLangue_Click(object sender, EventArgs e) => ChangerLangue(!_estEnAnglais);

        private void ChangerLangue(bool estEnAnglais)
        {
            if (estEnAnglais == _estEnAnglais) return;
            _estEnAnglais = estEnAnglais;
            Libelles.Anglais = estEnAnglais;
            AlgoCraft.Core.Diagnostics.Diagnostic.Anglais = estEnAnglais;   // messages d'erreur, conseils et corrections
            _prefs.Anglais = estEnAnglais;

            // 1. Interpréteur et éditeur
            _interpreteur.ChangerLangue(estEnAnglais);
            editeur.Anglais = estEnAnglais;
            // 2. Interface
            AppliquerLangue();
            // 3. Suggestions d'autocomplétion
            MettreAJourSuggestionsLangue();
            // 4. Proposer de traduire les mots-clés du code existant
            DemanderTraductionCode();
            // 5. Messages d'erreur affichés : analyse relancée pour les obtenir dans la nouvelle langue
            DemanderAnalyse(0);
            // 6. Confirmation (dans la barre d'état plutôt qu'une boîte de dialogue)
            AfficherMessageConfirmation();
        }

        /// <summary>Applique les textes de la langue courante à tous les menus, boutons et panneaux.</summary>
        private void AppliquerLangue()
        {
            try
            {
                AppliquerLangueAmeliorations();
                foreach (ToolStripItem item in menuPrincipal.Items) TraduireItem(item);
                foreach (ToolStripItem item in barreOutils.Items)
                {
                    if (Libelles.Existe(item.Name)) item.Text = L(item.Name);
                    if (Libelles.Existe(item.Name + ".tip")) item.ToolTipText = L(item.Name + ".tip");
                }
                foreach (var c in new Control[] { lblSectionInstructions, lblSectionBoucles, lblSectionRoutines, lblSectionMaths,
                                                  btnEcrire, btnLire, btnAffectation, btnSi, btnSi_Sinon, btnCommentaire,
                                                  btnPour, btnTanque, btnRepeter, btnProcedure, btnFonction,
                                                  btnAbsolu, btnCaree, btnPow, btnMAx, btnMin, btnCos, btnSin, btnTan })
                {
                    if (Libelles.Existe(c.Name)) c.Text = L(c.Name);
                    if (c is BoutonModerne b) bulles.SetToolTip(b, ApercuModele(c.Name));
                }
                DisposerPalette();

                enTeteInsertion.Titre = L("panneau.insertion");
                MettreAJourAffichageFichiers();
                if (_ongletConsole != null) ongletsBas.DefinirTexte(_ongletConsole, L("panneau.console"));
                if (_ongletProblemes != null) ongletsBas.DefinirTexte(_ongletProblemes, L("panneau.problemes"));
                panneauProblemes.TexteVide = L("panneau.aucunProbleme");
                panneauTraduction.Titre = L("panneau.traduction");
                panneauTraduction.TexteAJour = L("traduction.aJour");
                panneauTraduction.TexteErreurs = L("traduction.erreurs");
                panneauTraduction.TexteVide = L("traduction.vide");
                barreRecherche.DefinirTextes(L("recherche.rechercher"), L("recherche.remplacerPar"), L("recherche.remplacer"), L("recherche.remplacerTout"));
                consoleExecution.AideSaisie = L("console.aideSaisie");
                editeur.ContextMenuStrip = CreerMenuContextuel();
                ThemeManager.Appliquer(editeur.ContextMenuStrip);
                AjouterMenuOnglets();
                AppliquerInfoBullesPanneaux();
                panneauTraduction.AppliquerLangue();
                if (_btnEffacerConsole != null) { _btnEffacerConsole.Text = L("bouton.effacer"); _btnEffacerConsole.Width = _btnEffacerConsole.GetPreferredSize(System.Drawing.Size.Empty).Width; }

                françaisToolStripMenuItem.Checked = !_estEnAnglais;
                anglaisToolStripMenuItem.Checked = _estEnAnglais;
                lblLangue.Text = _estEnAnglais ? L("etat.anglais") : L("etat.francais");
                if (!_executionEnCours) AfficherEtat(L("etat.pret"), false);
                MettreAJourCompteurs();
                MettreAJourMenuRecents();
                ConstruireMenuExemples();
                ThemeManager.Appliquer(menuPrincipal);
            }
            catch (Exception ex)
            {
                Journal.Avertir("Application de la langue", ex);
            }
        }

        private static void TraduireItem(ToolStripItem item)
        {
            if (!string.IsNullOrEmpty(item.Name) && Libelles.Existe(item.Name)) item.Text = L(item.Name);
            if (item is ToolStripDropDownItem dd)
                foreach (ToolStripItem sous in dd.DropDownItems) TraduireItem(sous);
        }

        /// <summary>Info-bulle des boutons de la palette : le code qui sera inséré.</summary>
        private string ApercuModele(string nomBouton)
        {
            string cle = nomBouton switch
            {
                "btnEcrire" => "EcrireText", "btnLire" => "LireText", "btnAffectation" => "AffectationText",
                "btnSi" => "SiText", "btnSi_Sinon" => "SiSinonText", "btnTanque" => "TantQueText",
                "btnRepeter" => "RepeterText", "btnPour" => "PourText", "btnAbsolu" => "AbsoluText", "btnCaree" => "RacineText",
                _ => null
            };
            if (cle != null) return Regex.Replace(GetTraduction(cle), @"\$\{\d+:([^}]*)\}", "$1").Replace("\\n", "\n").Replace("|", "").Replace("\t", "    ").TrimEnd();
            return nomBouton switch
            {
                "btnCommentaire" => _estEnAnglais ? "Comment / uncomment the selected lines (Ctrl+K)" : "Commente ou décommente les lignes sélectionnées (Ctrl+K)",
                "btnProcedure" => Regex.Replace(ModeleProcedure, @"\$\{\d+:([^}]*)\}", "$1").TrimEnd(),
                "btnFonction" => Regex.Replace(ModeleFonction, @"\$\{\d+:([^}]*)\}", "$1").TrimEnd(),
                "btnCos" => _estEnAnglais ? "Cos(x) : cosine (x in radians)" : "Cos(x) : cosinus (x en radians)",
                "btnSin" => _estEnAnglais ? "Sin(x) : sine (x in radians)" : "Sin(x) : sinus (x en radians)",
                "btnTan" => _estEnAnglais ? "Tan(x) : tangent (x in radians)" : "Tan(x) : tangente (x en radians)",
                "btnMAx" => _estEnAnglais ? "Max(a, b) : the larger value" : "Maximum(a, b) : la plus grande valeur",
                "btnMin" => _estEnAnglais ? "Min(a, b) : the smaller value" : "Minimum(a, b) : la plus petite valeur",
                "btnPow" => _estEnAnglais ? "Pow(x, n) : x to the power n" : "Puissance(x, n) : x à la puissance n",
                _ => ""
            };
        }

        /// <summary>
        /// Modèle inséré par un bouton de la palette, dans la langue courante. Version 4.1 : chaque modèle arrive avec
        /// un commentaire qui explique la structure, pour les débutants (le commentaire peut être supprimé).
        /// </summary>
        private string GetTraduction(string cle)
        {
            if (ModelesCommentes(cle) is string modele) return modele;
            return GetTraductionRessource(cle);
        }

        private string ModelesCommentes(string cle) => (cle, _estEnAnglais) switch
        {
            ("EcrireText", false) => "// Ecrire affiche un texte (entre guillemets) ou une valeur, puis passe à la ligne\nEcrire(\"${1:message}\")\n",
            ("EcrireText", true) => "// Print displays a text (in quotes) or a value, then goes to a new line\nPrint(\"${1:message}\")\n",
            ("LireText", false) => "// Lire attend une saisie au clavier et la range dans la variable indiquée\nLire(${1:variable})\n",
            ("LireText", true) => "// Read waits for keyboard input and stores it in the given variable\nRead(${1:variable})\n",
            ("AffectationText", false) => "// Affectation : la variable de gauche reçoit le résultat de droite (la flèche se lit « reçoit »)\n${1:variable} <- ${2:valeur}\n",
            ("AffectationText", true) => "// Assignment: the variable on the left receives the result on the right (read the arrow as 'gets')\n${1:variable} <- ${2:value}\n",
            ("SiText", false) => "// Si : le bloc n'est exécuté que lorsque le test est vrai\nSi ${1:condition} Alors\n\t|\nFinSi\n",
            ("SiText", true) => "// If: the block only runs when the test is true\nIf ${1:condition} Then\n\t|\nEndIf\n",
            ("SiSinonText", false) => "// Si … Sinon : premier bloc si le test est vrai, bloc Sinon s'il est faux\nSi ${1:condition} Alors\n\t|\nSinon\n\t\nFinSi\n",
            ("SiSinonText", true) => "// If … Else: first block when the test is true, Else block when it is false\nIf ${1:condition} Then\n\t|\nElse\n\t\nEndIf\n",
            ("TantQueText", false) => "// Boucle TantQue : répète le bloc tant que le test est vrai (le bloc doit le faire changer)\nTantQue ${1:condition} Faire\n\t|\nFinTantQue\n",
            ("TantQueText", true) => "// While loop: repeats the block as long as the test is true (the block must make it change)\nWhile ${1:condition} Do\n\t|\nEndWhile\n",
            ("RepeterText", false) => "// Boucle Répéter : le bloc est exécuté au moins une fois, puis on s'arrête quand le test devient vrai\nRepeter\n\t|\nJusqu'à ${1:condition}\n",
            ("RepeterText", true) => "// Repeat loop: the block runs at least once, then stops when the test becomes true\nRepeat\n\t|\nUntil ${1:condition}\n",
            ("PourText", false) => "// Boucle Pour : le compteur prend chaque valeur du début à la fin, le bloc est exécuté à chaque tour\nPour ${1:i} allant de ${2:1} à ${3:N} Faire\n\t|\nFinPour\n",
            ("PourText", true) => "// For loop: the counter takes each value from start to end, the block runs on each round\nFor ${1:i} from ${2:1} to ${3:N} Do\n\t|\nEndFor\n",
            ("AbsoluText", false) => "Absolu(|)",
            ("AbsoluText", true) => "Abs(|)",
            ("RacineText", false) => "Racine(|)",
            ("RacineText", true) => "Sqrt(|)",
            _ => null
        };

        /// <summary>Texte traduit depuis les ressources (Properties.Resources), avec textes de secours.</summary>
        private string GetTraductionRessource(string cle)
        {
            try
            {
                CultureInfo culture = _estEnAnglais ? CultureInfo.GetCultureInfo("en") : CultureInfo.GetCultureInfo("fr");
                string traduction = _rm.GetString(cle, culture);
                if (!string.IsNullOrEmpty(traduction)) return traduction;
            }
            catch (Exception ex)
            {
                Journal.Avertir("Ressource « " + cle + " »", ex);
            }
            return GetFallbackPourBoutons(cle);
        }

        private string GetFallbackPourBoutons(string cle)
        {
            var fallbackTexts = new Dictionary<string, string>
            {
                { "AffectationText", _estEnAnglais ? "variable <- value\n" : "variable <- valeur\n" },
                { "CommentaireText", _estEnAnglais ? "// comment\n" : "// commentaire\n" },
                { "SiSinonText", _estEnAnglais ? "If condition Then\n    \nElse\n    \nEndIf\n" : "Si condition Alors\n    \nSinon\n    \nFinSi\n" },
                { "LireText", _estEnAnglais ? "Read(variable)\n" : "Lire(variable)\n" },
                { "EcrireText", _estEnAnglais ? "Print(\"message\")\n" : "Ecrire(\"message\")\n" },
                { "SiText", _estEnAnglais ? "If condition Then\n    \nEndIf\n" : "Si condition Alors\n    \nFinSi\n" },
                { "TantQueText", _estEnAnglais ? "While condition Do\n    \nEndWhile\n" : "Tant que condition Faire\n    \nFinTantQue\n" },
                { "RepeterText", _estEnAnglais ? "Repeat\n    \nUntil condition\n" : "Repeter\n    \nJusqu'a condition\n" },
                { "PourText", _estEnAnglais ? "For i from 1 to N Do\n    \nEndFor\n" : "Pour i allant de 1 à N Faire\n    \nFinPour\n" },
                { "AbsoluText", _estEnAnglais ? "Abs()" : "Absolu()" },
                { "RacineText", _estEnAnglais ? "Sqrt()" : "Racine()" }
            };
            return fallbackTexts.TryGetValue(cle, out var t) ? t : Libelles.T(cle);
        }

        private void MettreAJourSuggestionsLangue()
        {
            try
            {
                if (_suggestionBLL == null) return;
                _suggestionBLL.ChangerLangue(_estEnAnglais);
                _suggestions = _suggestionBLL.GetSuggestionsFiltrees("") ?? _suggestions;
            }
            catch (Exception ex)
            {
                Journal.Avertir("Suggestions dans la nouvelle langue", ex);
            }
        }

        /// <summary>Vrai si les mots-clés du code correspondent à la langue choisie (ou si c'est ambigu).</summary>
        public bool DetectorLangueCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return true;
            var motsClesFrancais = new[] { "Algorithme", "Variables", "Debut", "Fin", "Ecrire", "Lire",
                          "Si", "Alors", "Sinon", "FinSi", "Pour", "Faire", "FinPour",
                          "Tant", "FinTantQue", "Repeter", "Jusqua", "Fonction", "Retourne", "Absolu", "Racine",
                          "Chaque", "Dans", "Fois", "FinRepeter", "Sortir", "Continuer", "entier", "reel", "chaine", "booleen" };
            var motsClesAnglais = new[] { "Algorithm", "Variables", "Begin", "End", "Print", "Read",
                         "If", "Then", "Else", "EndIf", "For", "Do", "EndFor",
                         "While", "EndWhile", "Repeat", "Until", "Function", "Return", "Abs", "Sqrt",
                         "Each", "In", "Times", "EndRepeat", "Break", "Continue", "integer", "real", "string", "boolean" };
            int scoreFrancais = 0, scoreAnglais = 0;
            foreach (var mot in motsClesFrancais)
                if (Regex.IsMatch(code, $@"\b{mot}\b", RegexOptions.IgnoreCase)) scoreFrancais++;
            foreach (var mot in motsClesAnglais)
                if (Regex.IsMatch(code, $@"\b{mot}\b", RegexOptions.IgnoreCase)) scoreAnglais++;
            if (scoreFrancais > scoreAnglais) return !_estEnAnglais;
            if (scoreAnglais > scoreFrancais) return _estEnAnglais;
            return true;
        }

        /// <summary>Propose de traduire les mots-clés du code de l'éditeur dans la nouvelle langue.</summary>
        private void DemanderTraductionCode()
        {
            if (string.IsNullOrWhiteSpace(editeur.Text) || DetectorLangueCode(editeur.Text)) return;
            var result = MessageBox.Show(this, L("msg.traduireCode"), L("titre.langue"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;
            string codeTraduit = _estEnAnglais
                ? _interpreteur.TraduireVersAnglais(editeur.Text.Replace("\r\n", "\n"))
                : _interpreteur.TraduireVersFrancais(editeur.Text.Replace("\r\n", "\n"));
            // Remplacement en une seule action annulable (Ctrl+Z revient au code d'origine)
            editeur.TargetWholeDocument();
            editeur.ReplaceTarget(codeTraduit.Replace("\n", "\r\n"));
        }

        private void AfficherMessageConfirmation() => Notifier("✓ " + L("msg.langue"));

        // ══════════════════════════════════════════════════════════════════
        // Palette d'insertion (mêmes modèles que la version 2)
        // ══════════════════════════════════════════════════════════════════

        private string ModeleProcedure => _estEnAnglais
            ? "// Procedure: groups instructions under a name; it returns no value\n// Parameters are passed by value (E) unless marked E/S (by reference)\nProcedure ${1:Procedure_Name}(${2:param1} : integer)\n\t|\nEndProcedure\n"
            : "// Procédure : regroupe des instructions sous un nom ; elle ne renvoie pas de valeur\n// Les paramètres sont passés par valeur (E), sauf ceux marqués E/S (par référence)\nProcedure ${1:Nom_Procedure}(${2:param1} : entier)\n\t|\nFinProcedure\n";
        private string ModeleFonction => _estEnAnglais
            ? "// Function: receives parameters (copies, passed by value) and returns a result with Return\nFunction ${1:Function_Name}(${2:param1} : integer) : integer\n\t|\n\tReturn ${3:param1}\nEndFunction\n"
            : "// Fonction : reçoit des paramètres (des copies : passage par valeur) et renvoie un résultat avec Retourne\nFonction ${1:Nom_Fonction}(${2:param1} : entier) : entier\n\t|\n\tRetourne ${3:param1}\nFinFonction\n";

        private void btnEcrire_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("EcrireText"));
        private void btnLire_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("LireText"));
        private void btnAffectation_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("AffectationText"));
        private void btnSi_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("SiText"));
        private void btnSiSinon_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("SiSinonText"));
        private void btnTantQue_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("TantQueText"));
        private void btnRepeter_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("RepeterText"));

        private void btnPour_Click(object sender, EventArgs e)
        {
            string texte = GetTraduction("PourText");
            if (string.IsNullOrWhiteSpace(texte)) texte = "Pour i allant de 1 à N Faire\n    \nFinPour\n";
            // Les anciennes ressources écrivaient « Pour i <- 1 à N » : on utilise la forme « allant de »
            if (!_estEnAnglais) texte = Regex.Replace(texte, @"<\s*-\s*", "allant de ");
            InsererTexte(texte);
        }

        private void btnAbsolu_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("AbsoluText"));
        private void btnRacine_Click(object sender, EventArgs e) => InsererTexte(GetTraduction("RacineText"));
        private void btnCos_Click(object sender, EventArgs e) => InsererTexte("Cos(|)");
        private void btnSin_Click(object sender, EventArgs e) => InsererTexte("Sin(|)");
        private void btnTan_Click(object sender, EventArgs e) => InsererTexte("Tan(|)");
        private void btnMaximum_Click(object sender, EventArgs e) => InsererTexte(_estEnAnglais ? "Max(|, )" : "Maximum(|, )");
        private void btnMinimum_Click(object sender, EventArgs e) => InsererTexte(_estEnAnglais ? "Min(|, )" : "Minimum(|, )");
        private void btnPuissance_Click(object sender, EventArgs e) => InsererTexte(_estEnAnglais ? "Pow(|, )" : "Puissance(|, )");
        private void btnProcedure_Click(object sender, EventArgs e) => InsererTexte(ModeleProcedure);
        private void btnFonction_Click(object sender, EventArgs e) => InsererTexte(ModeleFonction);
    }
}
