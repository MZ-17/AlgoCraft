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
    /// Version 5.1 — page des paramètres (Ctrl+,), comme celle de VS Code : tous les réglages au même endroit,
    /// rangés par groupe, avec une zone de recherche (accents et majuscules ignorés). Chaque changement s'applique
    /// tout de suite : la page ne fait que piloter les commandes existantes des menus.
    /// </summary>
    public sealed class FenetreParametres : Form
    {
        /// <summary>Un réglage : case à cocher (Lire / Basculer) ou liste de choix (Choix / LireChoix / Choisir).</summary>
        public sealed class Parametre
        {
            public string Groupe, Libelle, Description;
            public Func<bool> Lire;
            public Action Basculer;
            public string[] Choix;
            public Func<int> LireChoix;
            public Action<int> Choisir;
        }

        private readonly List<Parametre> _parametres;
        private readonly TextBox _recherche = new TextBox();
        private readonly Panel _liste = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Font _policeTitre = new Font("Segoe UI Semibold", 10f);
        private readonly Font _policeDesc = new Font("Segoe UI", 9f);
        private readonly Font _policeGroupe = new Font("Segoe UI Semibold", 13f);
        private bool _remplissage;

        public FenetreParametres(List<Parametre> parametres)
        {
            _parametres = parametres;
            Text = Libelles.Tr("Paramètres — AlgoCraft", "Settings — AlgoCraft");
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(720, 600);
            MinimumSize = new Size(480, 360);
            KeyPreview = true;
            Adaptatif.Activer(this);

            var haut = new Panel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(24, 18, 24, 10) };
            _recherche.Dock = DockStyle.Fill;
            _recherche.Font = new Font("Segoe UI", 11f);
            _recherche.PlaceholderText = Libelles.Tr("Rechercher un paramètre (ex. thème, minimap, enregistrement…)", "Search settings (e.g. theme, minimap, save…)");
            _recherche.TextChanged += (s, e) => Remplir();
            haut.Controls.Add(_recherche);
            Controls.Add(_liste);
            Controls.Add(haut);
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            ThemeManager.Appliquer(this);
            Remplir();
        }

        private static string Simplifier(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in (s ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        private void Remplir()
        {
            if (_remplissage) return;
            _remplissage = true;
            var t = ThemeManager.Courant;
            _liste.SuspendLayout();
            foreach (Control c in _liste.Controls.Cast<Control>().ToList()) c.Dispose();
            _liste.Controls.Clear();
            string q = Simplifier(_recherche.Text.Trim());
            var visibles = _parametres.Where(p => q.Length == 0 || Simplifier(p.Groupe + " " + p.Libelle + " " + p.Description).Contains(q)).ToList();
            var lignes = new List<Control>();
            foreach (var groupe in visibles.GroupBy(p => p.Groupe))
            {
                lignes.Add(new Label { Text = groupe.Key, Font = _policeGroupe, AutoSize = false, Height = LogicalToDeviceUnits(44), Dock = DockStyle.Top,
                    Padding = new Padding(LogicalToDeviceUnits(22), LogicalToDeviceUnits(14), 0, 0), ForeColor = t.Texte, BackColor = t.Fond });
                foreach (var p in groupe) lignes.Add(Ligne(p, t));
            }
            if (visibles.Count == 0)
                lignes.Add(new Label { Text = Libelles.Tr("Aucun paramètre ne correspond.", "No setting matches."), Dock = DockStyle.Top, Height = LogicalToDeviceUnits(60),
                    TextAlign = ContentAlignment.MiddleCenter, ForeColor = t.TexteSecondaire, BackColor = t.Fond });
            // Ancrage en haut : le dernier ajouté se place en haut, d'où l'ordre inverse
            for (int i = lignes.Count - 1; i >= 0; i--) _liste.Controls.Add(lignes[i]);
            _liste.BackColor = t.Fond;
            _liste.ResumeLayout(true);
            _remplissage = false;
        }

        private Control Ligne(Parametre p, Theme t)
        {
            var ligne = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(62), Padding = new Padding(LogicalToDeviceUnits(22), LogicalToDeviceUnits(8), LogicalToDeviceUnits(22), LogicalToDeviceUnits(8)), BackColor = t.Fond };
            Control commande;
            if (p.Choix != null)
            {
                var cmb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = LogicalToDeviceUnits(200), Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat,
                    BackColor = t.FondSaisie, ForeColor = t.Texte };
                cmb.Items.AddRange(p.Choix);
                int i = p.LireChoix?.Invoke() ?? -1;
                if (i >= 0 && i < p.Choix.Length) cmb.SelectedIndex = i;
                cmb.SelectedIndexChanged += (s, e) => { if (cmb.SelectedIndex >= 0) { p.Choisir?.Invoke(cmb.SelectedIndex); BeginInvoke(new Action(() => { ThemeManager.Appliquer(this); Remplir(); })); } };
                commande = cmb;
            }
            else
            {
                var chk = new CheckBox { Checked = p.Lire?.Invoke() ?? false, Dock = DockStyle.Right, Width = LogicalToDeviceUnits(28), Cursor = Cursors.Hand };
                chk.CheckedChanged += (s, e) =>
                {
                    if (_remplissage) return;
                    p.Basculer?.Invoke();
                    bool reel = p.Lire?.Invoke() ?? chk.Checked;
                    if (reel != chk.Checked) { _remplissage = true; chk.Checked = reel; _remplissage = false; }
                };
                commande = chk;
            }
            var texte = new Panel { Dock = DockStyle.Fill, BackColor = t.Fond };
            var desc = new Label { Text = p.Description, Dock = DockStyle.Fill, Font = _policeDesc, ForeColor = t.TexteSecondaire, AutoEllipsis = true, BackColor = t.Fond };
            var titre = new Label { Text = p.Libelle, Dock = DockStyle.Top, Height = LogicalToDeviceUnits(22), Font = _policeTitre, ForeColor = t.Texte, BackColor = t.Fond };
            texte.Controls.Add(desc);
            texte.Controls.Add(titre);
            ligne.Controls.Add(texte);
            ligne.Controls.Add(commande);
            var trait = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = t.Bordure };
            ligne.Controls.Add(trait);
            return ligne;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _policeTitre.Dispose(); _policeDesc.Dispose(); _policeGroupe.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
