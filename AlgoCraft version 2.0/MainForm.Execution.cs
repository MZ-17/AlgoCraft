using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using AlgoCraft.Core;
using AlgoCraft.Core.Diagnostics;

namespace AlgoCraft_version_2._0
{
    public partial class MainForm
    {
        // ══════════════════════════════════════════════════════════════════
        // Exécution en arrière-plan (étape 5 : l'interface ne gèle plus)
        // ══════════════════════════════════════════════════════════════════

        private Interpreteur _interpreteur;
        private CancellationTokenSource _ctsExecution;
        private Thread _threadExecution;
        private volatile bool _executionEnCours;
        private readonly System.Windows.Forms.Timer _minuterieAnalyse = new System.Windows.Forms.Timer { Interval = 450 };

        /// <summary>Pile du thread d'exécution : l'interpréteur est récursif (2 000 appels imbriqués autorisés).</summary>
        private const int TaillePileExecution = 256 * 1024 * 1024;

        /// <summary>
        /// Version 5 — fichier .agc de l'onglet actif (null s'il n'est pas enregistré) : « Importer » et les fonctions
        /// de fichiers (LireFichier…) travaillent dans son dossier.
        /// </summary>
        private string CheminActif => string.IsNullOrEmpty(currentFilePath) ? null : currentFilePath;

        private void InitialiserInterpreteur()
        {
            // Les sorties passent par des adaptateurs sans InvokeRequired : l'interpréteur les appelle directement
            // depuis le thread d'exécution, et la console affiche le texte par paquets (pas d'Invoke par ligne).
            _interpreteur = new Interpreteur(new SortieConsole(consoleExecution), new SortieErreurs(this), _estEnAnglais);
            _interpreteur.VariableDeclaree += nom => SurThreadInterface(() => AjouterVariable(nom));
            _interpreteur.StructureDeclaree += (nom, champs) => SurThreadInterface(() => AjouterStructure(nom, champs));
        }

        private void SurThreadInterface(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired) BeginInvoke(action); else action();
        }

        private void btnTester_Click(object sender, EventArgs e) => Executer();

        /// <summary>Exécute l'algorithme de l'éditeur sur un thread séparé (Lire se fait dans la console).</summary>
        private void Executer()
        {
            // En pause sur un point d'arrêt : F5 continue l'exécution
            if (_executionEnCours && _interpreteur.EnPause) { Reprendre(uneLigne: false); return; }
            if (_executionEnCours) return;
            string code = editeur.Text;
            if (string.IsNullOrWhiteSpace(code))
            {
                Notification.Afficher(this, L("msg.codeVide"), Notification.Genre.Avertissement);
                return;
            }

            ViderElementsDeclares();
            // Analyse en attente (frappe récente) : faite maintenant, sinon elle effacerait les erreurs d'exécution
            if (_minuterieAnalyse.Enabled) { _minuterieAnalyse.Stop(); AnalyserEnDirect(); }
            consoleExecution.Clear();
            ViderVariablesFinales();
            editeur.EffacerDiagnostics();
            panneauProblemes.Vider();
            AfficherPanneauBas(true);
            ongletsBas.Selectionner(_ongletConsole);

            _ctsExecution?.Dispose();
            _ctsExecution = new CancellationTokenSource();
            var jeton = _ctsExecution.Token;
            _interpreteur.ChangerLangue(_estEnAnglais);
            _interpreteur.CheminFichier = CheminActif;
            _interpreteur.ActiverModePasAPas(false, jeton);
            _interpreteur.DureeMaxSecondes = _prefs.DureeMaxExecution;
            _interpreteur.LecteurEntree = cible => consoleExecution.DemanderSaisie(TexteInvite(cible), jeton);
            _interpreteur.AttentePause = () => consoleExecution.DemanderSaisie(L("console.procedurePause"), jeton);
            ViderDessin();
            _interpreteur.RecopierSaisies = false;   // la console affiche elle-même « ▸ Valeur de x : 12 »
            var pointsArret = editeur.PointsArret;
            _interpreteur.DefinirPointsArret(pointsArret);

            consoleExecution.EcrireLigne($"▶ {string.Format(L("console.debut"), _fichierActif)}  ·  {DateTime.Now:HH:mm:ss}", ConsoleExecution.Genre.Info);
            if (pointsArret.Count > 0)
                consoleExecution.EcrireLigne("● " + string.Format(L("console.pointsArret"), pointsArret.Count), ConsoleExecution.Genre.Info);
            DefinirEtatExecution(true);

            var chrono = Stopwatch.StartNew();
            _threadExecution = new Thread(() =>
            {
                Exception echec = null;
                try { _interpreteur.Executer(code); }
                catch (Exception ex) { echec = ex; }
                chrono.Stop();
                try { SurThreadInterface(() => FinExecution(chrono.Elapsed, echec, jeton.IsCancellationRequested)); }
                catch (InvalidOperationException) { /* fenêtre fermée pendant l'exécution */ }
            }, TaillePileExecution)
            {
                IsBackground = true,
                Name = "AlgoCraft - exécution"
            };
            _threadExecution.Start();
        }

