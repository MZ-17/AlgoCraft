using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Fenêtre de crédits — liste tous les contributeurs du projet AlgoCraft.
    /// </summary>
    public sealed class FormCredits : Form
    {
        // ── Palette ───────────────────────────────────────────────────────────
        private static readonly Color FOND        = Color.FromArgb(18, 20, 30);
        private static readonly Color FOND_CARTE  = Color.FromArgb(28, 32, 48);
        private static readonly Color BORDURE     = Color.FromArgb(0, 180, 150);
        private static readonly Color OR          = Color.FromArgb(255, 200, 60);
        private static readonly Color ACCENT      = Color.FromArgb(0, 210, 175);
        private static readonly Color TEXTE       = Color.FromArgb(210, 220, 240);
        private static readonly Color TEXTE_FAIBLE= Color.FromArgb(130, 150, 180);

        public FormCredits()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            this.Text            = "AlgoCraft — Crédits & Équipe";
            this.Size            = new Size(700, 760);
            this.MinimumSize     = new Size(600, 600);
            this.StartPosition   = FormStartPosition.CenterScreen;
            this.BackColor       = FOND;
            this.ForeColor       = TEXTE;
            this.Font            = new Font("Segoe UI", 9.5f);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox     = false;

            // ── Panneau scrollable central ────────────────────────────────────
            var scroll = new Panel
            {
                Dock          = DockStyle.Fill,
                AutoScroll    = true,
                BackColor     = FOND,
                Padding       = new Padding(30, 20, 30, 20),
            };

            var stack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents  = false,
                AutoSize      = true,
                Width         = 620,
                BackColor     = FOND,
            };

            // ── En-tête ───────────────────────────────────────────────────────
            stack.Controls.Add(Titre("AlgoCraft", 32, OR, FontStyle.Bold));
            stack.Controls.Add(Titre("Éditeur pédagogique de pseudocode algorithmique", 11, TEXTE_FAIBLE, FontStyle.Italic));
            stack.Controls.Add(Spacer(18));
            stack.Controls.Add(Separateur());
            stack.Controls.Add(Spacer(14));

            // ── Description ───────────────────────────────────────────────────
            stack.Controls.Add(Paragraphe(
                "Ce logiciel a été conçu et développé pendant 3 ans par les étudiants " +
                "de TIPAM et TIPDA dans le cadre du cours de Programmation Multicouches " +
                "sous .NET, dispensé par leur enseignant.",
                TEXTE_FAIBLE));
            stack.Controls.Add(Spacer(20));

            // ── Enseignant ────────────────────────────────────────────────────
            stack.Controls.Add(SectionTitre("ENSEIGNANT RESPONSABLE"));
            stack.Controls.Add(Spacer(8));
            stack.Controls.Add(CarteEnseignant("NDJE MAN"));
            stack.Controls.Add(Spacer(24));

            // ── TIPAM 2 ───────────────────────────────────────────────────────
            stack.Controls.Add(SectionTitre("TIPAM 2   ·   PROMOTION 2024 – 2026"));
            stack.Controls.Add(Spacer(8));

            string[] tipam2 = {
                "BANGFOFACK BRYAND RAYOL",
                "EKO YANNICK LOUIS PHILIPPE",
                "NGAMKAM KAMGANG LINDSAY",
                "TAYOUO YAN COLING",
                "ZUTEU HENRY WILLIAM",
            };
            foreach (var nom in tipam2)
                stack.Controls.Add(CarteEtudiant(nom));

            stack.Controls.Add(Spacer(24));

            // ── TIPDA-1 ───────────────────────────────────────────────────────
            stack.Controls.Add(SectionTitre("TIPDA-1   ·   PROMOTION 2025 – 2026"));
            stack.Controls.Add(Spacer(8));

            string[] tipda1 = {
                "ESSOME NGWETHE ESPOIR",
                "KAMDEM FOTSO ALAN",
                "MEKUEKO WILFRIED",
                "NGOUNGA MOUNPOU FARIDA",
                "OBIOYO BOULOU ROSALIE",
            };
            foreach (var nom in tipda1)
                stack.Controls.Add(CarteEtudiant(nom));

            stack.Controls.Add(Spacer(28));
            stack.Controls.Add(Separateur());
            stack.Controls.Add(Spacer(14));

            // ── Pied de page ──────────────────────────────────────────────────
            stack.Controls.Add(Titre($"Version 2.19  ·  © {DateTime.Now.Year} AlgoCraft", 9, TEXTE_FAIBLE, FontStyle.Regular));
            stack.Controls.Add(Spacer(10));

            scroll.Controls.Add(stack);
            this.Controls.Add(scroll);

            // ── Bouton Fermer (barre inférieure) ─────────────────────────────
            var barreInf = new Panel
            {
                Height    = 52,
                Dock      = DockStyle.Bottom,
                BackColor = Color.FromArgb(22, 26, 38),
                Padding   = new Padding(0, 8, 20, 8),
            };

            var btnFermer = new Button
            {
                Text      = "Fermer",
                Width     = 110,
                Height    = 34,
                Anchor    = AnchorStyles.Right,
                BackColor = BORDURE,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Segoe UI Semibold", 9.5f),
                Cursor    = Cursors.Hand,
            };
            btnFermer.FlatAppearance.BorderSize = 0;
            btnFermer.Click += (s, e) => this.Close();

            barreInf.Controls.Add(btnFermer);
            btnFermer.Left = barreInf.Width - btnFermer.Width - 20;
            btnFermer.Top  = 9;
            barreInf.Resize += (s, e) =>
                btnFermer.Left = barreInf.Width - btnFermer.Width - 20;

            this.Controls.Add(barreInf);

            this.KeyPreview = true;
            this.KeyDown   += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };
        }

        // ── Fabriques de contrôles ────────────────────────────────────────────

        private Label Titre(string texte, float taille, Color couleur, FontStyle style)
        {
            return new Label
            {
                Text      = texte,
                AutoSize  = true,
                ForeColor = couleur,
                BackColor = Color.Transparent,
                Font      = new Font("Segoe UI", taille, style),
                Margin    = new Padding(0, 0, 0, 4),
            };
        }

        private Label Paragraphe(string texte, Color couleur)
        {
            return new Label
            {
                Text      = texte,
                Width     = 600,
                AutoSize  = false,
                AutoEllipsis = false,
                ForeColor = couleur,
                BackColor = Color.Transparent,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Height    = 56,
                Margin    = new Padding(0, 0, 0, 4),
            };
        }

        private Label SectionTitre(string texte)
        {
            return new Label
            {
                Text      = texte,
                AutoSize  = true,
                ForeColor = ACCENT,
                BackColor = Color.Transparent,
                Font      = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                Margin    = new Padding(0, 0, 0, 2),
            };
        }

        private Panel CarteEtudiant(string nom)
        {
            var carte = new Panel
            {
                Width     = 600,
                Height    = 38,
                BackColor = FOND_CARTE,
                Margin    = new Padding(0, 0, 0, 4),
            };

            var lbl = new Label
            {
                Text      = nom,
                AutoSize  = false,
                Width     = 580,
                Height    = 38,
                Left      = 16,
                Top       = 0,
                ForeColor = TEXTE,
                BackColor = Color.Transparent,
                Font      = new Font("Consolas", 9.5f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
            };

            // Barre latérale colorée
            var barre = new Panel
            {
                Width     = 4,
                Height    = 38,
                Left      = 0,
                Top       = 0,
                BackColor = BORDURE,
            };

            carte.Controls.Add(lbl);
            carte.Controls.Add(barre);
            return carte;
        }

        private Panel CarteEnseignant(string nom)
        {
            var carte = new Panel
            {
                Width     = 600,
                Height    = 50,
                BackColor = Color.FromArgb(30, 45, 40),
                Margin    = new Padding(0, 0, 0, 4),
            };

            var lbl = new Label
            {
                Text      = nom,
                AutoSize  = false,
                Width     = 560,
                Height    = 50,
                Left      = 16,
                Top       = 0,
                ForeColor = OR,
                BackColor = Color.Transparent,
                Font      = new Font("Consolas", 11f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
            };

            var barre = new Panel
            {
                Width     = 4,
                Height    = 50,
                Left      = 0,
                Top       = 0,
                BackColor = OR,
            };

            carte.Controls.Add(lbl);
            carte.Controls.Add(barre);
            return carte;
        }

        private Panel Separateur()
        {
            return new Panel
            {
                Width     = 600,
                Height    = 1,
                BackColor = Color.FromArgb(50, 65, 90),
                Margin    = new Padding(0, 4, 0, 4),
            };
        }

        private Panel Spacer(int hauteur)
        {
            return new Panel
            {
                Width     = 600,
                Height    = hauteur,
                BackColor = Color.Transparent,
            };
        }
    }
}
