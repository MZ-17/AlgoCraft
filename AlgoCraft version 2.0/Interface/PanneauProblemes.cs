using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Diagnostics;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Liste des erreurs et avertissements (remplace la zone de texte « rtbErreur »).
    /// Chaque ligne indique la gravité, la position et le message ; un double-clic (ou Entrée)
    /// place le curseur de l'éditeur sur l'erreur.
    /// </summary>
    public class PanneauProblemes : UserControl, IControleTheme
    {
        public sealed class Probleme
        {
            public Gravite Gravite { get; init; }
            public int Ligne { get; init; }
            public int Colonne { get; init; }
            public string Message { get; init; }
            public string Conseil { get; init; }
            public bool Execution { get; init; }
            /// <summary>Corrections automatiques proposées (la première est affichée sous le message).</summary>
            public IReadOnlyList<Correctif> Correctifs { get; init; } = Array.Empty<Correctif>();
            public override string ToString() =>
                (Ligne > 0 ? Libelles.Tr($"Ligne {Ligne}, colonne {Colonne} : ", $"Line {Ligne}, column {Colonne}: ") : "") + Message + (string.IsNullOrEmpty(Conseil) ? "" : " " + Conseil);
        }

        private readonly ListBox _liste = new ListBox();
        private readonly List<Probleme> _problemes = new List<Probleme>();
        private Theme _theme = Theme.Clair;
        private readonly Font _policeMessage = new Font("Segoe UI", 9.5f);
        private readonly Font _policeConseil = new Font("Segoe UI", 8.75f, FontStyle.Italic);
        private readonly Font _policePosition = new Font("Segoe UI", 8.75f);

        /// <summary>L'utilisateur veut aller à l'erreur (double-clic ou Entrée).</summary>
        public event EventHandler<Probleme> ProblemeActive;
        /// <summary>Le nombre d'erreurs ou d'avertissements a changé.</summary>
        public event EventHandler NombreChange;
        /// <summary>L'utilisateur demande d'appliquer une correction (clic sur « Corriger », ou menu contextuel).</summary>
        public event EventHandler<Correctif> CorrectifDemande;

        private readonly Font _policeCorrectif = new Font("Segoe UI Semibold", 8.75f);
        /// <summary>Zone cliquable du lien « Corriger » de chaque ligne (coordonnées de la liste).</summary>
        private readonly Dictionary<int, Rectangle> _zonesCorrectif = new Dictionary<int, Rectangle>();
        private int _survolCorrectif = -1;

        /// <summary>Texte affiché quand la liste est vide.</summary>
        [DefaultValue("Aucun problème détecté.")]
        public string TexteVide { get; set; } = "Aucun problème détecté.";

        public PanneauProblemes()
        {
            _liste.Dock = DockStyle.Fill;
            _liste.BorderStyle = System.Windows.Forms.BorderStyle.None;
            _liste.DrawMode = DrawMode.OwnerDrawVariable;
            _liste.IntegralHeight = false;
            _liste.MeasureItem += SurMesure;
            _liste.DrawItem += SurDessin;
            _liste.DoubleClick += (s, e) => Activer();
            _liste.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { Activer(); e.Handled = true; } };
            _liste.Resize += (s, e) => _liste.Invalidate();
            _liste.MouseClick += SurClicListe;
            _liste.MouseMove += (s, e) =>
            {
                int i = -1;
                foreach (var kv in _zonesCorrectif) if (kv.Value.Contains(e.Location)) { i = kv.Key; break; }
                if (i == _survolCorrectif) return;
                _survolCorrectif = i;
                _liste.Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
                _liste.Invalidate();
            };
            Controls.Add(_liste);

            var menu = new ContextMenuStrip();
            ToolStripItem copierUn = null, copierTous = null;
            menu.Opening += (s, e) =>
            {
                // Libellés dans la langue courante (elle a pu changer depuis la création du menu)
                if (copierUn != null) copierUn.Text = Libelles.Tr("Copier le message", "Copy the message");
                if (copierTous != null) copierTous.Text = Libelles.Tr("Copier tous les messages", "Copy all messages");
                // Corrections du problème sélectionné en tête du menu
                foreach (var it in menu.Items.OfType<ToolStripItem>().Where(x => x.Tag is string t && t == "correctif").ToList()) menu.Items.Remove(it);
                if (!(_liste.SelectedItem is Probleme p) || p.Correctifs.Count == 0) return;
                int k = 0;
                foreach (var c in p.Correctifs)
                {
                    var cc = c;
                    menu.Items.Insert(k++, new ToolStripMenuItem(c.Titre, Icones.Image(Icones.Ampoule, _theme.Avertissement, 16), (s2, e2) => CorrectifDemande?.Invoke(this, cc))
                    {
                        Tag = "correctif", ForeColor = _theme.Texte
                    });
                }
                menu.Items.Insert(k, new ToolStripSeparator { Tag = "correctif" });
            };
            copierUn = menu.Items.Add(Libelles.Tr("Copier le message", "Copy the message"), null, (s, e) =>
            {
                if (_liste.SelectedItem is Probleme p) Clipboard.SetText(p.ToString());
            });
            copierTous = menu.Items.Add(Libelles.Tr("Copier tous les messages", "Copy all messages"), null, (s, e) =>
            {
                if (_problemes.Count > 0) Clipboard.SetText(string.Join(Environment.NewLine, _problemes.Select(p => p.ToString())));
            });
            _liste.ContextMenuStrip = menu;
            AppliquerTheme(ThemeManager.Courant);
        }

        public int NbErreurs => _problemes.Count(p => p.Gravite == Gravite.Erreur);
        public int NbAvertissements => _problemes.Count(p => p.Gravite == Gravite.Avertissement);
        public IReadOnlyList<Probleme> Problemes => _problemes;

        /// <summary>Remplace la liste par les diagnostics donnés (analyse ou exécution).</summary>
        public void AfficherDiagnostics(IEnumerable<Diagnostic> diagnostics, bool execution = false)
        {
            _problemes.Clear();
            if (diagnostics != null)
                foreach (var d in diagnostics.OrderBy(d => d.Gravite).ThenBy(d => d.Ligne).ThenBy(d => d.Colonne))
                    _problemes.Add(new Probleme
                    {
                        Gravite = d.Gravite, Ligne = d.Ligne, Colonne = d.Colonne,
                        Message = d.Message, Conseil = d.Conseil, Execution = execution,
                        Correctifs = d.Correctifs.ToList()
                    });
            Rafraichir();
        }

        public void Vider()
        {
            _problemes.Clear();
            Rafraichir();
        }

        private void Rafraichir()
        {
            _zonesCorrectif.Clear();
            _survolCorrectif = -1;
            _liste.BeginUpdate();
            _liste.Items.Clear();
            foreach (var p in _problemes) _liste.Items.Add(p);
            _liste.EndUpdate();
            _liste.Invalidate();
            NombreChange?.Invoke(this, EventArgs.Empty);
        }

        private void Activer()
        {
            if (_liste.SelectedItem is Probleme p) ProblemeActive?.Invoke(this, p);
        }

        private void SurClicListe(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            foreach (var kv in _zonesCorrectif)
            {
                if (!kv.Value.Contains(e.Location) || kv.Key >= _liste.Items.Count) continue;
                var p = (Probleme)_liste.Items[kv.Key];
                if (p.Correctifs.Count > 0) CorrectifDemande?.Invoke(this, p.Correctifs[0]);
                return;
            }
        }

        private static string TexteCorrectif(Probleme p) =>
            p.Correctifs.Count == 0 ? null
            : (Libelles.Anglais ? "Fix: " : "Corriger : ") + p.Correctifs[0].Titre + (p.Correctifs.Count > 1 ? (Libelles.Anglais ? $"  (+{p.Correctifs.Count - 1} more)" : $"  (+{p.Correctifs.Count - 1} autre(s))") : "");

        // ── Dessin ───────────────────────────────────────────────────────

        private const int MargeGauche = 34;

        private void SurMesure(object sender, MeasureItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _liste.Items.Count) return;
            var p = (Probleme)_liste.Items[e.Index];
            int largeur = Math.Max(100, _liste.ClientSize.Width - MargeGauche - 12);
            int h = TextRenderer.MeasureText(e.Graphics, p.Message, _policeMessage, new Size(largeur, 0), TextFormatFlags.WordBreak).Height;
            if (!string.IsNullOrEmpty(p.Conseil))
                h += TextRenderer.MeasureText(e.Graphics, p.Conseil, _policeConseil, new Size(largeur, 0), TextFormatFlags.WordBreak).Height;
            if (p.Correctifs.Count > 0) h += _policeCorrectif.Height + 8;
            e.ItemHeight = Math.Min(255, h + 26);
        }

        private void SurDessin(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _liste.Items.Count) return;
            var p = (Probleme)_liste.Items[e.Index];
            bool selection = (e.State & DrawItemState.Selected) != 0;
            var g = e.Graphics;
            using (var fond = new SolidBrush(selection ? _theme.FondSelection : _theme.EditeurFond)) g.FillRectangle(fond, e.Bounds);

            // Pastille de gravité
            Color c = p.Gravite == Gravite.Erreur ? _theme.Erreur : _theme.Avertissement;
            string glyphe = p.Gravite == Gravite.Erreur ? Icones.Erreur : Icones.Avertissement;
            var img = Icones.Image(glyphe, c, 16);
            g.DrawImage(img, e.Bounds.X + 10, e.Bounds.Y + 7);

            int x = e.Bounds.X + MargeGauche, y = e.Bounds.Y + 5;
            int largeur = Math.Max(100, e.Bounds.Width - MargeGauche - 12);
            string position = p.Ligne > 0 ? Libelles.Tr($"Ligne {p.Ligne}, colonne {p.Colonne}", $"Line {p.Ligne}, column {p.Colonne}") : "";
            if (p.Execution) position += (position.Length > 0 ? " · " : "") + Libelles.Tr("à l'exécution", "at run time");
            TextRenderer.DrawText(g, position, _policePosition, new Point(x, y), _theme.TexteSecondaire);
            y += _policePosition.Height + 1;
            var rMsg = new Rectangle(x, y, largeur, e.Bounds.Bottom - y);
            int hMsg = TextRenderer.MeasureText(g, p.Message, _policeMessage, new Size(largeur, 0), TextFormatFlags.WordBreak).Height;
            TextRenderer.DrawText(g, p.Message, _policeMessage, rMsg, _theme.Texte, TextFormatFlags.WordBreak);
            int hConseil = 0;
            if (!string.IsNullOrEmpty(p.Conseil))
            {
                hConseil = TextRenderer.MeasureText(g, p.Conseil, _policeConseil, new Size(largeur, 0), TextFormatFlags.WordBreak).Height;
                TextRenderer.DrawText(g, p.Conseil, _policeConseil, new Rectangle(x, y + hMsg, largeur, e.Bounds.Bottom - y - hMsg),
                    _theme.Accent, TextFormatFlags.WordBreak);
            }
            string correctif = TexteCorrectif(p);
            if (correctif != null)
            {
                // Lien « Corriger : … » précédé d'une ampoule
                int yc = y + hMsg + hConseil + 4;
                var taille = TextRenderer.MeasureText(g, correctif, _policeCorrectif, new Size(largeur - 20, 0), TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                var zone = new Rectangle(x - 2, yc - 2, Math.Min(largeur, taille.Width + 24), _policeCorrectif.Height + 4);
                bool survol = _survolCorrectif == e.Index;
                if (survol) RenduModerne.RemplirArrondi(g, zone, _theme.FondSurvol, 4);
                g.DrawImage(Icones.Image(Icones.Ampoule, _theme.Avertissement, 16), x, yc + (_policeCorrectif.Height - 16) / 2);
                TextRenderer.DrawText(g, correctif, _policeCorrectif, new Rectangle(x + 20, yc, largeur - 20, _policeCorrectif.Height + 2),
                    _theme.Accent, TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                if (survol) using (var p2 = new Pen(_theme.Accent)) g.DrawLine(p2, x + 20, yc + _policeCorrectif.Height, x + 20 + Math.Min(taille.Width, largeur - 20), yc + _policeCorrectif.Height);
                _zonesCorrectif[e.Index] = zone;
            }
            else _zonesCorrectif.Remove(e.Index);

            using var trait = new Pen(_theme.Bordure);
            g.DrawLine(trait, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        /// <summary>Message centré quand il n'y a aucun problème (dessiné par-dessus la liste vide).</summary>
        private readonly Label _vide = new Label();

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            _vide.Dock = DockStyle.Fill;
            _vide.TextAlign = ContentAlignment.MiddleCenter;
            _vide.Font = new Font("Segoe UI", 9.5f);
            Controls.Add(_vide);
            _vide.BringToFront();
            NombreChange += (s, e) => MettreAJourVide();
            MettreAJourVide();
        }

        private void MettreAJourVide()
        {
            _vide.Visible = _problemes.Count == 0;
            _vide.Text = "✓  " + TexteVide;
            _vide.ForeColor = _theme.TexteSecondaire;
            _vide.BackColor = _theme.EditeurFond;
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.EditeurFond;
            _liste.BackColor = t.EditeurFond;
            _liste.ForeColor = t.Texte;
            if (_liste.ContextMenuStrip != null) ThemeManager.Appliquer(_liste.ContextMenuStrip, t);
            MettreAJourVide();
            _liste.Invalidate();
        }
    }
}
