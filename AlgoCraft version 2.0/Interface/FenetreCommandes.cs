using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Palette de commandes (version 4.12), comme dans Visual Studio Code :
    ///  • Ctrl+Maj+P : toutes les commandes des menus et de l'éditeur, et les insertions de la palette ;
    ///  • Ctrl+P : ouverture rapide d'un fichier (ouverts, récents, du projet) ;
    ///  • « @ » : aller à une fonction, une procédure ou une variable ; « : » suivi d'un numéro : aller à la ligne.
    /// On tape quelques lettres (sans se soucier des accents ni des majuscules), ↑ ↓ pour choisir, Entrée pour exécuter.
    /// </summary>
    public sealed class FenetreCommandes : Form
    {
        public sealed class Element
        {
            public string Titre, Detail, Raccourci;
            public Action Action;
            internal int Score;
        }

        /// <summary>Sources des éléments selon le préfixe tapé (« &gt; » commandes, « @ » symboles, rien : fichiers).</summary>
        public Func<IEnumerable<Element>> Commandes, Fichiers, Symboles;
        /// <summary>Aller à une ligne (préfixe « : »).</summary>
        public Action<int> AllerALaLigne;

        private readonly TextBox _saisie = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 11f) };
        private readonly ListBox _liste = new ListBox { DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 30, BorderStyle = BorderStyle.None, IntegralHeight = false };
        private readonly Label _aide = new Label { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), Font = new Font("Segoe UI", 8.5f) };
        private readonly Font _police = new Font("Segoe UI", 9.75f);
        private readonly Font _policeDetail = new Font("Segoe UI", 8.5f);
        private Theme _theme = ThemeManager.Courant;
        private List<Element> _tous = new List<Element>();
        private string _mode = "";
        private readonly Panel _cadreSaisie;

        public FenetreCommandes()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            Size = new Size(640, 420);
            Padding = new Padding(1);
            _cadreSaisie = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(12, 10, 12, 4) };
            _saisie.Dock = DockStyle.Fill;
            _cadreSaisie.Controls.Add(_saisie);
            _liste.Dock = DockStyle.Fill;
            Controls.Add(_liste);
            Controls.Add(_aide);
            Controls.Add(_cadreSaisie);
            _saisie.TextChanged += (s, e) => Filtrer();
            _liste.DrawItem += Dessiner;
            _liste.MouseClick += (s, e) => { int i = _liste.IndexFromPoint(e.Location); if (i >= 0) { _liste.SelectedIndex = i; Executer(); } };
            Deactivate += (s, e) => Close();
            KeyDown += (s, e) =>
            {
                switch (e.KeyCode)
                {
                    case Keys.Escape: Close(); e.Handled = true; break;
                    case Keys.Enter: Executer(); e.Handled = e.SuppressKeyPress = true; break;
                    case Keys.Down: Deplacer(+1); e.Handled = true; break;
                    case Keys.Up: Deplacer(-1); e.Handled = true; break;
                    case Keys.PageDown: Deplacer(+10); e.Handled = true; break;
                    case Keys.PageUp: Deplacer(-10); e.Handled = true; break;
                }
            };
            AppliquerTheme();
        }

        /// <summary>Ouvre la palette sous la barre de menus de la fenêtre, avec un texte initial (« &gt; » pour les commandes).</summary>
        public void Ouvrir(Form proprietaire, string texteInitial)
        {
            // Tailles à l'échelle du zoom Windows, et limitées à la fenêtre (petit écran, fenêtre réduite)
            var zone = proprietaire.RectangleToScreen(proprietaire.ClientRectangle);
            float k = proprietaire.DeviceDpi / 96f;
            int D(int v) => (int)Math.Round(v * k);
            _cadreSaisie.Height = D(40);
            _cadreSaisie.Padding = new Padding(D(12), D(10), D(12), D(4));
            _aide.Height = D(24);
            _liste.ItemHeight = Math.Min(255, D(30));
            int marge = D(12);
            Width = Math.Max(Math.Min(D(420), zone.Width - 2 * marge), Math.Min(D(720), Math.Min(zone.Width / 2 + D(120), zone.Width - 2 * marge)));
            int haut = Math.Min(D(56), Math.Max(0, zone.Height / 10));
            Height = Math.Max(D(160), Math.Min(D(420), zone.Height - haut - marge));
            var ecran = Screen.FromControl(proprietaire).WorkingArea;
            int x = zone.Left + (zone.Width - Width) / 2, y = zone.Top + haut;
            Location = new Point(Math.Max(ecran.Left, Math.Min(x, ecran.Right - Width)), Math.Max(ecran.Top, Math.Min(y, ecran.Bottom - Height)));
            Show(proprietaire);
            _saisie.Text = texteInitial;
            _saisie.SelectionStart = _saisie.TextLength;
            _saisie.Focus();
            Filtrer();
        }

        private static string Simplifier(string s)
        {
            var d = (s ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (char c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        /// <summary>Score de correspondance : texte contenu (mieux au début d'un mot), sinon lettres dans l'ordre ; -1 si absent.</summary>
        private static int Score(string texte, string requete)
        {
            if (requete.Length == 0) return 1;
            string t = Simplifier(texte);
            int i = t.IndexOf(requete, StringComparison.Ordinal);
            if (i == 0) return 1000 - t.Length;
            if (i > 0) return (char.IsLetterOrDigit(t[i - 1]) ? 600 : 800) - t.Length;
            // Toutes les lettres, dans l'ordre (« nvf » trouve « Nouveau fichier »)
            int k = 0;
            foreach (char c in t) if (k < requete.Length && c == requete[k]) k++;
            return k == requete.Length ? 200 - t.Length : -1;
        }

        private void Filtrer()
        {
            string texte = _saisie.Text;
            string mode = texte.StartsWith(">") ? ">" : texte.StartsWith("@") ? "@" : texte.StartsWith(":") ? ":" : "";
            if (mode != _mode || _tous.Count == 0)
            {
                _mode = mode;
                _tous = (mode switch
                {
                    ">" => Commandes?.Invoke(),
                    "@" => Symboles?.Invoke(),
                    ":" => Enumerable.Empty<Element>(),
                    _ => Fichiers?.Invoke(),
                } ?? Enumerable.Empty<Element>()).ToList();
            }
            string requete = Simplifier(texte.Substring(mode.Length).Trim());
            _liste.BeginUpdate();
            _liste.Items.Clear();
            if (mode == ":")
            {
                if (int.TryParse(requete, out int n) && n > 0)
                    _liste.Items.Add(new Element { Titre = Libelles.Tr($"Aller à la ligne {n}", $"Go to line {n}"), Action = () => AllerALaLigne?.Invoke(n) });
            }
            else
            {
                foreach (var e in _tous)
                    e.Score = Math.Max(Score(e.Titre, requete), Score(e.Detail ?? "", requete) - 300);
                foreach (var e in _tous.Where(e => e.Score >= 0).OrderByDescending(e => e.Score).Take(300)) _liste.Items.Add(e);
            }
            if (_liste.Items.Count > 0) _liste.SelectedIndex = 0;
            _liste.EndUpdate();
            _aide.Text = mode switch
            {
                ">" => Libelles.Tr("Commandes · Entrée : exécuter · Échap : fermer · effacez « > » pour ouvrir un fichier", "Commands · Enter: run · Esc: close · remove '>' to open a file"),
                "@" => Libelles.Tr("Fonctions, procédures et variables du fichier", "Functions, procedures and variables of the file"),
                ":" => Libelles.Tr("Tapez un numéro de ligne", "Type a line number"),
                _ => Libelles.Tr("Fichiers · « > » commandes · « @ » symboles · « : » aller à la ligne", "Files · '>' commands · '@' symbols · ':' go to line"),
            };
            if (_liste.Items.Count == 0 && mode != ":")
                _aide.Text = Libelles.Tr("Aucun résultat", "No result");
        }

        private void Deplacer(int pas)
        {
            if (_liste.Items.Count == 0) return;
            _liste.SelectedIndex = Math.Clamp((_liste.SelectedIndex < 0 ? 0 : _liste.SelectedIndex) + pas, 0, _liste.Items.Count - 1);
        }

        private void Executer()
        {
            if (!(_liste.SelectedItem is Element e)) return;
            var action = e.Action;
            Close();
            // Après la fermeture : la commande peut ouvrir une boîte de dialogue ou donner le focus à l'éditeur
            if (Owner != null && !Owner.IsDisposed) Owner.BeginInvoke(new Action(() =>
            {
                try { action?.Invoke(); }
                catch (Exception ex) { Journal.Avertir("Palette de commandes", ex); }
            }));
        }

        private void Dessiner(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var el = (Element)_liste.Items[e.Index];
            bool choisi = (e.State & DrawItemState.Selected) != 0;
            using (var fond = new SolidBrush(choisi ? _theme.FondSelection : _theme.FondPanneau)) e.Graphics.FillRectangle(fond, e.Bounds);
            if (choisi) using (var b = new SolidBrush(_theme.Accent)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y + 4, 3, e.Bounds.Height - 8);
            int droite = e.Bounds.Right - 12;
            if (!string.IsNullOrEmpty(el.Raccourci))
            {
                var t = TextRenderer.MeasureText(el.Raccourci, _policeDetail);
                var r = new Rectangle(droite - t.Width - 8, e.Bounds.Y + 6, t.Width + 8, e.Bounds.Height - 12);
                using (var b = new SolidBrush(_theme.FondSurvol)) e.Graphics.FillRectangle(b, r);
                TextRenderer.DrawText(e.Graphics, el.Raccourci, _policeDetail, r, _theme.TexteSecondaire, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                droite = r.Left - 8;
            }
            var tt = TextRenderer.MeasureText(el.Titre, _police);
            TextRenderer.DrawText(e.Graphics, el.Titre, _police, new Rectangle(e.Bounds.X + 12, e.Bounds.Y, Math.Min(tt.Width, droite - e.Bounds.X - 12), e.Bounds.Height),
                _theme.Texte, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (!string.IsNullOrEmpty(el.Detail))
            {
                int x = e.Bounds.X + 12 + tt.Width + 10;
                if (x < droite - 30)
                    TextRenderer.DrawText(e.Graphics, el.Detail, _policeDetail, new Rectangle(x, e.Bounds.Y, droite - x, e.Bounds.Height),
                        _theme.TexteSecondaire, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.PathEllipsis);
            }
        }

        private void AppliquerTheme()
        {
            _theme = ThemeManager.Courant;
            BackColor = _theme.Accent;   // fin liseré autour de la fenêtre
            foreach (Control c in Controls) c.BackColor = _theme.FondPanneau;
            _saisie.BackColor = _theme.FondPanneau;
            _saisie.ForeColor = _theme.Texte;
            _liste.BackColor = _theme.FondPanneau;
            _aide.ForeColor = _theme.TexteSecondaire;
            _aide.BackColor = _theme.FondBarre;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _police.Dispose(); _policeDetail.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
