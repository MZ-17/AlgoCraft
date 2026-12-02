using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Barre d'outils des fenêtres secondaires (algorigramme, visualisation, partage) :
    /// fond de barre, bordure basse, boutons modernes alignés à gauche et zone à droite.
    /// </summary>
    public sealed class BarreOutils : PanneauBordure, IControleTheme
    {
        public FlowLayoutPanel Gauche { get; } = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, WrapContents = false, AutoSize = false,
            Padding = new Padding(8, 7, 0, 0), Margin = Padding.Empty
        };
        public FlowLayoutPanel Droite { get; } = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 7, 8, 0), Margin = Padding.Empty
        };

        public BarreOutils(DockStyle dock = DockStyle.Top)
        {
            Dock = dock; Height = 44;
            Bordures = dock == DockStyle.Bottom ? AnchorStyles.Top : AnchorStyles.Bottom;
            Controls.Add(Gauche);
            Controls.Add(Droite);
            AppliquerTheme(ThemeManager.Courant);
        }

        public void AppliquerTheme(Theme t)
        {
            BackColor = t.FondBarre; CouleurBordure = t.Bordure;
            Gauche.BackColor = Droite.BackColor = t.FondBarre;
            foreach (Control c in Gauche.Controls) ThemeManager.Appliquer(c, t);
            foreach (Control c in Droite.Controls) ThemeManager.Appliquer(c, t);
            foreach (Control c in Gauche.Controls) if (c is Label l) l.BackColor = t.FondBarre;
            foreach (Control c in Droite.Controls) if (c is Label l) l.BackColor = t.FondBarre;
            Invalidate();
        }
    }

    /// <summary>Petites fabriques communes aux fenêtres secondaires.</summary>
    public static class FenetreOutils
    {
        public static string L(string fr, string en) => Libelles.Anglais ? en : fr;

        public static BoutonModerne Bouton(string texte, string glyphe, EventHandler clic, ToolTip bulles = null, string bulle = null, bool accent = false)
        {
            var b = new BoutonModerne { Text = texte, Glyphe = glyphe, Accent = accent, FondVisible = !accent, Margin = new Padding(0, 0, 6, 0) };
            b.Size = b.GetPreferredSize(Size.Empty);
            b.Height = 30;
            if (clic != null) b.Click += clic;
            if (bulles != null && !string.IsNullOrEmpty(bulle)) bulles.SetToolTip(b, bulle);
            return b;
        }

        public static BoutonModerne Icone(string glyphe, EventHandler clic, ToolTip bulles, string bulle)
        {
            var b = new BoutonModerne { Glyphe = glyphe, Width = 32, Height = 30, Margin = new Padding(0, 0, 4, 0) };
            if (clic != null) b.Click += clic;
            bulles?.SetToolTip(b, bulle);
            return b;
        }

        public static Control Separateur() =>
            new Panel { Width = 1, Height = 22, Margin = new Padding(6, 4, 10, 0), Tag = "separateur" };

        public static Label Etiquette(string texte, bool secondaire = true, int largeur = 0) => new Label
        {
            Text = texte, AutoSize = largeur == 0, Width = largeur, Height = 30, TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 6, 0), Tag = secondaire ? "secondaire" : null, Font = new Font("Segoe UI", 9f)
        };

        /// <summary>Colore les séparateurs (panneaux marqués « separateur ») d'une fenêtre.</summary>
        public static void ColorerSeparateurs(Control racine, Theme t)
        {
            foreach (Control c in racine.Controls)
            {
                if (c.Tag is string s && s == "separateur") c.BackColor = t.Bordure;
                ColorerSeparateurs(c, t);
            }
        }

        /// <summary>Applique le thème courant à une fenêtre et la tient à jour quand il change.</summary>
        public static void SuivreTheme(Form f, Action apres = null)
        {
            void Appliquer()
            {
                ThemeManager.Appliquer(f);
                ColorerSeparateurs(f, ThemeManager.Courant);
                apres?.Invoke();
            }
            Appliquer();
            ThemeManager.ThemeChanged += Appliquer;
            f.FormClosed += (s, e) => ThemeManager.ThemeChanged -= Appliquer;
        }
    }
}