        /// <summary>Texte affiché devant la ligne de saisie (« Valeur de age : »), avec le motif d'un refus éventuel.</summary>
        private string TexteInvite(string cible)
        {
            const string refus = " — saisie refusée : ";
            int i = cible.IndexOf(refus, StringComparison.Ordinal);
            if (i >= 0)
            {
                string variable = cible.Substring(0, i);
                string motif = cible.Substring(i + refus.Length).Replace(". Réessayez", "");
                consoleExecution.EcrireLigne("  ⚠ " + motif, ConsoleExecution.Genre.Erreur);
                cible = variable;
            }
            return string.Format(L("console.saisie"), cible);
        }

        private void FinExecution(TimeSpan duree, Exception echec, bool arretDemande)
        {
            SortirPauseVisuel();
            DefinirEtatExecution(false);
            var diagnostics = _interpreteur.DerniersDiagnostics ?? Array.Empty<Diagnostic>();
            editeur.AfficherDiagnostics(diagnostics, messages: true);
            panneauProblemes.AfficherDiagnostics(diagnostics);
            var premiereErreur = diagnostics.FirstOrDefault(d => d.Gravite == Gravite.Erreur);
            if (echec == null) AfficherVariablesFinales();
            MontrerDessinSiBesoin();

            if (echec != null)
            {
                Journal.Erreur("Exécution", echec);
                consoleExecution.EcrireLigne("✖ " + string.Format(L("console.erreurInterne"), echec.Message), ConsoleExecution.Genre.Erreur);
                AfficherEtat(L("etat.erreurInterne"), false);
            }
            else if (arretDemande)
            {
                consoleExecution.EcrireLigne("■ " + L("console.arretee"), ConsoleExecution.Genre.Info);
                AfficherEtat(L("etat.arretee"), false);
            }
            else if (premiereErreur != null)
            {
                consoleExecution.EcrireLigne("✖ " + L("console.surErreur"), ConsoleExecution.Genre.Erreur);
                AfficherEtat(L("etat.surErreur"), false);
                if (premiereErreur.Position.EstConnue) editeur.AllerA(premiereErreur.Ligne, premiereErreur.Colonne);
            }
            else
            {
                consoleExecution.EcrireLigne("✓ " + string.Format(L("console.terminee"), FormaterDuree(duree)), ConsoleExecution.Genre.Succes);
                AfficherEtat(string.Format(L("etat.terminee"), FormaterDuree(duree)), false);
            }
        }

        private static string FormaterDuree(TimeSpan d) =>
            d.TotalSeconds < 1 ? $"{Math.Max(1, (int)d.TotalMilliseconds)} ms" : $"{d.TotalSeconds:0.00} s";

        private void arreterToolStripMenuItem_Click(object sender, EventArgs e) => ArreterExecution();

        private void ArreterExecution()
        {
            if (!_executionEnCours) return;
            try { _ctsExecution?.Cancel(); }
            catch (ObjectDisposedException) { }
            AfficherEtat(L("etat.arret"), true);
        }

        private void DefinirEtatExecution(bool enCours)
        {
            _executionEnCours = enCours;
            btnTester.Enabled = executerToolStripMenuItem.Enabled = !enCours;
            btnArreter.Enabled = arreterToolStripMenuItem.Enabled = enCours;
            btnPasAPas.Enabled = pasAPasToolStripMenuItem.Enabled = !enCours;
            var t = ThemeManager.Courant;
            barreEtat.BackColor = enCours ? t.BarreEtatExecution : t.FondBarre;
            Color texte = enCours ? Color.White : t.Texte;
            foreach (ToolStripItem item in barreEtat.Items) item.ForeColor = texte;
            AppliquerIcones(t);
            MettreAJourCompteurs();
            if (enCours) AfficherEtat(L("etat.execution"), true);
        }

        private void AfficherEtat(string texte, bool execution)
        {
            lblEtat.Text = texte;
            lblEtat.Image = PastilleEtat(execution ? Color.White : ThemeManager.Courant.Succes);
        }

        private void effacerConsoleToolStripMenuItem_Click(object sender, EventArgs e) => consoleExecution.Clear();

        /// <summary>Envoie les erreurs de l'interpréteur dans la console, en rouge (les avertissements en gris).</summary>
        private sealed class SortieErreurs
        {
            private readonly MainForm _f;
            public SortieErreurs(MainForm f) { _f = f; }

