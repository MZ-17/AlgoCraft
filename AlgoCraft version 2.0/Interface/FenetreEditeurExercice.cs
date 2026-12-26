using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlgoCraft.Core.Outils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — mode professeur : créer ou modifier un exercice corrigé (.agcexo) sans écrire le fichier à la main.
    /// Titre, énoncé, indices, exigences, tests (visibles ou cachés), code de départ ; une solution de référence permet
    /// de calculer les sorties attendues et de vérifier que l'exercice est bien construit (elle doit obtenir 20 / 20).
    /// La solution est enregistrée à part (« nom.solution.agc »), elle n'est jamais dans le fichier distribué aux élèves.
    /// </summary>
    public sealed class FenetreEditeurExercice : Form
    {
        private readonly Preferences _prefs;
        private readonly TextBox _titre = new TextBox(), _enonce = new TextBox(), _indices = new TextBox();
        private readonly CheckedListBox _exigences = new CheckedListBox();
        private readonly DataGridView _tests = new DataGridView();
        private readonly EditeurCode _modele = new EditeurCode(), _solution = new EditeurCode();
        private readonly Label _etat = new Label();
        private readonly ListView _verification = new ListView();
        private string _chemin;
        private bool _modifie;

        private static string T(string fr, string en) => Libelles.Tr(fr, en);

        public FenetreEditeurExercice(Preferences prefs, string chemin = null)
        {
            _prefs = prefs;
            Construire();
            if (chemin != null) Charger(chemin); else Nouveau();
        }

        // ══════════════════════════════════════════════════════════════════
        // Interface
        // ══════════════════════════════════════════════════════════════════

        private void Construire()
        {
            Size = new Size(1180, 800);
            MinimumSize = new Size(860, 560);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;
            Adaptatif.Activer(this);

            // Barre d'actions
            var barre = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(10, 8, 10, 4), WrapContents = false, AutoScroll = true };
            Button B(string texte, Action a, bool accent = false)
            {
                var b = new Button { Text = texte, AutoSize = true, Height = 30, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 6, 0), Cursor = Cursors.Hand, Padding = new Padding(8, 0, 8, 0) };
                if (accent) b.Font = new Font("Segoe UI Semibold", 9.5f);
                b.Click += (s, e) => a();
                barre.Controls.Add(b);
                return b;
            }
            B(T("Nouveau", "New"), () => { if (Confirmer()) Nouveau(); });
            B(T("Ouvrir…", "Open…"), () => { if (Confirmer()) Ouvrir(); });
            B(T("Enregistrer", "Save"), () => Enregistrer(false), true);
            B(T("Enregistrer sous…", "Save as…"), () => Enregistrer(true));
            barre.Controls.Add(new Label { Width = 18 });
            B(T("Calculer les sorties avec la solution", "Compute outputs from the solution"), () => _ = CalculerSorties());
            B(T("Vérifier avec la solution", "Check with the solution"), () => _ = Verifier(), true);
            B(T("Essayer comme un élève", "Try as a student"), Essayer);

            // Colonne de gauche : description de l'exercice
            Label Titre(string t) => new Label { Text = t, Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI Semibold", 9.5f), Padding = new Padding(0, 6, 0, 0) };
            _titre.Dock = DockStyle.Top; _titre.Font = new Font("Segoe UI", 11f);
            _enonce.Dock = DockStyle.Top; _enonce.Multiline = true; _enonce.Height = 170; _enonce.ScrollBars = ScrollBars.Vertical; _enonce.AcceptsReturn = true;
            _indices.Dock = DockStyle.Top; _indices.Multiline = true; _indices.Height = 90; _indices.ScrollBars = ScrollBars.Vertical; _indices.AcceptsReturn = true;
            _exigences.Dock = DockStyle.Fill; _exigences.CheckOnClick = true; _exigences.BorderStyle = BorderStyle.None;
            foreach (var e in Exercice.ExigencesConnues) _exigences.Items.Add(new ElementExigence(e));
            var gauche = new Panel { Dock = DockStyle.Left, Width = 400, Padding = new Padding(12, 4, 12, 12) };
            gauche.Controls.Add(_exigences);
            gauche.Controls.Add(Titre(T("Exigences (constructions imposées)", "Requirements (required constructs)")));
            gauche.Controls.Add(_indices);
            gauche.Controls.Add(Titre(T("Indices (un par ligne, dévoilés dans l'ordre)", "Hints (one per line, revealed in order)")));
            gauche.Controls.Add(_enonce);
            gauche.Controls.Add(Titre(T("Énoncé", "Statement")));
            gauche.Controls.Add(_titre);
            gauche.Controls.Add(Titre(T("Titre", "Title")));

            // Tests
            _tests.Dock = DockStyle.Fill;
            _tests.AllowUserToAddRows = true;
            _tests.AllowUserToDeleteRows = true;
            _tests.RowHeadersWidth = 28;
            _tests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _tests.BorderStyle = BorderStyle.None;
            _tests.Columns.Add(new DataGridViewTextBoxColumn { Name = "entrees", HeaderText = T("Saisies (séparées par « | »)", "Inputs (separated by “|”)"), FillWeight = 40 });
            _tests.Columns.Add(new DataGridViewTextBoxColumn { Name = "sortie", HeaderText = T("Sortie attendue (lignes séparées par « | »)", "Expected output (lines separated by “|”)"), FillWeight = 50 });
            _tests.Columns.Add(new DataGridViewCheckBoxColumn { Name = "cache", HeaderText = T("Caché", "Hidden"), FillWeight = 10 });
            _tests.CellValueChanged += (s, e) => _modifie = true;
            _tests.UserDeletedRow += (s, e) => _modifie = true;
            var zoneTests = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 12, 4) };
            zoneTests.Controls.Add(_tests);
            zoneTests.Controls.Add(new Label
            {
                Text = T("Tests — un test caché compte dans la note sans que l'élève voie ses valeurs. Laissez la sortie vide puis « Calculer les sorties » pour la remplir à partir de la solution.",
                         "Tests — a hidden test counts in the mark without the student seeing its values. Leave the output empty then “Compute outputs” to fill it from the solution."),
                Dock = DockStyle.Top, Height = 40, Tag = "secondaire"
            });

            // Code de départ, solution, vérification
            var onglets = new TabControl { Dock = DockStyle.Fill };
            var pModele = new TabPage(T("Code de départ (donné à l'élève)", "Starter code (given to the student)"));
            _modele.Dock = DockStyle.Fill; pModele.Controls.Add(_modele);
            var pSolution = new TabPage(T("Solution de référence (gardée par le professeur)", "Reference solution (kept by the teacher)"));
            _solution.Dock = DockStyle.Fill; pSolution.Controls.Add(_solution);
            var pVerif = new TabPage(T("Vérification", "Check"));
            _verification.Dock = DockStyle.Fill; _verification.View = View.Details; _verification.FullRowSelect = true; _verification.BorderStyle = BorderStyle.None;
            _verification.Columns.Add(T("Élément", "Item"), 180); _verification.Columns.Add(T("Résultat", "Result"), 80); _verification.Columns.Add(T("Détail", "Details"), 560);
            pVerif.Controls.Add(_verification);
            onglets.TabPages.AddRange(new[] { pModele, pSolution, pVerif });
            _modele.TextChanged += (s, e) => _modifie = true;
            _solution.TextChanged += (s, e) => _modifie = true;

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            split.Panel1.Controls.Add(zoneTests);
            split.Panel2.Controls.Add(onglets);
            split.Panel2.Padding = new Padding(8, 0, 12, 0);

            _etat.Dock = DockStyle.Bottom; _etat.Height = 26; _etat.Padding = new Padding(12, 4, 12, 0); _etat.Tag = "secondaire";

            Controls.Add(split);
            Controls.Add(gauche);
            Controls.Add(barre);
            Controls.Add(_etat);
            foreach (var c in new Control[] { _titre, _enonce, _indices }) c.TextChanged += (s, e) => _modifie = true;
            _exigences.ItemCheck += (s, e) => _modifie = true;
            Shown += (s, e) => { try { split.SplitterDistance = (int)(split.Height * 0.42); } catch (Exception) { } };
            FormClosing += (s, e) => { if (!Confirmer()) e.Cancel = true; };
            KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.S) { Enregistrer(false); e.Handled = true; } };
            ThemeManager.Appliquer(this);
            AppliquerCouleursGrille();
        }

        private sealed class ElementExigence
        {
            public readonly string Nom;
            public ElementExigence(string nom) { Nom = nom; }
            public override string ToString() => Nom switch
            {
                "Fonction" => T("Fonction", "Function"),
                "Procedure" => T("Procédure", "Procedure"),
                "Recursivite" => T("Récursivité", "Recursion"),
                "ParReference" => T("Paramètre par référence (E/S)", "By-reference parameter (E/S)"),
                "Pour" => T("Boucle Pour", "For loop"),
                "TantQue" => T("Boucle TantQue", "While loop"),
                "Repeter" => T("Boucle Répéter", "Repeat loop"),
                "Tableau" => T("Tableau", "Array"),
                "Liste" => T("Liste, pile ou file", "List, stack or queue"),
                "Structure" => T("Structure", "Struct"),
                _ => Nom
            };
        }

        private void AppliquerCouleursGrille()
        {
            var t = ThemeManager.Courant;
            _tests.BackgroundColor = t.Fond;
            _tests.GridColor = t.Bordure;
            _tests.DefaultCellStyle.BackColor = t.FondSaisie;
            _tests.DefaultCellStyle.ForeColor = t.Texte;
            _tests.DefaultCellStyle.SelectionBackColor = t.FondSelection;
            _tests.DefaultCellStyle.SelectionForeColor = t.Texte;
            _tests.DefaultCellStyle.Font = new Font("Consolas", 10f);
            _tests.ColumnHeadersDefaultCellStyle.BackColor = t.FondBarre;
            _tests.ColumnHeadersDefaultCellStyle.ForeColor = t.Texte;
            _tests.EnableHeadersVisualStyles = false;
            _tests.RowHeadersDefaultCellStyle.BackColor = t.FondBarre;
        }

        // ══════════════════════════════════════════════════════════════════
        // Formulaire ↔ exercice
        // ══════════════════════════════════════════════════════════════════

        private static string[] Morceaux(object v) =>
            (v?.ToString() ?? "").Split('|').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();

        /// <summary>Exercice décrit par le formulaire (relu depuis son texte, pour signaler les problèmes comme chez l'élève).</summary>
        private Exercice Construire(out List<string> problemes)
        {
            var ex = new Exercice { Titre = _titre.Text.Trim(), Enonce = _enonce.Text.Replace("\r\n", "\n").TrimEnd(), Modele = _modele.Text.Replace("\r\n", "\n").TrimEnd() };
            ex.Indices.AddRange(_indices.Lines.Select(l => l.Trim()).Where(l => l.Length > 0));
            ex.Exigences.AddRange(_exigences.CheckedItems.Cast<ElementExigence>().Select(e => e.Nom));
            foreach (DataGridViewRow r in _tests.Rows)
            {
                if (r.IsNewRow) continue;
                var entrees = Morceaux(r.Cells["entrees"].Value);
                var sortie = Morceaux(r.Cells["sortie"].Value);
                if (entrees.Length == 0 && sortie.Length == 0) continue;
                ex.Tests.Add(new TestExercice { Entrees = entrees, SortieAttendue = sortie, Cache = r.Cells["cache"].Value is true });
            }
            var relu = Exercice.Lire(ex.EnTexte());
            problemes = relu.Problemes.ToList();
            if (string.IsNullOrWhiteSpace(ex.Titre)) problemes.Insert(0, T("Donnez un titre à l'exercice.", "Give the exercise a title."));
            return ex;
        }

        private void Remplir(Exercice ex, string solution)
        {
            _titre.Text = ex.Titre;
            _enonce.Text = (ex.Enonce ?? "").Replace("\n", "\r\n");
            _indices.Text = string.Join("\r\n", ex.Indices);
            for (int i = 0; i < _exigences.Items.Count; i++)
                _exigences.SetItemChecked(i, ex.Exigences.Contains(((ElementExigence)_exigences.Items[i]).Nom, StringComparer.OrdinalIgnoreCase));
            _tests.Rows.Clear();
            foreach (var t in ex.Tests) _tests.Rows.Add(string.Join(" | ", t.Entrees), string.Join(" | ", t.SortieAttendue), t.Cache);
            _modele.Text = (ex.Modele ?? "").Replace("\n", "\r\n");
            _solution.Text = (solution ?? "").Replace("\n", "\r\n");
            _verification.Items.Clear();
            _modifie = false;
            MajTitre();
        }

        private void Nouveau()
        {
            _chemin = null;
            var ex = new Exercice { Titre = T("Nouvel exercice", "New exercise"), Enonce = T("Écrire un algorithme qui…", "Write an algorithm that…") };
            ex.Tests.Add(new TestExercice { Entrees = new[] { "3" }, SortieAttendue = Array.Empty<string>() });
            ex.Modele = Libelles.Anglais ? "Algorithm Exercise\r\n\r\nVariables\r\n\r\nBegin\r\n    // your solution\r\nEnd" : "Algorithme Exercice\r\n\r\nVariables\r\n\r\nDebut\r\n    // votre solution\r\nFin";
            Remplir(ex, ex.Modele);
            _etat.Text = T("Décrivez l'exercice, écrivez la solution, puis « Calculer les sorties » et « Vérifier ».", "Describe the exercise, write the solution, then “Compute outputs” and “Check”.");
        }

        private static string CheminSolution(string cheminExercice) =>
            Path.Combine(Path.GetDirectoryName(cheminExercice), Path.GetFileNameWithoutExtension(cheminExercice) + ".solution.agc");

        private void Charger(string chemin)
        {
            try
            {
                var ex = Exercice.Charger(chemin);
                string sol = File.Exists(CheminSolution(chemin)) ? File.ReadAllText(CheminSolution(chemin)) : "";
                _chemin = chemin;
                Remplir(ex, sol);
                _etat.Text = ex.Problemes.Count > 0 ? "⚠ " + string.Join(" · ", ex.Problemes) : T("Exercice ouvert : ", "Exercise opened: ") + chemin;
            }
            catch (Exception e) { Journal.Signaler(this, T("Ouverture de l'exercice", "Opening the exercise"), e); }
        }

        private void Ouvrir()
        {
            using var ofd = new OpenFileDialog { Filter = T("Exercices AlgoCraft (*.agcexo)|*.agcexo", "AlgoCraft exercises (*.agcexo)|*.agcexo"), InitialDirectory = _prefs.DossierExercicesProf ?? "" };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            _prefs.DossierExercicesProf = Path.GetDirectoryName(ofd.FileName);
            Charger(ofd.FileName);
        }

        private bool Enregistrer(bool sous)
        {
            var ex = Construire(out var problemes);
            if (problemes.Count > 0 && MessageBox.Show(this, T("L'exercice a des problèmes :\n\n", "The exercise has problems:\n\n") + string.Join("\n", problemes) + T("\n\nEnregistrer quand même ?", "\n\nSave anyway?"),
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return false;
            if (sous || _chemin == null)
            {
                using var sfd = new SaveFileDialog
                {
                    Filter = T("Exercice AlgoCraft (*.agcexo)|*.agcexo", "AlgoCraft exercise (*.agcexo)|*.agcexo"), DefaultExt = "agcexo", AddExtension = true,
                    FileName = new string((ex.Titre.Length > 0 ? ex.Titre : "exercice").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()) + ".agcexo",
                    InitialDirectory = _prefs.DossierExercicesProf ?? ""
                };
                if (sfd.ShowDialog(this) != DialogResult.OK) return false;
                _chemin = sfd.FileName;
                _prefs.DossierExercicesProf = Path.GetDirectoryName(_chemin);
            }
            try
            {
                AlgoCraft.Core.Outils.FichierSur.Ecrire(_chemin, ex.EnTexte().Replace("\n", "\r\n"));
                string sol = _solution.Text.Trim();
                if (sol.Length > 0) AlgoCraft.Core.Outils.FichierSur.Ecrire(CheminSolution(_chemin), _solution.Text);
                _modifie = false;
                MajTitre();
                _prefs.Enregistrer();
                Notification.Afficher(this, T("Exercice enregistré. Distribuez le fichier .agcexo ; gardez le fichier .solution.agc pour vous.",
                                              "Exercise saved. Hand out the .agcexo file; keep the .solution.agc file for yourself."), Notification.Genre.Succes);
                return true;
            }
            catch (Exception e) { Journal.Signaler(this, T("Enregistrement de l'exercice", "Saving the exercise"), e); return false; }
        }

        private bool Confirmer()
        {
            if (!_modifie) return true;
            var r = MessageBox.Show(this, T("Enregistrer les modifications de l'exercice ?", "Save the changes to the exercise?"), Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            return r == DialogResult.No || (r == DialogResult.Yes && Enregistrer(false));
        }

        private void MajTitre() => Text = T("Éditeur d'exercice", "Exercise editor") + " — " + (_chemin != null ? Path.GetFileName(_chemin) : T("nouvel exercice", "new exercise")) + (_modifie ? " ●" : "");

        // ══════════════════════════════════════════════════════════════════
        // Solution de référence
        // ══════════════════════════════════════════════════════════════════

        private async Task CalculerSorties()
        {
            string sol = _solution.Text;
            if (string.IsNullOrWhiteSpace(sol)) { Notification.Afficher(this, T("Écrivez d'abord la solution de référence (onglet Solution).", "Write the reference solution first (Solution tab)."), Notification.Genre.Avertissement); return; }
            var ex = Construire(out _);
            bool tous = _tests.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).All(r => Morceaux(r.Cells["sortie"].Value).Length > 0)
                && MessageBox.Show(this, T("Toutes les sorties sont déjà remplies. Les recalculer avec la solution ?", "All outputs are already filled in. Recompute them from the solution?"),
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            _etat.Text = T("Calcul des sorties…", "Computing outputs…");
            var erreurs = await Task.Run(() => AssistantExercice.CalculerSorties(ex, sol, tous, Libelles.Anglais));
            _tests.Rows.Clear();
            foreach (var t in ex.Tests) _tests.Rows.Add(string.Join(" | ", t.Entrees), string.Join(" | ", t.SortieAttendue), t.Cache);
            _modifie = true;
            MajTitre();
            _etat.Text = erreurs.Count == 0 ? T("Sorties calculées à partir de la solution.", "Outputs computed from the solution.") : "⚠ " + string.Join(" · ", erreurs);
        }

        private async Task Verifier()
        {
            string sol = _solution.Text;
            var ex = Construire(out var problemes);
            _verification.Items.Clear();
            var t = ThemeManager.Courant;
            foreach (var p in problemes) _verification.Items.Add(new ListViewItem(new[] { T("Fichier", "File"), "⚠", p }) { ForeColor = t.Avertissement });
            if (string.IsNullOrWhiteSpace(sol))
            {
                _verification.Items.Add(new ListViewItem(new[] { T("Solution", "Solution"), "—", T("Pas de solution de référence : seule la forme de l'exercice est vérifiée.", "No reference solution: only the exercise's format is checked.") }));
            }
            else
            {
                _etat.Text = T("Correction de la solution…", "Checking the solution…");
                var r = await Task.Run(() => AssistantExercice.Verifier(ex, sol));
                foreach (var e in r.Erreurs) _verification.Items.Add(new ListViewItem(new[] { T("Solution", "Solution"), "✗", e.ToString() }) { ForeColor = t.Erreur });
                int k = 0;
                foreach (var rt in r.Tests)
                {
                    k++;
                    string detail = T("saisies : ", "inputs: ") + string.Join(" | ", rt.Test.Entrees) + (rt.Reussi ? "" : "   — " + T("attendu ", "expected ") + string.Join(" | ", rt.Test.SortieAttendue));
                    _verification.Items.Add(new ListViewItem(new[] { (rt.Test.Cache ? T("Test caché ", "Hidden test ") : "Test ") + k, rt.Reussi ? "✓" : "✗", detail }) { ForeColor = rt.Reussi ? t.Succes : t.Erreur });
                }
                foreach (var e in r.Exigences)
                    _verification.Items.Add(new ListViewItem(new[] { T("Exigence ", "Requirement ") + e.Nom, e.Respectee ? "✓" : "✗", e.Respectee ? "" : e.Explication }) { ForeColor = e.Respectee ? t.Succes : t.Erreur });
                _etat.Text = r.Note >= 20
                    ? T("✓ La solution obtient 20 / 20 : l'exercice est prêt à être distribué.", "✓ The solution scores 20 / 20: the exercise is ready to hand out.")
                    : T($"⚠ La solution obtient {r.Note:0.#} / 20 : corrigez les tests ou la solution.", $"⚠ The solution scores {r.Note:0.#} / 20: fix the tests or the solution.");
            }
            if (Controls.OfType<SplitContainer>().FirstOrDefault()?.Panel2.Controls.OfType<TabControl>().FirstOrDefault() is TabControl tc) tc.SelectedIndex = 2;
        }

        /// <summary>Ouvre l'exercice dans la fenêtre Exercices de l'élève (fichier temporaire).</summary>
        private void Essayer()
        {
            var ex = Construire(out _);
            try
            {
                string tmp = Path.Combine(Path.GetTempPath(), "AlgoCraft", "apercu-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".agcexo");
                Directory.CreateDirectory(Path.GetDirectoryName(tmp));
                File.WriteAllText(tmp, ex.EnTexte());
                EssaiDemande?.Invoke(tmp);
            }
            catch (Exception e) { Journal.Signaler(this, T("Aperçu de l'exercice", "Exercise preview"), e); }
        }

        /// <summary>Demande à la fenêtre principale d'ouvrir l'exercice dans la fenêtre Exercices.</summary>
        public event Action<string> EssaiDemande;
    }
}
