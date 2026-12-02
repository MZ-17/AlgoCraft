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
    /// Version 5 — fenêtre « Exercices » : énoncé, indices un par un, correction automatique du code de l'onglet
    /// actif (tests visibles et cachés, exigences, note sur 20) et compte rendu PDF à rendre au professeur.
    /// Les exercices sont des fichiers texte .agcexo (dossier Exercices de l'application, ou ouverts par
    /// double-clic) : le professeur peut en écrire avec le Bloc-notes.
    /// </summary>
    public sealed class FenetreExercices : Form
    {
        private readonly Func<(string code, string chemin)> _codeActif;
        private readonly Action<string, string> _ouvrirModele;
        private readonly Preferences _prefs;

        private readonly ListBox _liste = new ListBox();
        private readonly Label _titre = new Label();
        private readonly RichTextBox _enonce = new RichTextBox();
        private readonly Label _exigences = new Label();
        private readonly Panel _indices = new Panel();
        private readonly Button _btnModele = new Button(), _btnIndice = new Button(), _btnCorriger = new Button(),
                                _btnPdf = new Button(), _btnOuvrir = new Button(), _btnRendre = new Button();
        private readonly ListView _resultats = new ListView();
        private readonly Label _note = new Label();

        private readonly List<(string chemin, Exercice exercice)> _exercices = new List<(string, Exercice)>();
        private Exercice _courant;
        private int _indicesMontres;
        private ResultatCorrection _derniere;
        private string _dernierCode;

        public FenetreExercices(Func<(string code, string chemin)> codeActif, Action<string, string> ouvrirModele, Preferences prefs)
        {
            _codeActif = codeActif;
            _ouvrirModele = ouvrirModele;
            _prefs = prefs;
            Construire();
            ChargerDossier(Path.Combine(AppContext.BaseDirectory, "Exercices"));
            ThemeManager.Appliquer(this);
            ThemeManager.AppliquerBarreTitre(this, ThemeManager.Courant);
        }

        private static string T(string fr, string en) => Libelles.Tr(fr, en);

        private void Construire()
        {
            Text = T("AlgoCraft — Exercices", "AlgoCraft — Exercises");
            Size = new Size(1080, 720);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            Icon = Owner?.Icon;
            Adaptatif.Activer(this);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.F5) { e.Handled = true; Corriger(); } };

            // ── Liste des exercices (gauche) ──
            _liste.Dock = DockStyle.Fill;
            _liste.BorderStyle = BorderStyle.None;
            _liste.IntegralHeight = false;
            _liste.Font = new Font("Segoe UI", 10f);
            _liste.SelectedIndexChanged += (s, e) => { if (_liste.SelectedIndex >= 0) Afficher(_exercices[_liste.SelectedIndex].exercice); };
            Bouton(_btnOuvrir, T("Ouvrir un exercice…", "Open an exercise…"), (s, e) => OuvrirFichier());
            _btnOuvrir.Dock = DockStyle.Bottom;
            var gauche = new Panel { Dock = DockStyle.Left, Width = 260, Padding = new Padding(8) };
            gauche.Controls.Add(_liste);
            gauche.Controls.Add(_btnOuvrir);
            gauche.Controls.Add(new Label { Text = T("EXERCICES", "EXERCISES"), Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI Semibold", 9f) });

            // ── Énoncé (haut droite) ──
            _titre.Dock = DockStyle.Top; _titre.Height = 36; _titre.Font = new Font("Segoe UI Semibold", 14f);
            _enonce.Dock = DockStyle.Fill; _enonce.ReadOnly = true; _enonce.BorderStyle = BorderStyle.None;
            _enonce.Font = new Font("Segoe UI", 10.5f);
            _exigences.Dock = DockStyle.Bottom; _exigences.Height = 24; _exigences.Font = new Font("Segoe UI", 9f, FontStyle.Italic);
            _indices.Dock = DockStyle.Bottom; _indices.AutoSize = true; _indices.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 6, 0, 0), WrapContents = false, AutoScroll = true };
            Bouton(_btnModele, T("Ouvrir le code de départ", "Open the starter code"), (s, e) => { if (_courant != null) _ouvrirModele(_courant.Titre, _courant.Modele); });
            Bouton(_btnIndice, T("Indice", "Hint"), (s, e) => MontrerIndice());
            Bouton(_btnCorriger, T("Corriger mon code  (F5)", "Check my code  (F5)"), (s, e) => Corriger());
            Bouton(_btnPdf, T("Compte rendu PDF…", "PDF report…"), (s, e) => ExporterPdf());
            _btnCorriger.Font = new Font("Segoe UI Semibold", 9.5f);
            _btnPdf.Enabled = false;
            // Version 5.1 : copie numérique (.agcrendu) pour le tableau de bord du professeur
            Bouton(_btnRendre, T("Rendre le travail…", "Hand in…"), (s, e) => Rendre());
            _btnRendre.Enabled = false;
            actions.Controls.AddRange(new Control[] { _btnCorriger, _btnIndice, _btnModele, _btnPdf, _btnRendre });

            var haut = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 4) };
            haut.Controls.Add(_enonce);
            haut.Controls.Add(_indices);
            haut.Controls.Add(_exigences);
            haut.Controls.Add(actions);
            haut.Controls.Add(_titre);

            // ── Résultats (bas droite) ──
            _resultats.Dock = DockStyle.Fill; _resultats.View = View.Details; _resultats.FullRowSelect = true;
            _resultats.BorderStyle = BorderStyle.None; _resultats.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _resultats.Columns.Add(T("Test", "Test"), 130);
            _resultats.Columns.Add(T("Résultat", "Result"), 90);
            _resultats.Columns.Add(T("Détail", "Details"), 520);
            _note.Dock = DockStyle.Top; _note.Height = 34; _note.Font = new Font("Segoe UI Semibold", 12f);
            _note.Text = T("Écrivez votre solution dans l'éditeur, puis cliquez sur « Corriger mon code ».", "Write your solution in the editor, then click “Check my code”.");
            var bas = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };
            bas.Controls.Add(_resultats);
            bas.Controls.Add(_note);

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            split.Panel1.Controls.Add(haut);
            split.Panel2.Controls.Add(bas);
            Controls.Add(split);
            Controls.Add(gauche);
            Shown += (s, e) => { try { split.SplitterDistance = (int)(split.Height * 0.55); } catch (Exception) { } };
        }

        private static void Bouton(Button b, string texte, EventHandler clic)
        {
            b.Text = texte; b.AutoSize = true; b.Height = 32; b.Padding = new Padding(10, 2, 10, 2);
            b.FlatStyle = FlatStyle.Flat; b.Margin = new Padding(0, 0, 8, 0); b.Cursor = Cursors.Hand;
            b.Click += clic;
        }

        // ── Chargement ───────────────────────────────────────────────────────

        private void ChargerDossier(string dossier)
        {
            try
            {
                if (!Directory.Exists(dossier)) return;
                foreach (var f in Directory.GetFiles(dossier, "*.agcexo").OrderBy(f => f)) Ajouter(f, false);
                if (_liste.Items.Count > 0 && _liste.SelectedIndex < 0) _liste.SelectedIndex = 0;
            }
            catch (Exception ex) { Journal.Avertir("Exercices livrés", ex); }
        }

        /// <summary>Ajoute (ou sélectionne) l'exercice d'un fichier .agcexo.</summary>
        public void Ajouter(string chemin, bool selectionner = true)
        {
            int deja = _exercices.FindIndex(x => string.Equals(x.chemin, chemin, StringComparison.OrdinalIgnoreCase));
            if (deja < 0)
            {
                Exercice ex;
                try { ex = Exercice.Charger(chemin); }
                catch (Exception e) { Journal.Signaler(this, T("Ouverture de l'exercice", "Opening the exercise"), e); return; }
                _exercices.Add((chemin, ex));
                _liste.Items.Add(string.IsNullOrEmpty(ex.Titre) ? Path.GetFileNameWithoutExtension(chemin) : ex.Titre);
                deja = _exercices.Count - 1;
            }
            if (selectionner) _liste.SelectedIndex = deja;
        }

        private void OuvrirFichier()
        {
            using var ofd = new OpenFileDialog { Filter = T("Exercices AlgoCraft (*.agcexo)|*.agcexo", "AlgoCraft exercises (*.agcexo)|*.agcexo"), Title = T("Ouvrir un exercice", "Open an exercise") };
            if (ofd.ShowDialog(this) == DialogResult.OK) Ajouter(ofd.FileName);
        }

        private void Afficher(Exercice ex)
        {
            _courant = ex;
            _indicesMontres = 0;
            _derniere = null;
            _btnPdf.Enabled = false; _btnRendre.Enabled = false;
            _titre.Text = ex.Titre;
            _enonce.Text = ex.Enonce + (ex.Problemes.Count > 0
                ? "\n\n⚠ " + T("Problèmes dans le fichier de l'exercice :", "Problems in the exercise file:") + "\n" + string.Join("\n", ex.Problemes)
                : "");
            var visibles = ex.Tests.Where(t => !t.Cache).ToList();
            if (visibles.Count > 0)
            {
                _enonce.AppendText("\n\n" + T("Exemples :", "Examples:") + "\n");
                foreach (var t in visibles)
                    _enonce.AppendText($"  {T("saisies", "inputs")} : {(t.Entrees.Length == 0 ? "—" : string.Join(", ", t.Entrees))}   →   {T("affiche", "prints")} : {string.Join(" / ", t.SortieAttendue)}\n");
            }
            int caches = ex.Tests.Count(t => t.Cache);
            _exigences.Text = (ex.Exigences.Count > 0 ? T("Exigences : ", "Requirements: ") + string.Join(", ", ex.Exigences.Select(NomExigence)) + "   ·   " : "")
                              + T($"{ex.Tests.Count} test(s) dont {caches} caché(s)", $"{ex.Tests.Count} test(s), {caches} hidden");
            _indices.Controls.Clear();
            _btnIndice.Enabled = ex.Indices.Count > 0;
            _btnIndice.Text = T($"Indice (0/{ex.Indices.Count})", $"Hint (0/{ex.Indices.Count})");
            _btnModele.Enabled = !string.IsNullOrWhiteSpace(ex.Modele);
            _resultats.Items.Clear();
            _note.Text = T("Écrivez votre solution dans l'éditeur, puis cliquez sur « Corriger mon code ».", "Write your solution in the editor, then click “Check my code”.");
            _note.ForeColor = ThemeManager.Courant.TexteSecondaire;
        }

        private static string NomExigence(string e) => e switch
        {
            "Fonction" => T("une Fonction", "a Function"),
            "Procedure" => T("une Procédure", "a Procedure"),
            "Recursivite" => T("la récursivité", "recursion"),
            "ParReference" => T("un paramètre E/S", "an E/S parameter"),
            "Pour" => T("une boucle Pour", "a For loop"),
            "TantQue" => T("une boucle TantQue", "a While loop"),
            "Repeter" => T("une boucle Répéter", "a Repeat loop"),
            "Tableau" => T("un tableau", "an array"),
            "Liste" => T("une liste, pile ou file", "a list, stack or queue"),
            "Structure" => T("une Structure", "a Struct"),
            _ => e
        };

        /// <summary>Indices progressifs : un de plus à chaque clic (le compte rendu PDF indique combien ont été vus).</summary>
        private void MontrerIndice()
        {
            if (_courant == null || _indicesMontres >= _courant.Indices.Count) return;
            string texte = $"💡 {T("Indice", "Hint")} {_indicesMontres + 1} : {_courant.Indices[_indicesMontres]}";
            var l = new Label { Text = texte, AutoSize = false, Dock = DockStyle.Top, Height = 26, ForeColor = ThemeManager.Courant.Avertissement, Font = new Font("Segoe UI", 9.75f) };
            _indices.Controls.Add(l);
            l.BringToFront();
            _indicesMontres++;
            _btnIndice.Text = T($"Indice ({_indicesMontres}/{_courant.Indices.Count})", $"Hint ({_indicesMontres}/{_courant.Indices.Count})");
            _btnIndice.Enabled = _indicesMontres < _courant.Indices.Count;
        }

        // ── Correction ───────────────────────────────────────────────────────

        private async void Corriger()
        {
            if (_courant == null) return;
            var (code, chemin) = _codeActif();
            if (string.IsNullOrWhiteSpace(code))
            {
                MessageBox.Show(this, T("L'éditeur est vide : écrivez votre solution (ou ouvrez le code de départ).", "The editor is empty: write your solution (or open the starter code)."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _btnCorriger.Enabled = false;
            _note.Text = T("Correction en cours…", "Checking…");
            _note.ForeColor = ThemeManager.Courant.TexteSecondaire;
            var exercice = _courant;
            ResultatCorrection r;
            try { r = await Task.Run(() => Correcteur.Corriger(exercice, code, chemin)); }
            catch (Exception ex) { Journal.Signaler(this, T("Correction", "Checking"), ex); _btnCorriger.Enabled = true; return; }
            finally { if (!IsDisposed) _btnCorriger.Enabled = true; }
            if (IsDisposed || exercice != _courant) return;
            _derniere = r;
            _dernierCode = code;
            AfficherResultat(r);
        }

        private void AfficherResultat(ResultatCorrection r)
        {
            var t = ThemeManager.Courant;
            _resultats.BeginUpdate();
            _resultats.Items.Clear();
            foreach (var e in r.Erreurs.Take(20))
                _resultats.Items.Add(new ListViewItem(new[] { T("Compilation", "Compilation"), "✗", e.ToString() }) { ForeColor = t.Erreur });
            int k = 0;
            foreach (var test in r.Tests)
            {
                k++;
                string nom = test.Test.Cache ? T($"Test caché {k}", $"Hidden test {k}") : $"Test {k}";
                string detail = test.Test.Cache
                    ? T("(entrées et réponse cachées)", "(inputs and answer hidden)")
                    : test.Reussi
                        ? T("saisies : ", "inputs: ") + string.Join(", ", test.Test.Entrees)
                        : $"{T("attendu", "expected")} « {string.Join(" / ", test.Test.SortieAttendue)} » — {T("obtenu", "got")} « {test.Erreur ?? string.Join(" / ", (test.Obtenu ?? "").Replace("\r\n", "\n").TrimEnd('\n').Split('\n'))} »";
                _resultats.Items.Add(new ListViewItem(new[] { nom, test.Reussi ? "✓" : "✗", detail }) { ForeColor = test.Reussi ? t.Succes : t.Erreur });
            }
            foreach (var e in r.Exigences)
                _resultats.Items.Add(new ListViewItem(new[] { T("Exigence", "Requirement"), e.Respectee ? "✓" : "✗", NomExigence(e.Nom) + (e.Respectee ? "" : " — " + e.Explication) })
                    { ForeColor = e.Respectee ? t.Succes : t.Avertissement });
            _resultats.EndUpdate();

            string note = r.Note.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture);
            _note.Text = r.Erreurs.Count > 0
                ? T("Le programme contient des erreurs : corrigez-les d'abord (panneau Problèmes).", "The program has errors: fix them first (Problems panel).")
                : T($"Note : {note} / 20   ·   {r.TestsReussis}/{r.Tests.Count} test(s) réussi(s)", $"Score: {note} / 20   ·   {r.TestsReussis}/{r.Tests.Count} test(s) passed");
            _note.ForeColor = r.Note >= 20 ? t.Succes : r.Note >= 10 ? t.Avertissement : t.Erreur;
            if (r.Note >= 20) _note.Text += "   🎉";
            _btnPdf.Enabled = true;
            _btnRendre.Enabled = r.Erreurs.Count == 0;
        }

        // ── Version 5.1 : rendre le travail (copie .agcrendu pour le professeur) ──────
        private void Rendre()
        {
            if (_derniere == null || _courant == null) return;
            string nom = FenetreSaisie.Demander(this, T("Rendre le travail", "Hand in"), T("Votre nom et prénom :", "Your full name:"), _prefs.NomEleve ?? "");
            if (string.IsNullOrWhiteSpace(nom)) return;
            string classe = FenetreSaisie.Demander(this, T("Rendre le travail", "Hand in"), T("Votre classe (facultatif) :", "Your class (optional):"), _prefs.ClasseEleve ?? "");
            if (classe == null) return;
            _prefs.NomEleve = nom.Trim();
            _prefs.ClasseEleve = classe.Trim();
            string chemin = _liste.SelectedIndex >= 0 ? _exercices[_liste.SelectedIndex].chemin : null;
            var copie = CopieRendue.Depuis(_derniere, _prefs.NomEleve, _prefs.ClasseEleve, _dernierCode, chemin, _indicesMontres);
            string dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AlgoCraft", "Copies");
            try { Directory.CreateDirectory(dossier); } catch (Exception) { dossier = null; }
            using var sfd = new SaveFileDialog
            {
                Filter = T("Copie AlgoCraft (*.agcrendu)|*.agcrendu", "AlgoCraft submission (*.agcrendu)|*.agcrendu"), DefaultExt = "agcrendu", AddExtension = true,
                FileName = copie.NomFichier(), InitialDirectory = dossier ?? "", Title = T("Enregistrer la copie à rendre", "Save the submission")
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                copie.Enregistrer(sfd.FileName);
                _prefs.Enregistrer();
                Notification.Afficher(this, T("Copie enregistrée : envoyez ce fichier .agcrendu à votre professeur (ENT, e-mail, clé USB).",
                                              "Submission saved: send this .agcrendu file to your teacher (learning platform, e-mail, USB stick)."), Notification.Genre.Succes);
            }
            catch (Exception ex) { Journal.Signaler(this, T("Rendre le travail", "Hand in"), ex); }
        }

        // ── Compte rendu PDF ─────────────────────────────────────────────────

        private void ExporterPdf()
        {
            if (_derniere == null || _courant == null) return;
            string nom = FenetreSaisie.Demander(this, T("Compte rendu PDF", "PDF report"), T("Votre nom (inscrit sur le compte rendu) :", "Your name (printed on the report):"), _prefs.NomEleve ?? "");
            if (nom == null) return;
            _prefs.NomEleve = nom.Trim();
            using var sfd = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf", DefaultExt = "pdf", AddExtension = true,
                FileName = Nettoyer($"{_courant.Titre} - {(_prefs.NomEleve.Length > 0 ? _prefs.NomEleve : T("eleve", "student"))}") + ".pdf",
                Title = T("Enregistrer le compte rendu", "Save the report")
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                EcrirePdf(sfd.FileName, _derniere, _prefs.NomEleve, _dernierCode, _indicesMontres);
                _prefs.Enregistrer();
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
            catch (Exception ex) { Journal.Signaler(this, T("Export PDF", "PDF export"), ex); }
        }

        private static string Nettoyer(string nom) => new string(nom.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());

        /// <summary>PDF : en-tête (exercice, élève, date, note), détail des tests, indices utilisés, code rendu.</summary>
        private static void EcrirePdf(string chemin, ResultatCorrection r, string eleve, string code, int indicesVus)
        {
            using var fs = new FileStream(chemin, FileMode.Create);
            var doc = new iTextSharp.text.Document(iTextSharp.text.PageSize.A4, 48, 48, 48, 48);
            iTextSharp.text.pdf.PdfWriter.GetInstance(doc, fs);
            doc.Open();
            var noir = new iTextSharp.text.BaseColor(20, 33, 61);
            var gris = new iTextSharp.text.BaseColor(110, 110, 110);
            var titre = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 18, noir);
            var gras = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 11, noir);
            var normal = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 10, noir);
            var petit = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 9, gris);
            var police = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.COURIER, 8.5f, noir);

            doc.Add(new iTextSharp.text.Paragraph(T("Compte rendu d'exercice — AlgoCraft", "Exercise report — AlgoCraft"), petit));
            doc.Add(new iTextSharp.text.Paragraph(r.Exercice.Titre, titre) { SpacingAfter = 6 });
            doc.Add(new iTextSharp.text.Paragraph($"{T("Élève", "Student")} : {(string.IsNullOrWhiteSpace(eleve) ? "—" : eleve)}", normal));
            doc.Add(new iTextSharp.text.Paragraph($"{T("Date", "Date")} : {DateTime.Now:dd/MM/yyyy HH:mm}", normal));
            doc.Add(new iTextSharp.text.Paragraph($"{T("Indices consultés", "Hints used")} : {indicesVus} / {r.Exercice.Indices.Count}", normal));
            doc.Add(new iTextSharp.text.Paragraph($"Note : {r.Note.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} / 20", titre) { SpacingBefore = 8, SpacingAfter = 8 });

            doc.Add(new iTextSharp.text.Paragraph(T("Détail de la correction", "Details"), gras) { SpacingAfter = 4 });
            foreach (var ligne in r.Rapport(Libelles.Anglais).Skip(1)) doc.Add(new iTextSharp.text.Paragraph(ligne, normal));

            doc.Add(new iTextSharp.text.Paragraph(T("Code rendu", "Submitted code"), gras) { SpacingBefore = 12, SpacingAfter = 4 });
            int n = 0;
            foreach (var l in (code ?? "").Replace("\r\n", "\n").Split('\n'))
                doc.Add(new iTextSharp.text.Paragraph($"{++n,3}  {l.Replace("\t", "    ")}", police));
            doc.Close();
        }
    }
}