            public void AppendText(string texte)
            {
                if (string.IsNullOrWhiteSpace(texte)) return;
                bool avertissement = texte.StartsWith("Avertissement", StringComparison.OrdinalIgnoreCase);
                bool arret = _f._ctsExecution?.IsCancellationRequested == true;
                if (arret && !avertissement) return;   // « Exécution arrêtée » est écrit par FinExecution
                _f.consoleExecution.Ecrire((avertissement ? "⚠ " : "✖ ") + texte,
                    avertissement ? ConsoleExecution.Genre.Info : ConsoleExecution.Genre.Erreur);
            }

            public void Clear() { }
        }

        /// <summary>Sortie normale de l'algorithme (Ecrire) vers la console.</summary>
        private sealed class SortieConsole
        {
            private readonly ConsoleExecution _c;
            public SortieConsole(ConsoleExecution c) { _c = c; }
            public void AppendText(string texte) => _c.Ecrire(texte);
            /// <summary>Ne fait rien : la fenêtre efface la console elle-même avant de lancer l'exécution.</summary>
            public void Clear() { }
        }

        // ══════════════════════════════════════════════════════════════════
        // Analyse pendant la frappe
        // ══════════════════════════════════════════════════════════════════

        private void SurTexteModifie(object sender, EventArgs e)
        {
            if (!_chargementTexte && editeur.AnnotationsErreurs) editeur.AnnotationClearAll();
            DemanderAnalyse(_chargementTexte ? 0 : _minuterieAnalyse.Interval);
        }

        private void DemanderAnalyse(int delai)
        {
            _minuterieAnalyse.Stop();
            if (delai <= 0) { AnalyserEnDirect(); return; }
            _minuterieAnalyse.Interval = delai;
            _minuterieAnalyse.Start();
        }

        /// <summary>
        /// Analyse le code sans l'exécuter : erreurs soulignées, liste des problèmes, symboles pour l'autocomplétion
        /// et mise à jour du panneau de traduction.
        /// </summary>
        private ResultatAnalyse AnalyserEnDirect(bool forcer = false)
        {
            string code = editeur.Text;
            ResultatAnalyse r;
            try
            {
                r = Compilateur.Analyser(code, CheminActif);
            }
            catch (Exception ex)
            {
                Journal.Erreur("Analyse du code", ex);
                return null;
            }

            if ((_prefs.AnalyseEnDirect || forcer) && !_executionEnCours)
            {
                editeur.AfficherDiagnostics(r.Diagnostics, messages: forcer);
                panneauProblemes.AfficherDiagnostics(r.Diagnostics);
            }
            if (r.Programme != null) { editeur.DefinirProgramme(r.Programme); MettreAJourStructure(r.Programme); }
            panneauTraduction.CheminFichier = CheminActif;
            if (!splitEditeur.Panel2Collapsed) panneauTraduction.Traduire(code);
            return r;
        }

