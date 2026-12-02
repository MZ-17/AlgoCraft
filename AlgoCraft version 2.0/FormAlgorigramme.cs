using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AlgoCraft.Core;
using AlgoCraft.Core.Syntaxe;
using static AlgoCraft_version_2._0.FenetreOutils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Algorigramme de l'algorithme (version 3).
    /// L'ancienne fenêtre lisait le code ligne par ligne avec des expressions régulières et dessinait une
    /// simple suite de cases dans un navigateur intégré : les Si n'avaient pas de branches, les boucles pas
    /// de retour. Elle est remplacée par un vrai organigramme construit à partir de l'arbre syntaxique
    /// (<see cref="Algorigramme"/>), dessiné nativement aux couleurs du thème, avec un diagramme par
    /// fonction/procédure, zoom, déplacement, légende et export PNG / SVG / presse-papiers.
    /// Le nom de la classe et le constructeur sont inchangés.
    /// </summary>
    public class FormAlgorigramme : Form
    {
        private readonly VueAlgorigramme _vue = new VueAlgorigramme { Dock = DockStyle.Fill };
        private readonly ComboBox _choix = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, Margin = new Padding(0, 3, 8, 0), Font = new Font("Segoe UI", 9f) };
        private readonly Label _zoom = Etiquette("100 %", true, 52);
        private readonly ToolTip _bulles = new ToolTip();
        private readonly Panel _legende = new LegendeAlgorigramme { Dock = DockStyle.Bottom, Height = 34 };
        private readonly Label _etat = new Label { Dock = DockStyle.Bottom, Height = 0, Visible = false };
        private readonly float _echelleInitiale;
        private string _code;
        private Programme _programme;
        private bool _anglais;

        /// <summary>Fournit le code à jour (bouton Actualiser). Facultatif : sinon le code passé au constructeur est réutilisé.</summary>
        public Func<string> SourceCode { get; set; }

        /// <summary>Version 5 : double-clic sur une forme du diagramme → ligne du pseudo-code à montrer.</summary>
        public event Action<int> LigneChoisie
        {
            add => _vue.LigneChoisie += value;
            remove => _vue.LigneChoisie -= value;
        }

        public FormAlgorigramme(string code, float initialScale = 1.0f)
        {
            _code = code ?? "";
            _echelleInitiale = initialScale;
            Text = L("Algorigramme", "Flowchart") + " — AlgoCraft";
            Font = new Font("Segoe UI", 9f);
            Size = new Size(1000, 760);
            MinimumSize = new Size(620, 420);
            Adaptatif.Activer(this);
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            try { IconManager.SetFormIcon(this); } catch { }

            var barre = new BarreOutils();
            barre.Gauche.Controls.Add(_choix);
            barre.Gauche.Controls.Add(Separateur());
            barre.Gauche.Controls.Add(Icone(Icones.ZoomMoins, (s, e) => _vue.Zoomer(1 / 1.15f), _bulles, L("Zoom arrière (Ctrl+−)", "Zoom out (Ctrl+−)")));
            barre.Gauche.Controls.Add(_zoom);
            barre.Gauche.Controls.Add(Icone(Icones.ZoomPlus, (s, e) => _vue.Zoomer(1.15f), _bulles, L("Zoom avant (Ctrl++)", "Zoom in (Ctrl++)")));
            barre.Gauche.Controls.Add(Bouton(L("Ajuster", "Fit"), Icones.Ajuster, (s, e) => _vue.Ajuster(), _bulles, L("Ajuster à la fenêtre (Ctrl+0)", "Fit to window (Ctrl+0)")));
            barre.Gauche.Controls.Add(Bouton("100 %", null, (s, e) => _vue.DefinirEchelle(1f), _bulles, L("Taille réelle", "Actual size")));
            barre.Gauche.Controls.Add(Separateur());
            barre.Gauche.Controls.Add(Bouton(L("Actualiser", "Refresh"), Icones.Actualiser, (s, e) => Actualiser(), _bulles, L("Reconstruire à partir du code actuel (F5)", "Rebuild from the current code (F5)")));

            barre.Droite.Controls.Add(Bouton(L("Copier", "Copy"), Icones.Copier, (s, e) => CopierImage(), _bulles, L("Copier l'image dans le presse-papiers", "Copy the image to the clipboard")));
            barre.Droite.Controls.Add(Bouton("SVG", Icones.Enregistrer, (s, e) => Exporter(true), _bulles, L("Exporter en SVG (vectoriel)", "Export as SVG (vector)")));
            barre.Droite.Controls.Add(Bouton("PNG", Icones.Image_, (s, e) => Exporter(false), _bulles, L("Exporter en image PNG", "Export as PNG image"), accent: true));

            Controls.Add(_vue);
            Controls.Add(_legende);
            Controls.Add(barre);

            _choix.SelectedIndexChanged += (s, e) => AfficherSelection();
            _vue.EchelleChange += (s, e) => _zoom.Text = $"{Math.Round(_vue.Echelle * 100)} %";

            SuivreTheme(this, () => { _vue.AppliquerTheme(ThemeManager.Courant); _legende.Invalidate(); });
            // initialScale (conservé pour compatibilité) sert de zoom minimal : le diagramme est d'abord ajusté à la fenêtre.
            Shown += (s, e) => { Construire(); if (_vue.Echelle < Math.Min(_echelleInitiale, 0.5f)) _vue.DefinirEchelle(Math.Min(_echelleInitiale, 0.5f)); };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.Add: case Keys.Control | Keys.Oemplus: _vue.Zoomer(1.15f); return true;
                case Keys.Control | Keys.Subtract: case Keys.Control | Keys.OemMinus: _vue.Zoomer(1 / 1.15f); return true;
                case Keys.Control | Keys.D0: case Keys.Control | Keys.NumPad0: _vue.Ajuster(); return true;
                case Keys.Control | Keys.C: CopierImage(); return true;
                case Keys.Control | Keys.S: Exporter(false); return true;
                case Keys.F5: Actualiser(); return true;
                case Keys.Escape: Close(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Actualiser()
        {
            if (SourceCode != null)
            {
                try { _code = SourceCode() ?? _code; } catch { }
            }
            Construire();
        }

        private void Construire()
        {
            string ancien = _choix.SelectedItem as string;
            _choix.Items.Clear();
            var r = Compilateur.Analyser(_code);
            _programme = r.Programme;
            if (_programme == null || !r.Reussi && (_programme.Corps.Instructions.Count == 0 && _programme.Routines.Count == 0))
            {
                var premiere = r.Erreurs.FirstOrDefault();
                _vue.AfficherMessage(L("Impossible de construire l'algorigramme : l'algorithme contient des erreurs.", "The flowchart cannot be built: the algorithm contains errors.")
                    + (premiere != null ? "\n\n" + premiere : "") + "\n\n" + L("Corrigez le code puis cliquez sur Actualiser (F5).", "Fix the code, then click Refresh (F5)."));
                _choix.Enabled = false;
                return;
            }
            _choix.Enabled = true;
            _anglais = DetecterAnglais(_code);
            _choix.Items.Add(L("Programme principal", "Main program") + " — " + _programme.Nom);
            foreach (var rt in _programme.Routines)
                _choix.Items.Add((rt.EstFonction ? L("Fonction ", "Function ") : L("Procédure ", "Procedure ")) + rt.Nom);
            int i = ancien != null ? _choix.Items.IndexOf(ancien) : -1;
            _choix.SelectedIndex = i >= 0 ? i : 0;
            if (!r.Reussi)
                Text = L("Algorigramme", "Flowchart") + " — AlgoCraft  (" + L("le code contient des erreurs", "the code contains errors") + ")";
            else
                Text = L("Algorigramme", "Flowchart") + " — " + _programme.Nom + " — AlgoCraft";
        }

        private void AfficherSelection()
        {
            if (_programme == null || _choix.SelectedIndex < 0) return;
            var d = _choix.SelectedIndex == 0
                ? Algorigramme.DuProgramme(_programme, _anglais)
                : Algorigramme.DeLaRoutine(_programme.Routines[_choix.SelectedIndex - 1], _anglais);
            _vue.Afficher(d);
        }

        /// <summary>Le diagramme reprend la langue des mots-clés du code (Afficher / Print…).</summary>
        private static bool DetecterAnglais(string code)
        {
            var debut = (code ?? "").TrimStart();
            return debut.StartsWith("Algorithm", StringComparison.OrdinalIgnoreCase) && !debut.StartsWith("Algorithme", StringComparison.OrdinalIgnoreCase);
        }

        private string NomFichier() => (_vue.Diagramme?.Titre ?? "algorigramme").Replace(' ', '_');

        private void CopierImage()
        {
            using var img = _vue.Image(2f);
            if (img == null) return;
            try { Clipboard.SetImage(img); }
            catch (Exception ex) { Journal.Signaler(this, L("Copie de l'image", "Copy image"), ex); }
        }

        private void Exporter(bool svg)
        {
            if (_vue.Diagramme == null) return;
            using var dlg = new SaveFileDialog
            {
                Filter = svg ? L("Image vectorielle SVG|*.svg", "SVG vector image|*.svg") : L("Image PNG|*.png", "PNG image|*.png"),
                FileName = NomFichier() + (svg ? ".svg" : ".png"),
                Title = L("Exporter l'algorigramme", "Export the flowchart")
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (svg) File.WriteAllText(dlg.FileName, _vue.Diagramme.VersSvg(ThemeManager.Courant), new UTF8Encoding(false));
                else using (var img = _vue.Image(2f)) img.Save(dlg.FileName, ImageFormat.Png);
            }
            catch (Exception ex) { Journal.Signaler(this, L("Export de l'algorigramme", "Flowchart export"), ex); }
        }

        /// <summary>Légende des formes, aux couleurs du thème.</summary>
        private sealed class LegendeAlgorigramme : Panel
        {
            public LegendeAlgorigramme()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                Tag = "theme:ignorer";
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var t = ThemeManager.Courant;
                var g = e.Graphics;
                g.Clear(t.FondBarre);
                using (var p = new Pen(t.Bordure)) g.DrawLine(p, 0, 0, Width, 0);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var elements = new (AlgoCraft.Core.Outils.Organigramme.Forme f, AlgoCraft.Core.Outils.Organigramme.Role r, string fr, string en)[]
                {
                    (AlgoCraft.Core.Outils.Organigramme.Forme.Terminal, AlgoCraft.Core.Outils.Organigramme.Role.Terminal, "Début / fin", "Start / end"),
                    (AlgoCraft.Core.Outils.Organigramme.Forme.Traitement, AlgoCraft.Core.Outils.Organigramme.Role.Traitement, "Traitement", "Process"),
                    (AlgoCraft.Core.Outils.Organigramme.Forme.EntreeSortie, AlgoCraft.Core.Outils.Organigramme.Role.EntreeSortie, "Lecture / écriture", "Input / output"),
                    (AlgoCraft.Core.Outils.Organigramme.Forme.Decision, AlgoCraft.Core.Outils.Organigramme.Role.Decision, "Condition", "Decision"),
                    (AlgoCraft.Core.Outils.Organigramme.Forme.Preparation, AlgoCraft.Core.Outils.Organigramme.Role.Boucle, "Boucle Pour", "For loop"),
                    (AlgoCraft.Core.Outils.Organigramme.Forme.Appel, AlgoCraft.Core.Outils.Organigramme.Role.Appel, "Appel de procédure", "Procedure call"),
                };
                float x = 14;
                using var police = new Font("Segoe UI", 8.5f);
                foreach (var el in elements)
                {
                    var c = Algorigramme.Couleur(el.r, t);
                    var r = new RectangleF(x, 9, el.f == AlgoCraft.Core.Outils.Organigramme.Forme.Decision ? 26 : 30, 16);
                    using (var chemin = Algorigramme.Contour(el.f, r))
                    using (var b = new SolidBrush(Color.FromArgb(t.EstSombre ? 70 : 40, c)))
                    using (var stylo = new Pen(c, 1.4f))
                    { g.FillPath(b, chemin); g.DrawPath(stylo, chemin); }
                    string texte = Libelles.Anglais ? el.en : el.fr;
                    TextRenderer.DrawText(g, texte, police, new Point((int)(r.Right + 6), 9), t.TexteSecondaire);
                    x = r.Right + 6 + TextRenderer.MeasureText(texte, police).Width + 16;
                }
                string aide = L("Molette : défiler · Ctrl+molette : zoomer · glisser : déplacer", "Wheel: scroll · Ctrl+wheel: zoom · drag: pan");
                var ta = TextRenderer.MeasureText(aide, police);
                if (x + ta.Width + 14 < Width)
                    TextRenderer.DrawText(g, aide, police, new Point(Width - ta.Width - 14, 9), Color.FromArgb(150, t.TexteSecondaire));
            }
        }
    }
}
