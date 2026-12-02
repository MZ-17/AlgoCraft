using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Outils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fichier › Nouveau projet (version 4.12) : remplace l'ancienne fenêtre, qui ne faisait qu'enregistrer un fichier
    /// (comme « Nouveau fichier ») et dont la croix fermait toute l'application.
    /// On choisit un modèle (carte à gauche), on nomme le projet ; un aperçu montre le fichier principal tel qu'il
    /// sera créé. AlgoCraft crée alors un dossier avec les algorithmes commentés, un LISEZ-MOI et le fichier .agcproj.
    /// </summary>
    public sealed class FenetreNouveauProjet : Form
    {
        private readonly ListBox _modeles = new ListBox { DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 70, BorderStyle = BorderStyle.None, IntegralHeight = false };
        private readonly TextBox _nom = new TextBox();
        private readonly TextBox _emplacement = new TextBox();
        private readonly TextBox _auteur = new TextBox();
        private readonly TextBox _description = new TextBox { Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };
        private readonly RadioButton _francais = new RadioButton { Text = "Français", AutoSize = true };
        private readonly RadioButton _anglais = new RadioButton { Text = "English", AutoSize = true };
        private readonly NumericUpDown _nombre = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 3, Width = 70 };
        private readonly Label _lblNombre = new Label { AutoSize = true };
        private readonly CheckBox _lisezMoi = new CheckBox { AutoSize = true, Checked = true };
        private readonly Label _apercuTitre = new Label { AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5f) };
        private readonly EditeurCode _apercu = new EditeurCode { Dock = DockStyle.Fill, ReadOnly = true };
        private readonly Label _chemin = new Label { AutoSize = false, Height = 20, AutoEllipsis = true };
        private readonly Label _erreur = new Label { AutoSize = false, Height = 20, AutoEllipsis = true };
        private readonly BoutonModerne _creer = new BoutonModerne { Accent = true, Height = 34, Width = 170 };
        private readonly BoutonModerne _annuler = new BoutonModerne { FondVisible = true, Height = 34, Width = 110 };
        private readonly BoutonModerne _parcourir = new BoutonModerne { FondVisible = true, Height = 26, Width = 100 };
        private readonly Font _policeTitreCarte = new Font("Segoe UI Semibold", 10f);
        private readonly Font _policeCarte = new Font("Segoe UI", 8.75f);
        private Theme _theme = ThemeManager.Courant;
        private readonly Label _sousTitre = new Label { AutoSize = true, Tag = "secondaire", Margin = new Padding(2, 0, 0, 12) };
        private readonly TableLayoutPanel _corps = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        private readonly TableLayoutPanel _colonneModeles = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 20, 0) };
        private readonly TableLayoutPanel _formulaire = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Margin = new Padding(0) };
        private bool? _large;

        /// <summary>Projet créé (après « Créer le projet »).</summary>
        public Projet ProjetCree { get; private set; }

        public FenetreNouveauProjet(bool anglais)
        {
            Text = Libelles.Tr("Nouveau projet", "New project");
            // Fenêtre redimensionnable : une grille place les éléments (plus de positions au pixel),
            // et la disposition passe sur une colonne quand la fenêtre est étroite (petit écran).
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true; MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1040, 660);
            MinimumSize = new Size(560, 520);
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };
            try { Icon = Owner?.Icon; } catch { }

            var racine = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(22, 14, 22, 14) };
            racine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            racine.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // ── En-tête ──────────────────────────────────────────────
            var titre = new Label { Text = Libelles.Tr("Créer un projet", "Create a project"), Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
            _sousTitre.Text = Libelles.Tr("Choisissez un modèle et nommez votre projet : AlgoCraft crée le dossier, les algorithmes déjà commentés et le fichier de projet.",
                                          "Choose a template and name your project: AlgoCraft creates the folder, the already commented algorithms and the project file.");
            racine.Controls.Add(titre, 0, 0);
            racine.Controls.Add(_sousTitre, 0, 1);

            // ── Modèles ──────────────────────────────────────────────
            _colonneModeles.Controls.Add(new Label { Text = Libelles.Tr("MODÈLE", "TEMPLATE"), Font = new Font("Segoe UI Semibold", 8.5f), AutoSize = true, Tag = "secondaire", Margin = new Padding(0, 0, 0, 4) }, 0, 0);
            _modeles.Dock = DockStyle.Fill;
            _modeles.Margin = new Padding(0);
            foreach (var m in ModelesProjet.Tous) _modeles.Items.Add(m);
            _modeles.DrawItem += DessinerModele;
            _modeles.SelectedIndexChanged += (s, e) => MettreAJour();
            _colonneModeles.Controls.Add(_modeles, 0, 1);

            // ── Formulaire ───────────────────────────────────────────
            void Ligne(string etiquette, Control champ, int ligne)
            {
                var l = new Label { Text = etiquette, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 6) };
                champ.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                champ.Margin = new Padding(0, 4, 0, 4);
                _formulaire.Controls.Add(l, 0, ligne);
                _formulaire.Controls.Add(champ, 1, ligne);
            }
            Ligne(Libelles.Tr("Nom du projet", "Project name"), _nom, 0);
            var ligneEmplacement = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, AutoSize = true, Margin = new Padding(0) };
            ligneEmplacement.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ligneEmplacement.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _emplacement.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _emplacement.Margin = new Padding(0, 0, 8, 0);
            _parcourir.Text = Libelles.Tr("Parcourir…", "Browse…");
            _parcourir.Margin = new Padding(0);
            ligneEmplacement.Controls.Add(_emplacement, 0, 0);
            ligneEmplacement.Controls.Add(_parcourir, 1, 0);
            Ligne(Libelles.Tr("Emplacement", "Location"), ligneEmplacement, 1);
            Ligne(Libelles.Tr("Auteur", "Author"), _auteur, 2);
            Ligne(Libelles.Tr("Description", "Description"), _description, 3);
            _lisezMoi.Text = Libelles.Tr("Créer un fichier LISEZ-MOI", "Create a README file");
            var options = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0) };
            foreach (var c in new Control[] { _francais, _anglais, _lisezMoi }) { c.Margin = new Padding(0, 2, 18, 2); options.Controls.Add(c); }
            Ligne(Libelles.Tr("Mots-clés", "Keywords"), options, 4);
            _lblNombre.Text = Libelles.Tr("Nombre d'exercices", "Number of exercises");
            _lblNombre.Anchor = AnchorStyles.Left; _lblNombre.Margin = new Padding(0, 6, 12, 6);
            _nombre.Anchor = AnchorStyles.Left; _nombre.Margin = new Padding(0, 4, 0, 4);
            _formulaire.Controls.Add(_lblNombre, 0, 5);
            _formulaire.Controls.Add(_nombre, 1, 5);
            _apercuTitre.Margin = new Padding(0, 10, 0, 4);
            _formulaire.Controls.Add(_apercuTitre, 0, 6);
            _formulaire.SetColumnSpan(_apercuTitre, 2);
            var cadreApercu = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0), MinimumSize = new Size(0, 120) };
            cadreApercu.Controls.Add(_apercu);
            _formulaire.Controls.Add(cadreApercu, 0, 7);
            _formulaire.SetColumnSpan(cadreApercu, 2);

            racine.Controls.Add(_corps, 0, 2);

            // ── Bas : chemin, erreur, boutons ───────────────────────
            var bas = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            bas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var infos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, AutoSize = true, Margin = new Padding(0, 0, 12, 0) };
            infos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _chemin.Dock = DockStyle.Fill; _chemin.Tag = "secondaire"; _chemin.Margin = new Padding(0, 0, 0, 2);
            _erreur.Dock = DockStyle.Fill; _erreur.Margin = new Padding(0);
            infos.Controls.Add(_chemin, 0, 0);
            infos.Controls.Add(_erreur, 0, 1);
            var boutons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
            _creer.Text = Libelles.Tr("Créer le projet", "Create the project");
            _annuler.Text = Libelles.Tr("Annuler", "Cancel");
            _creer.Margin = new Padding(0); _annuler.Margin = new Padding(0, 0, 10, 0);
            boutons.Controls.Add(_creer); boutons.Controls.Add(_annuler);
            bas.Controls.Add(infos, 0, 0);
            bas.Controls.Add(boutons, 1, 0);
            racine.Controls.Add(bas, 0, 3);
            Controls.Add(racine);
            AcceptButton = _creer;
            CancelButton = _annuler;

            Disposer(large: true);
            racine.Resize += (s, e) =>
            {
                // Le sous-titre revient à la ligne selon la largeur ; la grille passe sur une colonne si c'est étroit
                _sousTitre.MaximumSize = new Size(Math.Max(100, racine.ClientSize.Width - racine.Padding.Horizontal), 0);
                Disposer(racine.ClientSize.Width >= Adaptatif.D(this, 820));
            };
            Load += (s, e) => _modeles.ItemHeight = Math.Min(255, Adaptatif.D(_modeles, 70));
            Adaptatif.Activer(this);

            // ── Valeurs initiales ───────────────────────────────────
            string base_ = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AlgoCraft", Libelles.Tr("Projets", "Projects"));
            _emplacement.Text = base_;
            _nom.Text = NomLibre(base_, Libelles.Tr("MonProjet", "MyProject"));
            _auteur.Text = Environment.UserName;
            (anglais ? _anglais : _francais).Checked = true;
            _modeles.SelectedIndex = 0;

            foreach (Control c in new Control[] { _nom, _emplacement, _auteur, _description }) c.TextChanged += (s, e) => MettreAJour();
            _francais.CheckedChanged += (s, e) => MettreAJour();
            _nombre.ValueChanged += (s, e) => MettreAJour();
            _parcourir.Click += (s, e) =>
            {
                using var fbd = new FolderBrowserDialog { Description = Libelles.Tr("Dossier où créer le projet", "Folder where the project is created"), UseDescriptionForTitle = true };
                if (Directory.Exists(_emplacement.Text)) fbd.SelectedPath = _emplacement.Text;
                if (fbd.ShowDialog(this) == DialogResult.OK) _emplacement.Text = fbd.SelectedPath;
            };
            _creer.Click += (s, e) => Creer();
            _annuler.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            ThemeManager.Appliquer(this);
            AppliquerCouleurs();
            MettreAJour();
        }

        /// <summary>Modèles à gauche du formulaire (fenêtre large) ou au-dessus (fenêtre étroite).</summary>
        private void Disposer(bool large)
        {
            if (_colonneModeles.RowStyles.Count == 0)
            {
                _colonneModeles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                _colonneModeles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _colonneModeles.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                _formulaire.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                _formulaire.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                for (int k = 0; k < 7; k++) _formulaire.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _formulaire.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            }
            if (_large == large) return;
            _large = large;
            _corps.SuspendLayout();
            _corps.Controls.Clear();
            _corps.ColumnStyles.Clear();
            _corps.RowStyles.Clear();
            if (large)
            {
                _corps.ColumnCount = 2; _corps.RowCount = 1;
                _corps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
                _corps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
                _corps.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                _colonneModeles.Margin = new Padding(0, 0, 20, 0);
                _corps.Controls.Add(_colonneModeles, 0, 0);
                _corps.Controls.Add(_formulaire, 1, 0);
            }
            else
            {
                _corps.ColumnCount = 1; _corps.RowCount = 2;
                _corps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                _corps.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
                _corps.RowStyles.Add(new RowStyle(SizeType.Percent, 66));
                _colonneModeles.Margin = new Padding(0, 0, 0, 12);
                _corps.Controls.Add(_colonneModeles, 0, 0);
                _corps.Controls.Add(_formulaire, 0, 1);
            }
            _corps.ResumeLayout();
        }

        private static string NomLibre(string dossier, string nom)
        {
            string r = nom;
            for (int k = 2; Directory.Exists(Path.Combine(dossier, r)) && k < 1000; k++) r = nom + k;
            return r;
        }

        private ModelesProjet.Modele ModeleChoisi => _modeles.SelectedItem as ModelesProjet.Modele ?? ModelesProjet.Tous[0];

        private ModelesProjet.Parametres Parametres => new ModelesProjet.Parametres
        {
            Nom = string.IsNullOrWhiteSpace(_nom.Text) ? Libelles.Tr("MonProjet", "MyProject") : _nom.Text.Trim(),
            Auteur = _auteur.Text, Description = _description.Text, Anglais = _anglais.Checked, NbExercices = (int)_nombre.Value
        };

        private void MettreAJour()
        {
            var m = ModeleChoisi;
            _lblNombre.Visible = _nombre.Visible = m.AvecNombre;
            string erreur = Verifier();
            _erreur.Text = erreur ?? "";
            _creer.Enabled = erreur == null;
            string dossier = Path.Combine(_emplacement.Text.Trim(), Projet.NomFichierValide(_nom.Text));
            _chemin.Text = Libelles.Tr("Le projet sera créé dans : ", "The project will be created in: ") + dossier;
            try
            {
                var fichiers = m.Fichiers(Parametres);
                _apercuTitre.Text = Libelles.Tr("Aperçu : ", "Preview: ") + fichiers[0].nom +
                    (fichiers.Count > 1 ? Libelles.Tr($"  (+ {fichiers.Count - 1} autre(s) fichier(s))", $"  (+ {fichiers.Count - 1} more file(s))") : "");
                _apercu.ReadOnly = false;
                _apercu.Text = fichiers[0].code.Replace("\n", "\r\n");
                _apercu.ReadOnly = true;
            }
            catch (Exception ex) { Journal.Avertir("Aperçu du modèle de projet", ex); }
        }

        /// <summary>Message d'erreur à afficher, ou null si le projet peut être créé.</summary>
        private string Verifier()
        {
            if (string.IsNullOrWhiteSpace(_nom.Text)) return Libelles.Tr("Donnez un nom au projet.", "Give the project a name.");
            if (_nom.Text.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return Libelles.Tr("Le nom ne peut pas contenir ces caractères : \\ / : * ? \" < > |", "The name cannot contain these characters: \\ / : * ? \" < > |");
            if (string.IsNullOrWhiteSpace(_emplacement.Text)) return Libelles.Tr("Choisissez l'emplacement du projet.", "Choose the location of the project.");
            try
            {
                string dossier = Path.Combine(_emplacement.Text.Trim(), Projet.NomFichierValide(_nom.Text));
                if (Directory.Exists(dossier) && Directory.EnumerateFileSystemEntries(dossier).Any())
                    return Libelles.Tr("Un dossier de ce nom existe déjà à cet emplacement : choisissez un autre nom.", "A folder with this name already exists here: choose another name.");
            }
            catch (Exception) { return Libelles.Tr("Emplacement invalide.", "Invalid location."); }
            return null;
        }

        private void Creer()
        {
            string erreur = Verifier();
            if (erreur != null) { _erreur.Text = erreur; return; }
            try
            {
                ProjetCree = Projet.Creer(_emplacement.Text.Trim(), Parametres, ModeleChoisi, _lisezMoi.Checked);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                _erreur.Text = ex.Message;
                Journal.Avertir("Création du projet", ex);
            }
        }

        // ── Dessin des cartes de modèles ─────────────────────────────

        private void DessinerModele(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var m = (ModelesProjet.Modele)_modeles.Items[e.Index];
            bool en = Libelles.Anglais;
            bool choisi = (e.State & DrawItemState.Selected) != 0;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var fond = new SolidBrush(_theme.FondPanneau)) g.FillRectangle(fond, e.Bounds);
            float k = _modeles.DeviceDpi / 96f;
            int D(int v) => (int)Math.Round(v * k);
            var carte = new Rectangle(e.Bounds.X + D(2), e.Bounds.Y + D(3), e.Bounds.Width - D(6), e.Bounds.Height - D(6));
            using (var chemin = Arrondi(carte, D(8)))
            {
                using (var b = new SolidBrush(choisi ? Melanger(_theme.Fond, _theme.Accent, _theme.EstSombre ? 0.25f : 0.10f) : _theme.Fond)) g.FillPath(b, chemin);
                using (var p = new Pen(choisi ? _theme.Accent : _theme.Bordure, choisi ? 1.6f : 1f)) g.DrawPath(p, chemin);
            }
            var rond = new Rectangle(carte.X + D(12), carte.Y + (carte.Height - D(34)) / 2, D(34), D(34));
            using (var b = new SolidBrush(Melanger(_theme.Fond, _theme.Accent, 0.18f))) g.FillEllipse(b, rond);
            var zoneIcone = new RectangleF(rond.X + D(7), rond.Y + D(7), rond.Width - D(14), rond.Height - D(14));
            Icones.Dessiner(g, m.Glyphe, _theme.Accent, zoneIcone);
            TextRenderer.DrawText(g, m.Titre(en), _policeTitreCarte, new Rectangle(carte.X + D(56), carte.Y + D(7), carte.Width - D(62), D(20)), _theme.Texte, TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, m.Description(en), _policeCarte, new Rectangle(carte.X + D(56), carte.Y + D(27), carte.Width - D(64), carte.Height - D(30)), _theme.TexteSecondaire,
                TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }

        private static GraphicsPath Arrondi(Rectangle r, int rayon)
        {
            var p = new GraphicsPath();
            int d = rayon * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static Color Melanger(Color a, Color b, float t) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        private void AppliquerCouleurs()
        {
            _theme = ThemeManager.Courant;
            BackColor = _theme.FondPanneau;
            ForeColor = _theme.Texte;
            _modeles.BackColor = _theme.FondPanneau;
            void Secondaires(Control parent)
            {
                foreach (Control c in parent.Controls)
                {
                    if (c is Label l && (l.Tag as string) == "secondaire") l.ForeColor = _theme.TexteSecondaire;
                    Secondaires(c);
                }
            }
            Secondaires(this);
            _erreur.ForeColor = _theme.Erreur;
            foreach (var t in new[] { _nom, _emplacement, _auteur, _description }) { t.BackColor = _theme.FondSaisie; t.ForeColor = _theme.Texte; t.BorderStyle = BorderStyle.FixedSingle; }
            _apercu.AppliquerTheme(_theme);
            _modeles.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _policeTitreCarte.Dispose(); _policeCarte.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