        /// <summary>F7 : vérifie l'algorithme sans l'exécuter et affiche le résultat.</summary>
        private void verifierToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _minuterieAnalyse.Stop();   // une analyse différée effacerait les messages affichés sous les lignes
            var r = AnalyserEnDirect(forcer: true);
            if (r == null) return;
            int erreurs = r.Erreurs.Count(), avert = r.Avertissements.Count();
            if (erreurs + avert > 0)
            {
                AfficherPanneauBas(true);
                ongletsBas.Selectionner(_ongletProblemes);
                var d = r.Erreurs.FirstOrDefault() ?? r.Avertissements.First();
                if (d.Position.EstConnue) editeur.AllerA(d.Ligne, d.Colonne);
            }
            Notifier(erreurs == 0 && avert == 0 ? "✓ " + L("msg.aucuneErreur") : string.Format(L("msg.problemes"), erreurs, avert));
        }

        // ══════════════════════════════════════════════════════════════════
        // Pas-à-pas, algorigramme, tableaux, partage
        // ══════════════════════════════════════════════════════════════════

        private void PasAPasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // En pause sur un point d'arrêt : F10 exécute la ligne et s'arrête sur la suivante
            if (_executionEnCours && _interpreteur.EnPause) { Reprendre(uneLigne: true); return; }
            if (_executionEnCours) return;
            string code = editeur.Text;
            if (string.IsNullOrWhiteSpace(code))
            {
                Notification.Afficher(this, L("msg.pasAPasVide"), Notification.Genre.Avertissement);
                return;
            }
            try
            {
                // FormPasAPas crée son propre interpréteur — pas de partage d'état
                var frm = new FormPasAPas(_estEnAnglais, code, consoleExecution.Sortie, editeur.PointsArret) { CheminFichier = CheminActif };
                frm.Show(this);
                frm.DemarrerExecution();
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, L("action.pasAPas"), ex);
            }
        }

        private void algorigrammeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string code = editeur.Text;
            if (string.IsNullOrWhiteSpace(code))
            {
                Notification.Afficher(this, L("msg.aucunAlgo"), Notification.Genre.Avertissement);
                return;
            }
            try
            {
                var frm = new FormAlgorigramme(code, 0.7f) { StartPosition = FormStartPosition.CenterParent, SourceCode = () => editeur.Text };
                // Version 5 : du diagramme vers le code — double-clic sur une forme = le curseur va sur sa ligne
                frm.LigneChoisie += ligne => { Activate(); editeur.AllerA(ligne, 1); editeur.Focus(); };
                frm.Show(this);
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, L("action.algorigramme"), ex);
            }
        }

        private void visualisationDesTableauxToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string code = editeur.Text;
            if (string.IsNullOrWhiteSpace(code))
            {
                Notification.Afficher(this, L("msg.aucunAlgo"), Notification.Genre.Avertissement);
                return;
            }
            try
            {
                new FormVisualisationTableaux(code).Show(this);
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, L("action.tableaux"), ex);
            }
        }

        private void partageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try { new FormPartage(editeur.Text).Show(this); }
            catch (Exception ex) { Journal.Signaler(this, L("action.partage"), ex); }
        }

        // ══════════════════════════════════════════════════════════════════
        // Traduction vers d'autres langages
        // ══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Traduit vers le langage demandé. Version 3 : la traduction s'affiche dans le panneau intégré
        /// (mise à jour en direct) ; la fenêtre séparée FormCodeTraduit reste accessible par le bouton ⧉ du panneau
        /// ou le menu Traduction › Ouvrir la traduction dans une fenêtre.
        /// </summary>
        private void TraduireEtAfficher(string langageCible)
        {
            panneauTraduction.Langage = langageCible;
            panneauTraduction.CheminFichier = CheminActif;
            AfficherPanneauTraduction(true);
            panneauTraduction.Traduire(editeur.Text);
        }

        private void langagePythonToolStripMenuItem_Click(object sender, EventArgs e) => TraduireEtAfficher("Python");
        private void langageCToolStripMenuItem_Click(object sender, EventArgs e) => TraduireEtAfficher("C");
        private void langageCToolStripMenuItem1_Click(object sender, EventArgs e) => TraduireEtAfficher("C++");
        private void langageCCToolStripMenuItem1_Click(object sender, EventArgs e) => TraduireEtAfficher("C#");
        private void langageJavaToolStripMenuItem_Click(object sender, EventArgs e) => TraduireEtAfficher("Java");
        private void langageJavaScriptToolStripMenuItem_Click(object sender, EventArgs e) => TraduireEtAfficher("JavaScript");

        private void cmbLangage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbLangage.SelectedItem is string l && l != panneauTraduction.Langage) TraduireEtAfficher(l);
        }

        private void CocherLangageTraduction()
        {
            var items = new Dictionary<string, ToolStripMenuItem>
            {
                ["Python"] = langagePythonToolStripMenuItem, ["C"] = langageCToolStripMenuItem,
                ["C++"] = langageCToolStripMenuItem1, ["C#"] = langageCCToolStripMenuItem1,
                ["Java"] = langageJavaToolStripMenuItem, ["JavaScript"] = langageJavaScriptToolStripMenuItem
            };
            foreach (var kv in items) kv.Value.Checked = kv.Key == panneauTraduction.Langage;
        }

        private void ouvrirTraductionFenetreToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string langage = panneauTraduction.Langage;
            OuvrirTraductionDansFenetre(langage, Compilation.TraductionComplete.Traduire(editeur.Text, langage));
        }

        private void OuvrirTraductionDansFenetre(string langage, string code)
        {
            if (string.IsNullOrWhiteSpace(editeur.Text))
            {
                Notification.Afficher(this, L("msg.aucunCodeTraduire"), Notification.Genre.Avertissement);
                return;
            }
            try
            {
                if (string.IsNullOrWhiteSpace(code)) code = Compilation.TraductionComplete.Traduire(editeur.Text, langage);
                new FormCodeTraduit(langage, code).Show(this);
            }
            catch (Exception ex)
            {
                Journal.Signaler(this, string.Format(L("action.traduction"), langage), ex);
            }
        }

        private void copierTraductionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AfficherPanneauTraduction(true);
            panneauTraduction.Copier();
        }

        private void enregistrerTraductionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AfficherPanneauTraduction(true);
            panneauTraduction.Enregistrer();
        }
    }
}
