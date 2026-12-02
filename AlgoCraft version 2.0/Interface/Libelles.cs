using System.Collections.Generic;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Textes de l'interface en français et en anglais (menu Langue).
    /// Les clés sont soit le nom du contrôle (« fichierToolStripMenuItem », « btnEcrire »…), soit une clé
    /// « domaine.nom » pour les messages. Une clé absente renvoie la clé elle-même (repérable à l'écran).
    /// </summary>
    public static class Libelles
    {
        /// <summary>Langue de l'interface.</summary>
        public static bool Anglais { get; set; }

        public static string T(string cle)
        {
            if (cle != null && _textes.TryGetValue(cle, out var t)) return Anglais ? t.en : t.fr;
            return cle;
        }

        public static bool Existe(string cle) => cle != null && _textes.ContainsKey(cle);

        /// <summary>Texte ponctuel donné directement dans les deux langues (fenêtres secondaires, messages construits avec des valeurs).</summary>
        public static string Tr(string fr, string en) => Anglais ? en : fr;

        private static readonly Dictionary<string, (string fr, string en)> _textes = new Dictionary<string, (string, string)>
        {
            // ── Menus ────────────────────────────────────────────────────
            ["fichierToolStripMenuItem"] = ("&Fichier", "&File"),
            ["nouveauFichierToolStripMenuItem"] = ("Nouveau fichier", "New file"),
            ["nouveauToolStripMenuItem"] = ("Nouveau projet…", "New project…"),
            ["ouvrirToolStripMenuItem"] = ("Ouvrir…", "Open…"),
            ["fichiersRecentsToolStripMenuItem"] = ("Fichiers récents", "Recent files"),
            ["ouvrirUnExempleToolStripMenuItem"] = ("Ouvrir un exemple", "Open an example"),
            ["enregistrerToolStripMenuItem"] = ("Enregistrer", "Save"),
            ["enregistrerSousToolStripMenuItem"] = ("Enregistrer sous…", "Save as…"),
            ["exporterToolStripMenuItem"] = ("Exporter", "Export"),
            ["exporterLeCodeVersUnFichierTexteToolStripMenuItem"] = ("Texte (.txt)…", "Text (.txt)…"),
            ["exporterEnFichierPDFToolStripMenuItem"] = ("PDF (.pdf)…", "PDF (.pdf)…"),
            ["exportLatexToolStripMenuItem"] = ("LaTeX (.tex)…", "LaTeX (.tex)…"),
            ["exportHtmlToolStripMenuItem"] = ("HTML autonome (.html)…", "Standalone HTML (.html)…"),
            ["quitterToolStripMenuItem"] = ("Quitter", "Exit"),

            ["editionToolStripMenuItem"] = ("É&dition", "&Edit"),
            ["annulerToolStripMenuItem"] = ("Annuler", "Undo"),
            ["retablirToolStripMenuItem"] = ("Rétablir", "Redo"),
            ["couperToolStripMenuItem"] = ("Couper", "Cut"),
            ["copierToolStripMenuItem"] = ("Copier", "Copy"),
            ["collerToolStripMenuItem"] = ("Coller", "Paste"),
            ["selctionnerToolStripMenuItem"] = ("Sélectionner tout", "Select all"),
            ["copierLigneCtrlCToolStripMenuItem"] = ("Copier la ligne", "Copy line"),
            ["couperLigneCtrlXToolStripMenuItem"] = ("Couper la ligne", "Cut line"),
            ["collerLigneCtrlVToolStripMenuItem"] = ("Coller au-dessus de la ligne", "Paste above line"),
            ["dupliquerLigneToolStripMenuItem"] = ("Dupliquer la ligne", "Duplicate line"),
            ["rechercherToolStripMenuItem"] = ("Rechercher…", "Find…"),
            ["remplacerToolStripMenuItem"] = ("Remplacer…", "Replace…"),
            ["allerALaLigneToolStripMenuItem"] = ("Aller à la ligne…", "Go to line…"),
            ["commenterToolStripMenuItem"] = ("Commenter / décommenter", "Toggle comment"),
            ["reindenterToolStripMenuItem"] = ("Formater le code", "Format code"),
            ["renommerToolStripMenuItem"] = ("Renommer…", "Rename…"),
            ["definitionToolStripMenuItem"] = ("Aller à la définition", "Go to definition"),
            ["corrigerToolStripMenuItem"] = ("Corriger l'erreur…", "Fix the error…"),
            ["motsClesAnglaisToolStripMenuItem"] = ("Mots-clés en anglais", "Keywords in English"),
            ["motsClesFrancaisToolStripMenuItem"] = ("Mots-clés en français", "Keywords in French"),

            ["executionToolStripMenuItem"] = ("E&xécution", "&Run"),
            ["executerToolStripMenuItem"] = ("Exécuter", "Run"),
            ["arreterToolStripMenuItem"] = ("Arrêter", "Stop"),
            ["pasAPasToolStripMenuItem"] = ("Exécution pas-à-pas", "Step-by-step execution"),
            ["verifierToolStripMenuItem"] = ("Vérifier sans exécuter", "Check without running"),
            ["pointArretToolStripMenuItem"] = ("Ajouter / retirer un point d'arrêt", "Toggle breakpoint"),
            ["supprimerPointsArretToolStripMenuItem"] = ("Supprimer tous les points d'arrêt", "Remove all breakpoints"),
            ["effacerConsoleToolStripMenuItem"] = ("Effacer la console", "Clear console"),

            ["traductionToolStripMenuItem"] = ("&Traduction", "&Translation"),
            ["ouvrirTraductionFenetreToolStripMenuItem"] = ("Ouvrir la traduction dans une fenêtre", "Open translation in a window"),
            ["copierTraductionToolStripMenuItem"] = ("Copier le code traduit", "Copy translated code"),
            ["enregistrerTraductionToolStripMenuItem"] = ("Enregistrer le code traduit…", "Save translated code…"),

            ["affichageToolStripMenuItem"] = ("&Affichage", "&View"),
            ["activerLeModeSombreToolStripMenuItem"] = ("Thème", "Theme"),
            ["whiteToolStripMenuItem"] = ("Clair", "Light"),
            ["BlackToolStripMenuItem"] = ("Sombre", "Dark"),
            ["blueNightToolStripMenuItem"] = ("Nuit bleue", "Blue night"),
            ["panneauLateralToolStripMenuItem"] = ("Panneau latéral", "Side panel"),
            ["panneauTraductionToolStripMenuItem"] = ("Panneau de traduction", "Translation panel"),
            ["panneauBasToolStripMenuItem"] = ("Console et problèmes", "Console and problems"),
            ["zoomAvantToolStripMenuItem"] = ("Agrandir le texte", "Zoom in"),
            ["zoomArriereToolStripMenuItem"] = ("Réduire le texte", "Zoom out"),
            ["zoomDefautToolStripMenuItem"] = ("Taille normale", "Reset zoom"),
            ["annotationsToolStripMenuItem"] = ("Messages d'erreur sous les lignes", "Error messages under lines"),
            ["analyseDirectToolStripMenuItem"] = ("Vérifier pendant la frappe", "Check while typing"),
            ["modePresentationToolStripMenuItem"] = ("Mode présentation", "Presentation mode"),
            ["pageAccueilToolStripMenuItem"] = ("Page d'accueil", "Start page"),
            ["miseAJourToolStripMenuItem"] = ("Rechercher des mises à jour…", "Check for updates…"),

            ["optionToolStripMenuItem"] = ("&Outils", "&Tools"),
            ["algorigrammeToolStripMenuItem"] = ("Algorigramme", "Flowchart"),
            ["visualisationDesTableauxToolStripMenuItem"] = ("Visualisation des tableaux", "Array visualization"),
            ["partageToolStripMenuItem"] = ("Partager le code…", "Share code…"),

            ["langueToolStripMenuItem"] = ("&Langue", "&Language"),
            ["françaisToolStripMenuItem"] = ("Français", "French"),
            ["anglaisToolStripMenuItem"] = ("Anglais", "English"),

            ["aideToolStripMenuItem"] = ("&Aide", "&Help"),
            ["aideBToolStripMenuItem1"] = ("Voir le site", "Visit the website"),
            ["manuelToolStripMenuItem"] = ("Manuel d'utilisation", "User manual"),
            ["telechargerToolStripMenuItem"] = ("Télécharger la dernière version", "Download the latest version"),
            ["contactToolStripMenuItem"] = ("Nous contacter", "Contact us"),
            ["raccourcisToolStripMenuItem"] = ("Raccourcis clavier", "Keyboard shortcuts"),
            ["grammaireToolStripMenuItem"] = ("Mémo du langage", "Language cheat sheet"),
            ["aProposAlgoCraftToolStripMenuItem"] = ("À propos d'AlgoCraft", "About AlgoCraft"),

            // ── Barre d'outils (texte et info-bulle) ─────────────────────
            ["btnNouveau.tip"] = ("Nouveau projet (Ctrl+Maj+N)", "New project (Ctrl+Shift+N)"),
            ["btnOuvrirFichier.tip"] = ("Ouvrir (Ctrl+O)", "Open (Ctrl+O)"),
            ["btnEnregistrer.tip"] = ("Enregistrer (Ctrl+S)", "Save (Ctrl+S)"),
            ["btnUndo.tip"] = ("Annuler (Ctrl+Z)", "Undo (Ctrl+Z)"),
            ["btnRedo.tip"] = ("Rétablir (Ctrl+Y)", "Redo (Ctrl+Y)"),
            ["btnTester"] = ("Exécuter", "Run"),
            ["btnTester.tip"] = ("Exécuter l'algorithme (F5)", "Run the algorithm (F5)"),
            ["btnArreter"] = ("Arrêter", "Stop"),
            ["btnArreter.tip"] = ("Arrêter l'exécution (Maj+F5)", "Stop execution (Shift+F5)"),
            ["btnPasAPas"] = ("Pas-à-pas", "Step"),
            ["btnPasAPas.tip"] = ("Exécution pas-à-pas (F10)", "Step-by-step execution (F10)"),
            ["btnVerifier.tip"] = ("Vérifier sans exécuter (F7)", "Check without running (F7)"),
            ["lblTraduireVers"] = ("Traduire en", "Translate to"),
            ["cmbLangage.tip"] = ("Langage de la traduction", "Translation language"),
            ["btnTraduction.tip"] = ("Afficher / masquer la traduction (Ctrl+T)", "Show / hide translation (Ctrl+T)"),
            ["btnAlgorigramme.tip"] = ("Algorigramme", "Flowchart"),
            ["btnTableaux.tip"] = ("Visualisation des tableaux", "Array visualization"),
            ["btnLangue"] = ("FR", "EN"),
            ["btnLangue.tip"] = ("Langue de l'interface et des mots-clés (Français / Anglais)", "Interface and keyword language (French / English)"),
            ["btnTheme.tip"] = ("Changer de thème (Clair, Sombre, Nuit bleue)", "Change theme (Light, Dark, Blue night)"),

            // ── Palette d'insertion ──────────────────────────────────────
            ["lblSectionInstructions"] = ("INSTRUCTIONS", "STATEMENTS"),
            ["lblSectionBoucles"] = ("BOUCLES", "LOOPS"),
            ["lblSectionRoutines"] = ("PROCÉDURES ET FONCTIONS", "PROCEDURES AND FUNCTIONS"),
            ["lblSectionMaths"] = ("FONCTIONS MATHÉMATIQUES", "MATH FUNCTIONS"),
            ["btnEcrire"] = ("Ecrire", "Print"),
            ["btnLire"] = ("Lire", "Read"),
            ["btnAffectation"] = ("Affectation", "Assignment"),
            ["btnSi"] = ("Si", "If"),
            ["btnSi_Sinon"] = ("Si…Sinon", "If…Else"),
            ["btnCommentaire"] = ("Commentaire", "Comment"),
            ["btnPour"] = ("Pour", "For"),
            ["btnTanque"] = ("Tant que", "While"),
            ["btnRepeter"] = ("Répéter", "Repeat"),
            ["btnProcedure"] = ("Procédure", "Procedure"),
            ["btnFonction"] = ("Fonction", "Function"),
            ["btnAbsolu"] = ("Absolu", "Abs"),
            ["btnCaree"] = ("Racine", "Sqrt"),
            ["btnPow"] = ("Puissance", "Power"),
            ["btnMAx"] = ("Maximum", "Max"),
            ["btnMin"] = ("Minimum", "Min"),
            ["btnCos"] = ("Cos", "Cos"),
            ["btnSin"] = ("Sin", "Sin"),
            ["btnTan"] = ("Tan", "Tan"),

            // ── Panneaux ─────────────────────────────────────────────────
            ["panneau.projet"] = ("Projet", "Project"),
            ["console.procedurePause"] = ("⏸ Pause — appuyez sur Entrée pour continuer", "⏸ Pause — press Enter to continue"),
            ["panneau.insertion"] = ("Insertion rapide", "Quick insert"),
            ["panneau.console"] = ("Console", "Console"),
            ["panneau.problemes"] = ("Problèmes", "Problems"),
            ["panneau.variables"] = ("Variables", "Variables"),
            ["msg.copie"] = ("Copié dans le presse-papiers", "Copied to the clipboard"),
            ["panneau.structure"] = ("Structure", "Outline"),
            ["variables.vide"] = ("Exécutez l'algorithme (F5) pour voir ici la valeur finale de chaque variable.", "Run the algorithm (F5) to see the final value of every variable here."),
            ["variables.nom"] = ("Variable", "Variable"),
            ["variables.type"] = ("Type", "Type"),
            ["variables.valeur"] = ("Valeur finale", "Final value"),
            ["msg.motsClesTraduits"] = ("Mots-clés traduits : {0}", "Keywords translated: {0}"),
            ["panneau.traduction"] = ("Traduction", "Translation"),
            ["panneau.aucunProbleme"] = ("Aucun problème détecté.", "No problems detected."),
            ["traduction.aJour"] = ("Traduction à jour", "Translation up to date"),
            ["traduction.erreurs"] = ("Corrigez l'algorithme pour obtenir la traduction ({0} erreur(s)).", "Fix the algorithm to get the translation ({0} error(s))."),
            ["traduction.vide"] = ("Écrivez un algorithme pour voir sa traduction.", "Write an algorithm to see its translation."),
            ["recherche.rechercher"] = ("Rechercher", "Find"),
            ["recherche.remplacerPar"] = ("Remplacer par", "Replace with"),
            ["recherche.remplacer"] = ("Remplacer", "Replace"),
            ["recherche.remplacerTout"] = ("Tout remplacer", "Replace all"),
            ["console.aideSaisie"] = ("Entrée : valider · Échap : annuler", "Enter: confirm · Esc: cancel"),

            // ── Menus contextuels et dynamiques ──────────────────────────
            ["menu.couper"] = ("Couper", "Cut"),
            ["menu.copier"] = ("Copier", "Copy"),
            ["menu.coller"] = ("Coller", "Paste"),
            ["menu.commenter"] = ("Commenter / décommenter", "Toggle comment"),
            ["menu.reindenter"] = ("Formater le code", "Format code"),
            ["menu.executer"] = ("Exécuter (F5)", "Run (F5)"),
            ["menu.selectionTout"] = ("Sélectionner tout", "Select all"),
            ["menu.aucunRecent"] = ("(aucun fichier récent)", "(no recent files)"),
            ["menu.viderRecents"] = ("Vider la liste", "Clear list"),
            ["menu.niveauLycee"] = ("Niveau lycée", "High-school level"),
            ["menu.exemplesFichiers"] = ("Exemples fournis", "Bundled examples"),
            ["menu.fermerFichier"] = ("Fermer ce fichier (Ctrl+W)", "Close this file (Ctrl+W)"),
            ["menu.fermerAutres"] = ("Fermer les autres fichiers", "Close other files"),
            ["menu.copierChemin"] = ("Copier le chemin du fichier", "Copy file path"),
            ["menu.ouvrirDossier"] = ("Afficher dans l'Explorateur", "Show in Explorer"),
            ["info.nonEnregistre"] = ("Fichier non enregistré", "Unsaved file"),
            ["bouton.effacer"] = ("Effacer", "Clear"),
            ["menu.pasAPas"] = ("Pas-à-pas", "Step by step"),
            ["menu.algorigramme"] = ("Algorigramme", "Flowchart"),
            ["menu.tableaux"] = ("Visualisation", "Visualization"),
            ["menu.traduction"] = ("Traduction", "Translation"),

            // ── Version 4 : débogage, correctifs, récupération, présentation, mises à jour ─
            ["btnTester.continuer"] = ("Continuer", "Continue"),
            ["btnTester.continuer.tip"] = ("Continuer jusqu'au prochain point d'arrêt (F5)", "Continue to the next breakpoint (F5)"),
            ["btnPasAPas.suivant"] = ("Ligne suivante", "Next line"),
            ["btnPasAPas.suivant.tip"] = ("Exécuter cette ligne et s'arrêter sur la suivante (F10)", "Run this line and stop on the next one (F10)"),
            ["etat.pause"] = ("En pause ligne {0}  ·  F5 continuer  ·  F10 ligne suivante  ·  Maj+F5 arrêter", "Paused at line {0}  ·  F5 continue  ·  F10 next line  ·  Shift+F5 stop"),
            ["console.pause"] = ("Pause ligne {0} : {1}", "Paused at line {0}: {1}"),
            ["console.pointsArret"] = ("{0} point(s) d'arrêt : l'exécution s'y arrêtera (F5 continuer, F10 ligne suivante).", "{0} breakpoint(s): execution will pause there (F5 continue, F10 next line)."),
            ["etat.pointsArret"] = ("{0} point(s) d'arrêt", "{0} breakpoint(s)"),
            ["etat.pointsArret.tip"] = ("Clic : supprimer tous les points d'arrêt", "Click: remove all breakpoints"),
            ["variables.actuelle"] = ("Valeur actuelle", "Current value"),
            ["msg.correctifApplique"] = ("Corrigé : {0} (Ctrl+Z pour annuler)", "Fixed: {0} (Ctrl+Z to undo)"),
            ["msg.correctifPerime"] = ("Le code a changé : relancez la vérification (F7) pour obtenir une correction à jour.", "The code has changed: run the check again (F7) to get an up-to-date fix."),
            ["recuperation.titre"] = ("Récupération", "Recovery"),
            ["recuperation.message"] = ("AlgoCraft ne s'est pas fermé normalement la dernière fois.\n\n{0} fichier(s) non enregistré(s) peuvent être récupérés :\n{1}\n\nLes rouvrir maintenant ?", "AlgoCraft did not close normally last time.\n\n{0} unsaved file(s) can be recovered:\n{1}\n\nReopen them now?"),
            ["recuperation.fait"] = ("{0} fichier(s) récupéré(s) : pensez à les enregistrer.", "{0} file(s) recovered: remember to save them."),
            ["presentation.on"] = ("Mode présentation : F11 ou Échap pour revenir", "Presentation mode: F11 or Esc to exit"),
            ["presentation.off"] = ("Mode présentation désactivé", "Presentation mode off"),
            ["maj.titre"] = ("Mises à jour", "Updates"),
            ["maj.recherche"] = ("Recherche d'une nouvelle version…", "Checking for a new version…"),
            ["maj.erreur"] = ("Impossible de vérifier les mises à jour (pas de connexion, ou GitHub ne répond pas).", "Unable to check for updates (no connection, or GitHub is not responding)."),
            ["maj.aJour"] = ("Vous avez la dernière version d'AlgoCraft ({0}).", "You have the latest version of AlgoCraft ({0})."),
            ["maj.disponible"] = ("Version {0} disponible", "Version {0} available"),

            // ── Barre d'état ─────────────────────────────────────────────
            ["etat.pret"] = ("Prêt", "Ready"),
            ["etat.execution"] = ("Exécution en cours…", "Running…"),
            ["etat.saisie"] = ("En attente d'une saisie dans la console…", "Waiting for input in the console…"),
            ["etat.arret"] = ("Arrêt demandé…", "Stopping…"),
            ["etat.arretee"] = ("Exécution arrêtée", "Execution stopped"),
            ["etat.terminee"] = ("Exécution terminée en {0}", "Finished in {0}"),
            ["etat.surErreur"] = ("Exécution interrompue par une erreur", "Execution stopped on an error"),
            ["etat.erreurInterne"] = ("Erreur interne (voir le journal)", "Internal error (see log)"),
            ["etat.position"] = ("Ln {0}, Col {1}", "Ln {0}, Col {1}"),
            ["etat.selection"] = ("sélectionnés", "selected"),
            ["etat.erreur"] = ("erreur", "error"),
            ["etat.erreurs"] = ("erreurs", "errors"),
            ["etat.avertissement"] = ("avertissement", "warning"),
            ["etat.avertissements"] = ("avertissements", "warnings"),
            ["etat.francais"] = ("Français", "French"),
            ["etat.anglais"] = ("Anglais", "English"),

            // ── Console ──────────────────────────────────────────────────
            ["console.debut"] = ("Exécution de « {0} »", "Running “{0}”"),
            ["console.saisie"] = ("Valeur de {0} :", "Value of {0}:"),
            ["console.terminee"] = ("Exécution terminée en {0}.", "Finished in {0}."),
            ["console.arretee"] = ("Exécution arrêtée.", "Execution stopped."),
            ["console.surErreur"] = ("L'exécution s'est arrêtée sur une erreur (détails dans Problèmes et dans le code).", "Execution stopped on an error (details in Problems and in the code)."),
            ["console.erreurInterne"] = ("Erreur interne d'AlgoCraft : {0}", "AlgoCraft internal error: {0}"),

            // ── Messages ─────────────────────────────────────────────────
            ["msg.codeVide"] = ("Le code est vide !", "The code is empty!"),
            ["msg.aucunAlgo"] = ("Aucun algorithme à afficher !", "No algorithm to display!"),
            ["msg.aucunCodeExport"] = ("Aucun code à exporter !", "No code to export!"),
            ["msg.aucunCodeTraduire"] = ("Aucun code à traduire !", "No code to translate!"),
            ["msg.pasAPasVide"] = ("Le code est vide. Écrivez un algorithme avant de lancer l'exécution pas-à-pas.", "The code is empty. Write an algorithm before starting step-by-step execution."),
            ["msg.enregistrerModifs"] = ("Enregistrer les modifications de « {0} » ?", "Save changes to “{0}”?"),
            ["msg.fichierExiste"] = ("Le fichier {0} existe déjà. Voulez-vous le remplacer ?", "File {0} already exists. Replace it?"),
            ["msg.ouvert"] = ("« {0} » ouvert", "“{0}” opened"),
            ["msg.enregistre"] = ("« {0} » enregistré", "“{0}” saved"),
            ["msg.exporte"] = ("Exporté : {0}", "Exported: {0}"),
            ["msg.exporteOuvrir"] = ("Fichier exporté :\n{0}\n\nL'ouvrir maintenant ?", "File exported:\n{0}\n\nOpen it now?"),
            ["msg.aucuneErreur"] = ("Aucune erreur : l'algorithme est prêt à être exécuté.", "No errors: the algorithm is ready to run."),
            ["msg.problemes"] = ("{0} erreur(s), {1} avertissement(s) — voir Problèmes", "{0} error(s), {1} warning(s) — see Problems"),
            ["msg.theme"] = ("Thème : {0}", "Theme: {0}"),
            ["msg.langue"] = ("Interface en français", "Interface in English"),
            ["msg.traduireCode"] = ("Voulez-vous aussi traduire les mots-clés du code en français ?", "Do you also want to translate the code keywords into English?"),
            ["msg.allerLigne"] = ("Numéro de ligne (1 à {0}) :", "Line number (1 to {0}):"),

            // ── Titres de fenêtres ───────────────────────────────────────
            ["titre.attention"] = ("Attention", "Warning"),
            ["titre.ouvrir"] = ("Ouvrir un algorithme", "Open an algorithm"),
            ["titre.enregistrerSous"] = ("Enregistrer l'algorithme", "Save the algorithm"),
            ["titre.fichierExiste"] = ("Fichier existant", "Existing file"),
            ["titre.exportPdf"] = ("Exporter en PDF", "Export to PDF"),
            ["titre.exportLatex"] = ("Exporter en LaTeX", "Export to LaTeX"),
            ["titre.exportHtml"] = ("Exporter en HTML autonome", "Export to standalone HTML"),
            ["titre.exportTexte"] = ("Exporter vers fichier texte", "Export to text file"),
            ["titre.allerLigne"] = ("Aller à la ligne", "Go to line"),
            ["titre.raccourcis"] = ("Raccourcis clavier", "Keyboard shortcuts"),
            ["titre.langue"] = ("Langue", "Language"),

            // ── Actions (messages d'erreur « X a échoué ») ───────────────
            ["action.ouvrir"] = ("L'ouverture de « {0} »", "Opening “{0}”"),
            ["action.enregistrer"] = ("L'enregistrement de « {0} »", "Saving “{0}”"),
            ["action.pasAPas"] = ("L'ouverture de la fenêtre pas-à-pas", "Opening the step-by-step window"),
            ["action.algorigramme"] = ("L'affichage de l'algorigramme", "Displaying the flowchart"),
            ["action.tableaux"] = ("La visualisation des tableaux", "Array visualization"),
            ["action.partage"] = ("Le partage", "Sharing"),
            ["action.traduction"] = ("La traduction en {0}", "Translation to {0}"),
            ["action.aideEnLigne"] = ("L'ouverture de l'aide en ligne", "Opening online help"),

            // ── Aide ─────────────────────────────────────────────────────
            ["aide.raccourcis"] = (
                "Exécution\n" +
                "  F5  Exécuter / continuer        Maj+F5  Arrêter\n" +
                "  F10  Pas-à-pas / ligne suivante       F7  Vérifier sans exécuter\n" +
                "  F9  Point d'arrêt (ou clic dans la marge)     Ctrl+Maj+F9  Les supprimer\n\n" +
                "Fichiers\n" +
                "  Ctrl+N  Nouveau fichier     Ctrl+O  Ouvrir\n" +
                "  Ctrl+S  Enregistrer          Ctrl+W  Fermer le fichier\n" +
                "  Ctrl+Tab  Fichier suivant\n\n" +
                "Édition\n" +
                "  Ctrl+F  Rechercher     Ctrl+H  Remplacer     Ctrl+G  Aller à la ligne\n" +
                "  Ctrl+K ou Ctrl+/  Commenter     Ctrl+D  Dupliquer la ligne\n" +
                "  Ctrl+Maj+K  Supprimer la ligne     Ctrl+Espace  Suggestions\n" +
                "  Ctrl+Maj+F  Formater le code     Alt+glisser  Sélection rectangulaire\n" +
                "  Ctrl+.  Corriger l'erreur     F2  Renommer     F12 ou Ctrl+clic  Aller à la définition\n\n" +
                "Affichage\n" +
                "  Ctrl+molette ou Ctrl+/−  Taille du texte     Ctrl+0  Taille normale\n" +
                "  Ctrl+B  Panneau latéral     Ctrl+T  Traduction     Ctrl+J  Console\n" +
                "  F11  Mode présentation",
                "Run\n" +
                "  F5  Run / continue        Shift+F5  Stop\n" +
                "  F10  Step by step / next line       F7  Check without running\n" +
                "  F9  Breakpoint (or click in the margin)     Ctrl+Shift+F9  Remove all\n\n" +
                "Files\n" +
                "  Ctrl+N  New file     Ctrl+O  Open\n" +
                "  Ctrl+S  Save          Ctrl+W  Close file\n" +
                "  Ctrl+Tab  Next file\n\n" +
                "Editing\n" +
                "  Ctrl+F  Find     Ctrl+H  Replace     Ctrl+G  Go to line\n" +
                "  Ctrl+K or Ctrl+/  Toggle comment     Ctrl+D  Duplicate line\n" +
                "  Ctrl+Shift+K  Delete line     Ctrl+Space  Suggestions\n" +
                "  Ctrl+Shift+F  Format code     Alt+drag  Rectangular selection\n" +
                "  Ctrl+.  Fix the error     F2  Rename     F12 or Ctrl+click  Go to definition\n\n" +
                "View\n" +
                "  Ctrl+wheel or Ctrl+/−  Text size     Ctrl+0  Reset size\n" +
                "  Ctrl+B  Side panel     Ctrl+T  Translation     Ctrl+J  Console\n" +
                "  F11  Presentation mode"),
            ["aide.memoNom"] = ("Mémo du langage.agc", "Language cheat sheet.agc"),
            ["aide.memo"] = (MemoFr, MemoEn),
        };

        /// <summary>Mémo du langage : un algorithme complet et commenté, exécutable tel quel (F5).</summary>
        private const string MemoFr =
@"// ════════════════════════════════════════════════════════════
//  MÉMO DU LANGAGE ALGOCRAFT — cet algorithme s'exécute (F5)
//  Majuscules et accents ne comptent pas : Ecrire = écrire.
//  Mots-clés anglais acceptés : Print, If, For, While…
//  Manuel complet : menu Aide › Manuel utilisateur (F1)
// ════════════════════════════════════════════════════════════
Algorithme Memo

Constantes
    N = 5                             // valeur fixe, ne change jamais

Variables
    i, somme : entier                 // nombres entiers
    moyenne : reel                    // nombre à virgule
    nom : chaine                      // texte
    trouve : booleen                  // Vrai ou Faux
    t : tableau[N] de entier          // N cases, indices de 0 à N-1

Debut
    // Affectation (<-) et affichage
    nom <- ""AlgoCraft""
    Ecrire(""Bonjour "", nom)

    // Boucle Pour (pas facultatif : Pour i de 10 à 1 pas -1)
    Pour i allant de 0 à N - 1 Faire
        t[i] <- i * i
    FinPour

    // Boucle Pour Chaque : parcourt chaque case d'un tableau (ou chaque lettre d'un texte)
    somme <- 0
    Pour Chaque i Dans t Faire
        somme <- somme + i
    FinPour

    // Condition
    Si somme > 20 Alors
        Ecrire(""Somme des carrés = "", somme)
    SinonSi somme = 0 Alors
        Ecrire(""Somme nulle"")
    Sinon
        Ecrire(""Petite somme : "", somme)
    FinSi

    // Boucle Tant que (condition testée avant chaque tour)
    i <- 0
    TantQue i < N Faire
        i <- i + 1
    FinTantQue

    // Répéter … Jusqu'à (au moins un tour)
    i <- 0
    Repeter
        i <- i + 1
    Jusqu'à i >= 3

    // Répéter n Fois (nombre de tours connu, sans compteur)
    Repeter 3 Fois
        Ecrire(""*"")
    FinRepeter

    // Sortir (quitte la boucle) et Continuer (passe au tour suivant)
    Pour i allant de 1 à 10 Faire
        Si EstPair(i) Alors
            Continuer
        FinSi
        Si i > 5 Alors
            Sortir
        FinSi
        Ecrire(""impair : "", i)
    FinPour

    // Opérateurs : + - * /  div  mod  ^  ET OU NON  = <> < > <= >=
    moyenne <- somme / N
    trouve <- (somme mod 2 = 0) ET NON (moyenne < 1)
    Ecrire(""Moyenne : "", moyenne, "" — pair : "", trouve)

    // Fonctions intégrées (nombres) : Racine, Puissance, Absolu, Arrondi, Ent, Plafond,
    // Maximum, Minimum, Alea, AleaEntre, EstPair, EstImpair, Pi, Cos, Sin…
    Ecrire(""Racine(16) = "", Racine(16), "" ; Maximum = "", Maximum(3, 9, 4), "" ; Plafond(2.1) = "", Plafond(2.1))

    // Fonctions intégrées (textes) : Longueur, Majuscule, Minuscule, SousChaine, Position,
    // Contient, Remplacer, Inverser, SansEspaces, CodeCar, Car, EnEntier, EnReel, EnChaine
    Ecrire(Majuscule(nom), "" "", Longueur(nom), "" "", Inverser(""abc""), "" "", Contient(nom, ""Craft""))

    // Version 4.12 — comme AlgoBox. Statistiques sur un tableau (entier ou partie début..fin) :
    // Somme, Moyenne, Variance, EcartType, Mediane, Quartile1, Quartile3, MinTableau, MaxTableau, PosMin, PosMax
    Ecrire(""Moyenne de t : "", Moyenne(t), "" ; médiane des cases 0 à 2 : "", Mediane(t, 0, 2))
    // Arithmétique et probabilités : Pgcd, Ppcm, EstPremier, Factorielle, CoeffBinomial, LoiBinomiale,
    // LoiNormaleCR, LoiNormale, InverseLoiNormaleCR, InverseLoiNormale ; trigonométrie : Acos, Asin, Atan
    Ecrire(""Pgcd(84, 36) = "", Pgcd(84, 36), "" ; P(X < 1,96) = "", Arrondi(LoiNormaleCR(1.96), 3))
    // Dessin dans l'onglet Graphique, et pause (procédures) : TracerPoint, TracerSegment, EffacerDessin, Pause
    TracerSegment(0, 0, 3, 2, ""rouge"")

    // Appels de fonction et de procédure
    Ecrire(""Carré de 7 : "", Carre(7))
    Afficher3Etoiles()

    // Saisie : Lire(nom) — la valeur se tape dans la console
Fin

// Fonction : renvoie une valeur avec Retourne
Fonction Carre(x : entier) : entier
    Retourne x * x
FinFonction

// Procédure : ne renvoie rien
Procedure Afficher3Etoiles()
    Ecrire(""* * *"")
FinProcedure
";

        /// <summary>Le même mémo, entièrement en anglais (mots-clés, commentaires, textes).</summary>
        private const string MemoEn =
@"// ════════════════════════════════════════════════════════════
//  ALGOCRAFT LANGUAGE CHEAT SHEET — this algorithm runs (F5)
//  Upper case and accents do not matter: Print = print.
//  French keywords are accepted too: Ecrire, Si, Pour, TantQue…
//  Full manual: Help menu › User manual (F1)
// ════════════════════════════════════════════════════════════
Algorithm CheatSheet

Constants
    N = 5                             // fixed value, never changes

Variables
    i, total : integer                // whole numbers
    average : real                    // decimal number
    name : string                     // text
    found : boolean                   // True or False
    t : array[N] of integer           // N cells, indices from 0 to N-1

Begin
    // Assignment (<-) and display
    name <- ""AlgoCraft""
    Print(""Hello "", name)

    // For loop (step is optional: For i from 10 to 1 step -1)
    For i from 0 to N - 1 Do
        t[i] <- i * i
    EndFor

    // For Each loop: goes through every cell of an array (or every letter of a text)
    total <- 0
    For Each i In t Do
        total <- total + i
    EndFor

    // Condition
    If total > 20 Then
        Print(""Sum of squares = "", total)
    ElseIf total = 0 Then
        Print(""Sum is zero"")
    Else
        Print(""Small sum: "", total)
    EndIf

    // While loop (condition checked before each round)
    i <- 0
    While i < N Do
        i <- i + 1
    EndWhile

    // Repeat … Until (at least one round)
    i <- 0
    Repeat
        i <- i + 1
    Until i >= 3

    // Repeat n Times (known number of rounds, no counter)
    Repeat 3 Times
        Print(""*"")
    EndRepeat

    // Break (leaves the loop) and Continue (goes to the next round)
    For i from 1 to 10 Do
        If IsEven(i) Then
            Continue
        EndIf
        If i > 5 Then
            Break
        EndIf
        Print(""odd: "", i)
    EndFor

    // Operators: + - * /  div  mod  ^  AND OR NOT  = <> < > <= >=
    average <- total / N
    found <- (total mod 2 = 0) AND NOT (average < 1)
    Print(""Average: "", average, "" — even: "", found)

    // Built-in functions (numbers): Sqrt, Pow, Abs, Round, Floor, Ceil,
    // Max, Min, Random, RandomBetween, IsEven, IsOdd, Pi, Cos, Sin…
    Print(""Sqrt(16) = "", Sqrt(16), "" ; Max = "", Max(3, 9, 4), "" ; Ceil(2.1) = "", Ceil(2.1))

    // Built-in functions (texts): Length, Upper, Lower, Substring, IndexOf,
    // Contains, Replace, Reverse, Trim, Ord, Chr, ToInt, ToFloat, ToString
    Print(Upper(name), "" "", Length(name), "" "", Reverse(""abc""), "" "", Contains(name, ""Craft""))

    // Version 4.12 — like AlgoBox. Statistics on an array (whole, or cells start..end):
    // Sum, Mean, Variance, StdDev, Median, Quartile1, Quartile3, ArrayMin, ArrayMax, ArgMin, ArgMax
    Print(""Mean of t: "", Mean(t), "" ; median of cells 0 to 2: "", Median(t, 0, 2))
    // Arithmetic and probability: Gcd, Lcm, IsPrime, Factorial, Binomial, BinomialPdf,
    // StdNormalCdf, NormalCdf, InvStdNormal, InvNormal ; trigonometry: Acos, Asin, Atan
    Print(""Gcd(84, 36) = "", Gcd(84, 36), "" ; P(X < 1.96) = "", Round(StdNormalCdf(1.96), 3))
    // Drawing in the Graph tab, and pause (procedures): DrawPoint, DrawSegment, ClearDrawing, Pause
    DrawSegment(0, 0, 3, 2, ""red"")

    // Calling a function and a procedure
    Print(""Square of 7: "", Square(7))
    PrintThreeStars()

    // Input: Read(name) — type the value in the console
End

// Function: returns a value with Return
Function Square(x : integer) : integer
    Return x * x
EndFunction

// Procedure: returns nothing
Procedure PrintThreeStars()
    Print(""* * *"")
EndProcedure
";
    }
}
