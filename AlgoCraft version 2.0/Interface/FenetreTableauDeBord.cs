using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlgoCraft.Core.Outils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5.1 — tableau de bord de la classe (enseignant) : lit les copies rendues par les élèves (.agcrendu),
    /// affiche les notes (une ligne par élève, une colonne par exercice), les statistiques de chaque exercice
    /// (moyenne, médiane, réussite de chaque test, exigences manquées), les élèves en difficulté ; recorrige
    /// toutes les copies avec les exercices du professeur ; exporte en CSV pour Excel ou le logiciel de notes.
    /// </summary>
    public sealed class FenetreTableauDeBord : Form
    {
        private readonly Preferences _prefs;
        private TableauClasse _tableau = new TableauClasse(Array.Empty<CopieRendue>());
        private readonly DataGridView _grille = new DataGridView();
        private readonly Panel _stats = new Panel();
        private readonly Label _resume = new Label();
        private readonly List<string> _illisibles = new List<string>();
        private string _exerciceChoisi;

        private static string T(string fr, string en) => Libelles.Tr(fr, en);

        public FenetreTableauDeBord(Preferences prefs)
        {
            _prefs = prefs;
            Text = T("Tableau de bord de la classe", "Class dashboard");
            Size = new Size(1220, 760);
            MinimumSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            Adaptatif.Activer(this);
            Construire();
            Afficher();
        }

        private void Construire()
        {
            var barre = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(10, 8, 10, 4), WrapContents = false, AutoScroll = true };
            void B(string texte, Action a, bool accent = false)
            {
                var b = new Button { Text = texte, AutoSize = true, Height = 30, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 6, 0), Cursor = Cursors.Hand, Padding = new Padding(8, 0, 8, 0) };
                if (accent) b.Font = new Font("Segoe UI Semibold", 9.5f);
                b.Click += (s, e) => a();
                barre.Controls.Add(b);
            }
            B(T("Ouvrir un dossier de copies…", "Open a folder of submissions…"), OuvrirDossier, true);
            B(T("Ajouter des copies…", "Add submissions…"), AjouterFichiers);
            B(T("Recorriger avec mes exercices…", "Re-grade with my exercises…"), () => _ = Recorriger());
            B(T("Exporter en CSV…", "Export as CSV…"), ExporterCsv);
            B(T("Vider", "Clear"), () => { _tableau = new TableauClasse(Array.Empty<CopieRendue>()); _illisibles.Clear(); Afficher(); });

            _grille.Dock = DockStyle.Fill;
            _grille.ReadOnly = true;
            _grille.AllowUserToAddRows = false;
            _grille.AllowUserToDeleteRows = false;
            _grille.AllowUserToResizeRows = false;
            _grille.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grille.MultiSelect = false;
            _grille.RowHeadersVisible = false;
            _grille.BorderStyle = BorderStyle.None;
            _grille.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            _grille.CellDoubleClick += (s, e) => OuvrirCopie(e.RowIndex, e.ColumnIndex);
            _grille.CellClick += (s, e) => { if (e.ColumnIndex >= 1 && e.ColumnIndex <= _tableau.Exercices.Count) { _exerciceChoisi = _tableau.Exercices[e.ColumnIndex - 1]; AfficherStatistiques(); } };
            _grille.ColumnHeaderMouseClick += (s, e) => { if (e.ColumnIndex >= 1 && e.ColumnIndex <= _tableau.Exercices.Count) { _exerciceChoisi = _tableau.Exercices[e.ColumnIndex - 1]; AfficherStatistiques(); } };

            _resume.Dock = DockStyle.Top; _resume.Height = 30; _resume.Padding = new Padding(12, 6, 12, 0); _resume.Font = new Font("Segoe UI Semibold", 10f);
            var centre = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 4, 8) };
            centre.Controls.Add(_grille);
            centre.Controls.Add(new Label { Text = T("Cliquez sur un exercice pour ses statistiques ; double-cliquez sur une note pour lire la copie.", "Click an exercise for its statistics; double-click a mark to read the submission."), Dock = DockStyle.Top, Height = 24, Tag = "secondaire", Padding = new Padding(4, 4, 0, 0) });

            _stats.Dock = DockStyle.Right; _stats.Width = 380; _stats.AutoScroll = true; _stats.Padding = new Padding(14, 8, 14, 14);

            Controls.Add(centre);
            Controls.Add(_stats);
            Controls.Add(_resume);
            Controls.Add(barre);
            ThemeManager.Appliquer(this);
            var th = ThemeManager.Courant;
            _grille.BackgroundColor = th.Fond; _grille.GridColor = th.Bordure;
            _grille.DefaultCellStyle.BackColor = th.FondSaisie; _grille.DefaultCellStyle.ForeColor = th.Texte;
            _grille.DefaultCellStyle.SelectionBackColor = th.FondSelection; _grille.DefaultCellStyle.SelectionForeColor = th.Texte;
            _grille.ColumnHeadersDefaultCellStyle.BackColor = th.FondBarre; _grille.ColumnHeadersDefaultCellStyle.ForeColor = th.Texte;
            _grille.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f);
            _grille.EnableHeadersVisualStyles = false;
            _stats.BackColor = th.FondPanneau;
        }

        // ══════════════════════════════════════════════════════════════════
        // Chargement des copies
        // ══════════════════════════════════════════════════════════════════

        private void AjouterCopies(IEnumerable<string> fichiers)
        {
            var copies = _tableau.Copies.ToList();
            foreach (var f in fichiers)
            {
                if (copies.Any(c => string.Equals(c.Chemin, f, StringComparison.OrdinalIgnoreCase))) continue;
                try { copies.Add(CopieRendue.Charger(f)); }
                catch (Exception) { _illisibles.Add(Path.GetFileName(f)); }
            }
            _tableau = new TableauClasse(copies);
            if (_exerciceChoisi == null || !_tableau.Exercices.Contains(_exerciceChoisi)) _exerciceChoisi = _tableau.Exercices.FirstOrDefault();
            Afficher();
        }

        private void OuvrirDossier()
        {
            using var fbd = new FolderBrowserDialog { Description = T("Dossier contenant les copies (.agcrendu) des élèves", "Folder with the students' submissions (.agcrendu)"), UseDescriptionForTitle = true, SelectedPath = _prefs.DossierCopies ?? "" };
            if (fbd.ShowDialog(this) != DialogResult.OK) return;
            _prefs.DossierCopies = fbd.SelectedPath;
            _prefs.Enregistrer();
            AjouterCopies(Directory.EnumerateFiles(fbd.SelectedPath, "*" + CopieRendue.Extension, SearchOption.AllDirectories));
        }

        private void AjouterFichiers()
        {
            using var ofd = new OpenFileDialog { Multiselect = true, Filter = T("Copies AlgoCraft (*.agcrendu)|*.agcrendu", "AlgoCraft submissions (*.agcrendu)|*.agcrendu"), InitialDirectory = _prefs.DossierCopies ?? "" };
            if (ofd.ShowDialog(this) == DialogResult.OK) AjouterCopies(ofd.FileNames);
        }

        private async Task Recorriger()
        {
            if (_tableau.Copies.Count == 0) { Notification.Afficher(this, T("Ouvrez d'abord les copies des élèves.", "Open the students' submissions first."), Notification.Genre.Avertissement); return; }
            using var ofd = new OpenFileDialog { Multiselect = true, Filter = T("Exercices AlgoCraft (*.agcexo)|*.agcexo", "AlgoCraft exercises (*.agcexo)|*.agcexo"), InitialDirectory = _prefs.DossierExercicesProf ?? "",
                Title = T("Vos exercices (avec leurs tests cachés)", "Your exercises (with their hidden tests)") };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            var exercices = new List<(string, Exercice)>();
            foreach (var f in ofd.FileNames) { try { exercices.Add((f, Exercice.Charger(f))); } catch (Exception) { _illisibles.Add(Path.GetFileName(f)); } }
            UseWaitCursor = true;
            _resume.Text = T("Recorrection en cours…", "Re-grading…");
            var tableau = _tableau;
            int n = await Task.Run(() => tableau.Recorriger(exercices, (k, total) => BeginInvoke(new Action(() => _resume.Text = T($"Recorrection : copie {k} / {total}…", $"Re-grading: submission {k} / {total}…")))));
            UseWaitCursor = false;
            Afficher();
            Notification.Afficher(this, T($"{n} copie(s) recorrigée(s) avec vos exercices.", $"{n} submission(s) re-graded with your exercises."), n > 0 ? Notification.Genre.Succes : Notification.Genre.Avertissement);
        }

        private void ExporterCsv()
        {
            if (_tableau.Copies.Count == 0) return;
            using var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", DefaultExt = "csv", AddExtension = true, FileName = T("notes-classe.csv", "class-marks.csv"), InitialDirectory = _prefs.DossierCopies ?? "" };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                File.WriteAllText(sfd.FileName, _tableau.EnCsv(Libelles.Anglais), new UTF8Encoding(true));   // BOM : Excel lit les accents
                Notification.Afficher(this, T("Notes exportées : ", "Marks exported: ") + Path.GetFileName(sfd.FileName), Notification.Genre.Succes);
            }
            catch (Exception e) { Journal.Signaler(this, T("Export CSV", "CSV export"), e); }
        }

        // ══════════════════════════════════════════════════════════════════
        // Affichage
        // ══════════════════════════════════════════════════════════════════

        private void Afficher()
        {
            var th = ThemeManager.Courant;
            var exercices = _tableau.Exercices;
            var eleves = _tableau.Eleves;
            _grille.Columns.Clear();
            _grille.Rows.Clear();
            _grille.Columns.Add("eleve", T("Élève", "Student"));
            foreach (var x in exercices) _grille.Columns.Add("x" + _grille.Columns.Count, x);
            _grille.Columns.Add("moyenne", T("Moyenne", "Average"));
            foreach (DataGridViewColumn c in _grille.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            foreach (var e in eleves)
            {
                var ligne = new List<object> { e };
                foreach (var x in exercices) { var c = _tableau.Copie(e, x); ligne.Add(c == null ? "—" : c.Note.ToString("0.#") + (c.Recorrigee ? " ✓" : "")); }
                ligne.Add(_tableau.MoyenneEleve(e)?.ToString("0.##") ?? "—");
                int i = _grille.Rows.Add(ligne.ToArray());
                for (int k = 0; k < exercices.Count; k++)
                {
                    var c = _tableau.Copie(e, exercices[k]);
                    if (c == null) continue;
                    var cell = _grille.Rows[i].Cells[k + 1];
                    cell.Style.ForeColor = c.Note >= 16 ? th.Succes : c.Note >= 10 ? th.Texte : th.Erreur;
                    cell.Style.Font = new Font("Segoe UI Semibold", 9.5f);
                    cell.ToolTipText = $"{c.TestsReussis}/{c.TestsTotal} tests · {T("indices", "hints")} {c.IndicesVus}/{c.IndicesTotal} · {c.Date:g}" + (c.Recorrigee ? T(" · recorrigée", " · re-graded") : "");
                }
            }
            if (eleves.Count > 0)
            {
                var ligne = new List<object> { T("Moyenne de la classe", "Class average") };
                foreach (var x in exercices) ligne.Add(_tableau.Statistiques(x).Moyenne.ToString("0.##"));
                ligne.Add("");
                int i = _grille.Rows.Add(ligne.ToArray());
                _grille.Rows[i].DefaultCellStyle.BackColor = th.FondBarre;
                _grille.Rows[i].DefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f);
            }
            _resume.Text = eleves.Count == 0
                ? T("Aucune copie : ouvrez le dossier où vous avez rangé les fichiers .agcrendu des élèves.", "No submission: open the folder where you stored the students' .agcrendu files.")
                : T($"{_tableau.Copies.Count} copie(s) · {eleves.Count} élève(s) · {exercices.Count} exercice(s)", $"{_tableau.Copies.Count} submission(s) · {eleves.Count} student(s) · {exercices.Count} exercise(s)")
                  + (_illisibles.Count > 0 ? T($" · {_illisibles.Count} fichier(s) illisible(s)", $" · {_illisibles.Count} unreadable file(s)") : "");
            AfficherStatistiques();
        }

        private void AfficherStatistiques()
        {
            var th = ThemeManager.Courant;
            _stats.SuspendLayout();
            foreach (Control c in _stats.Controls.Cast<Control>().ToList()) c.Dispose();
            _stats.Controls.Clear();
            var lignes = new List<Control>();
            Label L(string t, Color? c = null, float taille = 9.5f, bool gras = false) => new Label
            {
                Text = t, AutoSize = false, Dock = DockStyle.Top, Height = (int)(taille * 2.4), ForeColor = c ?? th.Texte,
                Font = new Font(gras ? "Segoe UI Semibold" : "Segoe UI", taille), AutoEllipsis = true
            };

            if (_exerciceChoisi != null && _tableau.Exercices.Contains(_exerciceChoisi))
            {
                var s = _tableau.Statistiques(_exerciceChoisi);
                lignes.Add(L(_exerciceChoisi, th.Texte, 12f, true));
                lignes.Add(L(T($"{s.Copies} copie(s) · {s.Reussites} au-dessus de 10", $"{s.Copies} submission(s) · {s.Reussites} at 10 or above"), th.TexteSecondaire));
                lignes.Add(L(T($"Moyenne {s.Moyenne:0.##} · médiane {s.Mediane:0.##} · de {s.Minimum:0.#} à {s.Maximum:0.#}", $"Mean {s.Moyenne:0.##} · median {s.Mediane:0.##} · from {s.Minimum:0.#} to {s.Maximum:0.#}")));
                if (s.CopiesAvecErreurs > 0) lignes.Add(L(T($"{s.CopiesAvecErreurs} copie(s) ne compilent pas", $"{s.CopiesAvecErreurs} submission(s) don't compile"), th.Erreur));
                lignes.Add(L(T("Réussite par test", "Success per test"), th.Texte, 10.5f, true));
                foreach (var (num, cache, taux) in s.ReussiteParTest)
                    lignes.Add(new BarreTaux((cache ? T("Test caché ", "Hidden test ") : "Test ") + num, taux));
                if (s.ExigencesManquees.Count > 0)
                {
                    lignes.Add(L(T("Exigences non respectées", "Requirements not met"), th.Texte, 10.5f, true));
                    foreach (var (nom, copies) in s.ExigencesManquees) lignes.Add(L($"{nom} : {copies} copie(s)", th.Avertissement));
                }
            }
            var difficulte = _tableau.EnDifficulte();
            if (difficulte.Count > 0)
            {
                lignes.Add(L(T("Élèves en difficulté (moyenne < 10)", "Students struggling (average < 10)"), th.Texte, 10.5f, true));
                foreach (var (eleve, moy) in difficulte) lignes.Add(L($"{eleve} — {moy:0.##} / 20", th.Erreur));
            }
            for (int i = lignes.Count - 1; i >= 0; i--) _stats.Controls.Add(lignes[i]);
            _stats.ResumeLayout(true);
        }

        /// <summary>Petite barre horizontale : part des élèves qui réussissent un test.</summary>
        private sealed class BarreTaux : Control
        {
            private readonly string _nom;
            private readonly double _taux;
            public BarreTaux(string nom, double taux)
            {
                _nom = nom; _taux = taux;
                Dock = DockStyle.Top; Height = 26;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                var t = ThemeManager.Courant;
                e.Graphics.Clear(t.FondPanneau);
                int lNom = LogicalToDeviceUnits(110), lPct = LogicalToDeviceUnits(46);
                TextRenderer.DrawText(e.Graphics, _nom, Font, new Rectangle(0, 0, lNom, Height), t.TexteSecondaire, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                var fond = new Rectangle(lNom, Height / 2 - 5, Width - lNom - lPct, 10);
                using (var b = new SolidBrush(t.FondSurvol)) e.Graphics.FillRectangle(b, fond);
                var c = _taux >= 0.75 ? t.Succes : _taux >= 0.5 ? t.Avertissement : t.Erreur;
                using (var b = new SolidBrush(c)) e.Graphics.FillRectangle(b, fond.X, fond.Y, (int)(fond.Width * _taux), fond.Height);
                TextRenderer.DrawText(e.Graphics, $"{_taux:P0}", Font, new Rectangle(Width - lPct, 0, lPct, Height), t.Texte, TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            }
        }

        /// <summary>Double-clic sur une note : la copie de l'élève (code et détail).</summary>
        private void OuvrirCopie(int ligne, int colonne)
        {
            var eleves = _tableau.Eleves; var exercices = _tableau.Exercices;
            if (ligne < 0 || ligne >= eleves.Count || colonne < 1 || colonne > exercices.Count) return;
            var c = _tableau.Copie(eleves[ligne], exercices[colonne - 1]);
            if (c == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"{T("Élève", "Student")} : {c.Eleve}" + (c.Classe.Length > 0 ? $"   ({c.Classe})" : ""));
            sb.AppendLine($"{T("Exercice", "Exercise")} : {c.Exercice}");
            sb.AppendLine($"{T("Rendu le", "Handed in")} : {c.Date:g}" + (c.Recorrigee ? T("   · recorrigée avec votre exercice", "   · re-graded with your exercise") : ""));
            sb.AppendLine($"Note : {c.Note:0.#} / 20   ({c.TestsReussis}/{c.TestsTotal} tests, {T("indices", "hints")} {c.IndicesVus}/{c.IndicesTotal})");
            foreach (var e in c.Erreurs) sb.AppendLine("✗ " + e);
            foreach (var t in c.Tests) sb.AppendLine($"{(t.Reussi ? "✓" : "✗")} {(t.Cache ? T("Test caché ", "Hidden test ") : "Test ")}{t.Numero}");
            foreach (var e in c.Exigences) sb.AppendLine($"{(e.Respectee ? "✓" : "✗")} {T("Exigence", "Requirement")} {e.Nom}");
            sb.AppendLine();
            sb.AppendLine(new string('─', 60));
            sb.AppendLine(c.Code);
            var f = new Form { Text = $"{c.Eleve} — {c.Exercice}", Size = new Size(820, 680), StartPosition = FormStartPosition.CenterParent, Font = Font };
            var txt = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 10.5f), Text = sb.ToString().Replace("\n", "\r\n").Replace("\r\r\n", "\r\n") };
            f.Controls.Add(txt);
            ThemeManager.Appliquer(f);
            f.Show(this);
        }
    }
}
