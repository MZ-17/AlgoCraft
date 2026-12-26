using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Contrôle qui sait se colorer lui-même : <see cref="ThemeManager.Appliquer(Control)"/> lui délègue
    /// le travail et ne descend pas dans ses contrôles enfants.
    /// </summary>
    public interface IControleTheme
    {
        void AppliquerTheme(Theme theme);
    }

    /// <summary>
    /// Thème courant de l'application et application des couleurs aux fenêtres.
    /// Version 3 : le thème est une <see cref="Theme"/> complète (interface + éditeur + coloration).
    /// L'API d'origine (BackColor, ForeColor, PanelColor, ButtonColor, ThemeChanged, AppliquerThemeWhite/Dark/BlueNight)
    /// est conservée : FormNouveauProjet et le code existant continuent de fonctionner sans modification.
    /// </summary>
    public static class ThemeManager
    {
        /// <summary>Thème actif.</summary>
        public static Theme Courant { get; private set; } = Theme.Clair;

        // ── API d'origine (couleurs simples) ───────────────────────────────
        public static Color BackColor { get; set; } = Color.White;
        public static Color ForeColor { get; set; } = Color.Black;
        public static Color PanelColor { get; set; } = Color.FromArgb(153, 180, 209);
        public static Color ButtonColor { get; set; } = Color.FromArgb(153, 180, 209);

        /// <summary>Déclenché après chaque changement de thème.</summary>
        public static event Action ThemeChanged;

        /// <summary>Applique un thème complet à toute l'application.</summary>
        public static void AppliquerTheme(Theme theme)
        {
            Courant = theme ?? Theme.Clair;
            BackColor = Courant.Fond;
            ForeColor = Courant.Texte;
            PanelColor = Courant.FondPanneau;
            ButtonColor = Courant.FondSurvol;
            ThemeChanged?.Invoke();
        }

        /// <summary>Ancienne signature : quatre couleurs. Le reste de la palette vient du thème le plus proche.</summary>
        public static void AppliquerTheme(Color backColor, Color foreColor, Color panelColor, Color buttonColor)
        {
            bool sombre = backColor.GetBrightness() < 0.5f;
            Courant = sombre ? Theme.Sombre : Theme.Clair;
            BackColor = backColor;
            ForeColor = foreColor;
            PanelColor = panelColor;
            ButtonColor = buttonColor;
            ThemeChanged?.Invoke();
        }

        public static void AppliquerThemeWhite() => AppliquerTheme(Theme.Clair);
        public static void AppliquerThemeDark() => AppliquerTheme(Theme.Sombre);
        public static void AppliquerThemeBlueNight() => AppliquerTheme(Theme.NuitBleue);

        /// <summary>Retrouve un thème par son nom (préférences enregistrées) ; thème clair par défaut.</summary>
        public static Theme ParNom(string nom)
        {
            foreach (var t in Theme.Tous)
                if (string.Equals(t.Nom, nom, StringComparison.OrdinalIgnoreCase)) return t;
            return Theme.AlgoCraftClair;
        }

        // ── Application des couleurs à une fenêtre ─────────────────────────

        /// <summary>
        /// Colore une fenêtre (ou un contrôle) et tous ses enfants avec le thème courant.
        /// Les contrôles qui implémentent <see cref="IControleTheme"/> se colorent eux-mêmes.
        /// Un contrôle dont Tag vaut "theme:ignorer" est laissé tel quel (dessins personnalisés).
        /// </summary>
        public static void Appliquer(Control racine)
        {
            Appliquer(racine, Courant);
            AccorderBarresDefilement(racine, Courant);
        }

        public static void Appliquer(Control c, Theme t)
        {
            if (c == null || t == null) return;
            if (c.Tag is string tag && tag == "theme:ignorer") return;

            if (c is IControleTheme ct) { ct.AppliquerTheme(t); return; }

            switch (c)
            {
                case Form f:
                    f.BackColor = t.Fond; f.ForeColor = t.Texte;
                    AppliquerBarreTitre(f, t);
                    break;
                case ToolStrip ts:
                    ts.Renderer = new RenduModerne(t);
                    ts.BackColor = t.FondBarre; ts.ForeColor = t.Texte;
                    foreach (ToolStripItem item in ts.Items) AppliquerItem(item, t);
                    break;
                case TextBoxBase tb:
                    tb.BackColor = t.FondSaisie; tb.ForeColor = t.Texte;
                    break;
                case ListBox lb:
                    lb.BackColor = t.FondSaisie; lb.ForeColor = t.Texte;
                    break;
                case ComboBox cb:
                    cb.BackColor = t.FondSaisie; cb.ForeColor = t.Texte; cb.FlatStyle = FlatStyle.Flat;
                    break;
                case ListView lv:
                    lv.BackColor = t.FondSaisie; lv.ForeColor = t.Texte;
                    break;
                case TreeView tv:
                    tv.BackColor = t.FondSaisie; tv.ForeColor = t.Texte; tv.LineColor = t.Bordure;
                    break;
                case DataGridView dg:
                    dg.BackgroundColor = t.Fond; dg.GridColor = t.Bordure;
                    dg.DefaultCellStyle.BackColor = t.FondSaisie; dg.DefaultCellStyle.ForeColor = t.Texte;
                    dg.DefaultCellStyle.SelectionBackColor = t.FondSelection; dg.DefaultCellStyle.SelectionForeColor = t.Texte;
                    dg.ColumnHeadersDefaultCellStyle.BackColor = t.FondBarre; dg.ColumnHeadersDefaultCellStyle.ForeColor = t.Texte;
                    dg.EnableHeadersVisualStyles = false;
                    break;
                case Button b:
                    bool accent = b.Tag is string tb2 && tb2 == "accent";
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderColor = accent ? t.Accent : t.Bordure;
                    b.FlatAppearance.MouseOverBackColor = accent ? t.AccentSurvol : t.FondSurvol;
                    b.FlatAppearance.MouseDownBackColor = accent ? t.Accent : t.FondSelection;
                    b.BackColor = accent ? t.Accent : t.FondBarre;
                    b.ForeColor = accent ? t.TexteSurAccent : t.Texte;
                    b.UseVisualStyleBackColor = false;
                    break;
                case Label l:
                    l.ForeColor = l.Tag is string tl && tl == "secondaire" ? t.TexteSecondaire : t.Texte;
                    l.BackColor = Color.Transparent;
                    break;
                case CheckBox or RadioButton:
                    c.ForeColor = t.Texte; c.BackColor = Color.Transparent;
                    break;
                case PictureBox:
                    break;
                case TabPage tp:
                    tp.BackColor = t.Fond; tp.ForeColor = t.Texte; tp.UseVisualStyleBackColor = false;
                    break;
                default:
                    // Panneaux, GroupBox, SplitContainer…
                    c.BackColor = c.Tag is string tp2 && tp2 == "panneau" ? t.FondPanneau : t.Fond;
                    c.ForeColor = t.Texte;
                    break;
            }

            if (c.ContextMenuStrip != null) Appliquer(c.ContextMenuStrip, t);
            foreach (Control enfant in c.Controls) Appliquer(enfant, t);
        }

        // ── Barres de défilement ───────────────────────────────────────────

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string application, string classes);

        /// <summary>
        /// Barres de défilement sombres avec un thème sombre (Windows 10 1809 et suivants) : elles restaient blanches
        /// dans l'éditeur, la traduction et l'explorateur. Parcourt tous les enfants, même ceux d'un <see cref="IControleTheme"/>.
        /// </summary>
        public static void AccorderBarresDefilement(Control c, Theme t)
        {
            if (c == null || t == null) return;
            if (c is ScintillaNET.Scintilla or ListBox or ListView or TreeView or RichTextBox or TextBox { Multiline: true } or ScrollableControl { AutoScroll: true })
            {
                c.HandleCreated -= SurHandleDefilement;
                c.HandleCreated += SurHandleDefilement;   // handle créé plus tard ou recréé
                if (c.IsHandleCreated) AccorderHandle(c, t);
            }
            foreach (Control enfant in c.Controls) AccorderBarresDefilement(enfant, t);
        }

        private static void SurHandleDefilement(object sender, EventArgs e) => AccorderHandle((Control)sender, Courant);

        private static void AccorderHandle(Control c, Theme t)
        {
            // null : thème normal de Windows
            try { SetWindowTheme(c.Handle, t.EstSombre ? "DarkMode_Explorer" : null, null); }
            catch (Exception ex) { Journal.Avertir("Barres de défilement", ex); }
        }

        private static void AppliquerItem(ToolStripItem item, Theme t)
        {
            item.ForeColor = t.Texte;
            if (item is ToolStripDropDownItem dd)
            {
                dd.DropDown.Renderer = new RenduModerne(t);
                dd.DropDown.BackColor = t.FondBarre;
                foreach (ToolStripItem sous in dd.DropDownItems) AppliquerItem(sous, t);
            }
            if (item is ToolStripComboBox cb)
            {
                cb.ComboBox.BackColor = t.FondSaisie; cb.ComboBox.ForeColor = t.Texte; cb.FlatStyle = FlatStyle.Flat;
            }
            if (item is ToolStripTextBox tx)
            {
                tx.BackColor = t.FondSaisie; tx.ForeColor = t.Texte;
            }
        }

        // ── Barre de titre sombre (Windows 10 20H1+ / Windows 11) ───────────

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_ANCIEN = 19;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        /// <summary>Accorde la barre de titre Windows au thème (sombre ou claire, couleur de fond sur Windows 11).</summary>
        public static void AppliquerBarreTitre(Form f, Theme t)
        {
            if (f == null) return;
            if (!f.IsHandleCreated)
            {
                f.HandleCreated -= SurHandleCree;
                f.HandleCreated += SurHandleCree;
                return;
            }
            try
            {
                int sombre = t.EstSombre ? 1 : 0;
                if (DwmSetWindowAttribute(f.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref sombre, sizeof(int)) != 0)
                    DwmSetWindowAttribute(f.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_ANCIEN, ref sombre, sizeof(int));
                int fond = ColorTranslator.ToWin32(t.FondBarre);
                int texte = ColorTranslator.ToWin32(t.Texte);
                DwmSetWindowAttribute(f.Handle, DWMWA_CAPTION_COLOR, ref fond, sizeof(int));   // ignoré avant Windows 11
                DwmSetWindowAttribute(f.Handle, DWMWA_TEXT_COLOR, ref texte, sizeof(int));
            }
            catch (Exception ex)
            {
                // dwmapi absent (très ancien Windows) : la barre reste celle du système
                Journal.Avertir("Barre de titre", ex);
            }
        }

        private static void SurHandleCree(object sender, EventArgs e)
        {
            if (sender is Form f) { f.HandleCreated -= SurHandleCree; AppliquerBarreTitre(f, Courant); }
        }
    }
}
