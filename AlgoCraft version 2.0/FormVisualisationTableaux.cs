using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Syntaxe;
using static AlgoCraft_version_2._0.FenetreOutils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Visualisation des tableaux (version 3).
    /// L'ancienne fenêtre contenait son propre mini-interpréteur à base d'expressions régulières
    /// (entiers seulement, une partie de la syntaxe). Elle utilise désormais le vrai moteur d'exécution :
    /// l'algorithme est exécuté une fois en enregistrant l'état avant chaque instruction (trace),
    /// puis on se déplace librement dans cette trace : lecture automatique à vitesse réglable, pas à pas
    /// en avant ou en arrière, curseur de temps. Tableaux à 1, 2 ou 3 dimensions de tout type,
    /// cases modifiées mises en évidence, variables et sortie console à chaque étape.
    /// Le nom de la classe et le constructeur sont inchangés.
    /// </summary>
    public class FormVisualisationTableaux : Form
    {
        // ── Trace d'exécution ───────────────────────────────────────────────
        internal sealed class Tableau
        {
            public string Nom, Type;
            public int[] Tailles;
            public string[] Cases;        // valeurs formatées (limitées à MaxCases)
            public int Total;
        }

        internal sealed class Etape
        {
            public int Ligne;
            public List<Tableau> Tableaux;
            public Dictionary<string, string> Variables;
            public int LongueurSortie;
        }

        private const int MaxEtapes = 20000;
        private const int MaxCases = 600;

        private readonly string[] _lignesSource;
        private string _code;
        private readonly List<Etape> _etapes = new List<Etape>();
        private string _sortie = "";
        private string _erreurExecution;
        private int _courante;

        // ── Interface ───────────────────────────────────────────────────────
        private readonly ToolTip _bulles = new ToolTip();
        private readonly TextBox _entrees = new TextBox { Width = 190, Margin = new Padding(0, 4, 8, 0), Font = new Font("Segoe UI", 9.5f) };
        private readonly VueTableaux _vue = new VueTableaux { Dock = DockStyle.Fill };
        private readonly Label _ligneCode = new Label { Dock = DockStyle.Top, Height = 34, Font = new Font("Consolas", 10f), Padding = new Padding(14, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, Tag = "theme:ignorer" };
        private readonly ListView _variables = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9f) };
        private readonly TextBox _console = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 9.5f) };
        private readonly TrackBar _temps = new TrackBar { Dock = DockStyle.Fill, TickStyle = TickStyle.None, Minimum = 0, Maximum = 0, Tag = "theme:ignorer" };
        private readonly Label _position = Etiquette("", true, 230);
        private readonly ComboBox _vitesse = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 92, Margin = new Padding(0, 4, 6, 0), Font = new Font("Segoe UI", 9f) };
        private readonly Timer _minuterie = new Timer { Interval = 500 };
        private BoutonModerne _btnLecture;

        public FormVisualisationTableaux(string code)
        {
            _code = code ?? "";
            _lignesSource = _code.Replace("\r\n", "\n").Split('\n');
            Text = L("Visualisation des tableaux", "Array visualization") + " — AlgoCraft";
            Font = new Font("Segoe UI", 9f);
            Size = new Size(1150, 760);
            MinimumSize = new Size(760, 480);
            Adaptatif.Activer(this);
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            try { IconManager.SetFormIcon(this); } catch { }

            // Barre du haut : entrées + exécution
            var haut = new BarreOutils();
            haut.Gauche.Controls.Add(Etiquette(L("Entrées :", "Inputs:")));
            haut.Gauche.Controls.Add(_entrees);
            _bulles.SetToolTip(_entrees, L("Valeurs fournies aux instructions Lire, séparées par des espaces ou des points-virgules.\nS'il en manque, elles seront demandées pendant l'exécution.",
                "Values given to Read statements, separated by spaces or semicolons.\nMissing values are asked for during execution."));
            haut.Gauche.Controls.Add(Bouton(L("Exécuter et enregistrer", "Run and record"), Icones.Executer, (s, e) => Enregistrer(), _bulles, L("Exécute l'algorithme et enregistre chaque étape (F5)", "Runs the algorithm and records every step (F5)"), accent: true));

            // Barre du bas : ligne de temps
            var bas = new BarreOutils(DockStyle.Bottom) { Height = 48 };
            bas.Gauche.Controls.Add(Icone(Icones.Debut_, (s, e) => Aller(0), _bulles, L("Première étape (Début)", "First step (Home)")));
            bas.Gauche.Controls.Add(Icone(Icones.Precedent, (s, e) => Aller(_courante - 1), _bulles, L("Étape précédente (←)", "Previous step (←)")));
            _btnLecture = Icone(Icones.Lecture, (s, e) => BasculerLecture(), _bulles, L("Lecture / pause (Espace)", "Play / pause (Space)"));
            _btnLecture.Accent = true;
            bas.Gauche.Controls.Add(_btnLecture);
            bas.Gauche.Controls.Add(Icone(Icones.Suivant, (s, e) => Aller(_courante + 1), _bulles, L("Étape suivante (→)", "Next step (→)")));
            bas.Gauche.Controls.Add(Icone(Icones.Suivant, (s, e) => Aller(_etapes.Count - 1), _bulles, L("Dernière étape (Fin)", "Last step (End)")));
            bas.Gauche.Controls.Add(Separateur());
            bas.Gauche.Controls.Add(_vitesse);
            bas.Gauche.Controls.Add(_position);
            _vitesse.Items.AddRange(new object[] { "0,25×", "0,5×", "1×", "2×", "4×", "10×" });
            _vitesse.SelectedIndex = 2;
            _vitesse.SelectedIndexChanged += (s, e) => _minuterie.Interval = new[] { 2000, 1000, 500, 250, 120, 40 }[_vitesse.SelectedIndex];
            _bulles.SetToolTip(_vitesse, L("Vitesse de lecture", "Playback speed"));
            var zoneTemps = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(10, 4, 10, 0) };
            zoneTemps.Controls.Add(_temps);
            _temps.Scroll += (s, e) => Aller(_temps.Value);

            // Panneau de droite : variables + console
            _variables.Columns.Add(L("Variable", "Variable"), 110);
            _variables.Columns.Add(L("Valeur", "Value"), 200);
            var droite = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 4 };
            droite.Panel1.Controls.Add(_variables);
            droite.Panel1.Controls.Add(new EnTetePanneau { Dock = DockStyle.Top, Titre = L("VARIABLES", "VARIABLES") });
            droite.Panel2.Controls.Add(_console);
            droite.Panel2.Controls.Add(new EnTetePanneau { Dock = DockStyle.Top, Titre = L("CONSOLE", "CONSOLE") });

            var centre = new Panel { Dock = DockStyle.Fill };
            centre.Controls.Add(_vue);
            centre.Controls.Add(_ligneCode);

            var partage = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 4, FixedPanel = FixedPanel.Panel2 };
            partage.Panel1.Controls.Add(centre);
            partage.Panel2.Controls.Add(droite);

            Controls.Add(partage);
            Controls.Add(zoneTemps);
            Controls.Add(bas);
            Controls.Add(haut);

            _minuterie.Tick += (s, e) =>
            {
                if (_courante >= _etapes.Count - 1) { ArreterLecture(); return; }
                Aller(_courante + 1);
            };
            FormClosed += (s, e) => _minuterie.Dispose();

            SuivreTheme(this, AppliquerCouleurs);
            Load += (s, e) =>
            {
                partage.SplitterDistance = Math.Max(300, partage.Width - 340);
                droite.SplitterDistance = Math.Max(100, droite.Height / 2);
                _entrees.Text = "";
                Enregistrer();
            };
        }

        private void AppliquerCouleurs()
        {
            var t = ThemeManager.Courant;
            _ligneCode.BackColor = t.FondPanneau;
            _ligneCode.ForeColor = t.Texte;
            _temps.BackColor = t.FondBarre;
            _temps.Parent.BackColor = t.FondBarre;
            _vue.AppliquerTheme(t);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_entrees.Focused && keyData != Keys.F5 && keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
            switch (keyData)
            {
                case Keys.Right: Aller(_courante + 1); return true;
                case Keys.Left: Aller(_courante - 1); return true;
                case Keys.Home: Aller(0); return true;
                case Keys.End: Aller(_etapes.Count - 1); return true;
                case Keys.Space: BasculerLecture(); return true;
                case Keys.F5: Enregistrer(); return true;
                case Keys.Escape: Close(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ══════════════════════════════════════════════════════════════════
        // Enregistrement de la trace
        // ══════════════════════════════════════════════════════════════════

        private sealed class EntreeSortieTrace : IEntreeSortie
        {
            private readonly Queue<string> _entrees;
            private readonly IWin32Window _proprietaire;
            public readonly System.Text.StringBuilder Sortie = new System.Text.StringBuilder();
            public EntreeSortieTrace(IEnumerable<string> entrees, IWin32Window proprietaire) { _entrees = new Queue<string>(entrees); _proprietaire = proprietaire; }
            public void Ecrire(string texte) => Sortie.Append(texte);
            public string Lire(DemandeLecture d)
            {
                if (_entrees.Count > 0 && d.Refus == null) return _entrees.Dequeue();
                string invite = (d.Refus != null ? d.Refus + "\n\n" : "") + L($"Valeur pour « {d.Cible} » ({d.Type}) :", $"Value for \"{d.Cible}\" ({d.Type}):");
                return DemandeSaisie.Demander(_proprietaire, L("Lecture", "Input"), invite);
            }
        }

        private void Enregistrer()
        {
            ArreterLecture();
            _etapes.Clear();
            _erreurExecution = null;
            var analyse = Compilateur.Analyser(_code);
            if (!analyse.Reussi)
            {
                var err = analyse.Erreurs.FirstOrDefault();
                _vue.Message = L("L'algorithme contient des erreurs : corrigez-le avant de le visualiser.", "The algorithm contains errors: fix it before visualizing.") + (err != null ? "\n\n" + err : "");
                _sortie = "";
                MettreAJourTemps();
                Afficher();
                return;
            }

            var entrees = (_entrees.Text ?? "").Split(new[] { ' ', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var es = new EntreeSortieTrace(entrees, this);
            var moteur = new MoteurExecution(analyse.Programme, es) { DureeMaxSecondes = 15 };
            List<Tableau> precedent = null;
            bool tronque = false;
            moteur.AvantInstruction = i =>
            {
                if (i is Bloc) return;
                if (_etapes.Count >= MaxEtapes) { tronque = true; throw new OperationCanceledException(); }
                precedent = Capturer(moteur, precedent);
                _etapes.Add(new Etape { Ligne = i.Position.Ligne, Tableaux = precedent, Variables = moteur.EtatVariables(), LongueurSortie = es.Sortie.Length });
            };
            Cursor = Cursors.WaitCursor;
            try { moteur.Executer(); }
            catch (Exception ex)
            {
                _erreurExecution = tronque
                    ? L($"Enregistrement arrêté après {MaxEtapes:N0} étapes (boucle trop longue ?).", $"Recording stopped after {MaxEtapes:N0} steps (loop too long?).")
                    : ex.Message;
            }
            finally { Cursor = Cursors.Default; }

            // État final
            _etapes.Add(new Etape { Ligne = 0, Tableaux = Capturer(moteur, precedent), Variables = moteur.EtatVariables(), LongueurSortie = es.Sortie.Length });
            _sortie = es.Sortie.ToString();
            if (_erreurExecution != null) _sortie += (_sortie.EndsWith("\n") || _sortie.Length == 0 ? "" : "\r\n") + "⚠ " + _erreurExecution;

            _vue.Message = _etapes.Any(e => e.Tableaux.Count > 0) ? null
                : L("Cet algorithme ne déclare aucun tableau global.\nLes variables et la console restent consultables étape par étape à droite.",
                    "This algorithm declares no global array.\nVariables and console output are still shown step by step on the right.");
            MettreAJourTemps();
            Aller(0);
        }

        /// <summary>Copie des tableaux globaux ; réutilise la copie précédente si rien n'a changé (mémoire).</summary>
        private static List<Tableau> Capturer(MoteurExecution m, List<Tableau> precedent)
        {
            var liste = new List<Tableau>();
            foreach (var kv in m.ValeursGlobales())
            {
                if (!(kv.Value is TableauValeur tv)) continue;
                int n = Math.Min(tv.Cases.Length, MaxCases);
                var cases = new string[n];
                for (int i = 0; i < n; i++)
                {
                    var v = tv.Cases[i];
                    cases[i] = v is string s ? "\"" + s + "\"" : Valeurs.Formater(v);
                }
                liste.Add(new Tableau { Nom = kv.Key, Type = tv.Element?.ToString(), Tailles = tv.Tailles, Cases = cases, Total = tv.Cases.Length });
            }
            if (precedent != null && precedent.Count == liste.Count &&
                precedent.Zip(liste, (a, b) => a.Nom == b.Nom && a.Cases.SequenceEqual(b.Cases)).All(x => x))
                return precedent;
            return liste;
        }

        // ══════════════════════════════════════════════════════════════════
        // Navigation
        // ══════════════════════════════════════════════════════════════════

        private void MettreAJourTemps()
        {
            _temps.Maximum = Math.Max(0, _etapes.Count - 1);
            _temps.Enabled = _etapes.Count > 1;
        }

        private void Aller(int i)
        {
            if (_etapes.Count == 0) { Afficher(); return; }
            _courante = Math.Max(0, Math.Min(_etapes.Count - 1, i));
            if (_temps.Value != _courante) _temps.Value = _courante;
            Afficher();
        }

        private void BasculerLecture()
        {
            if (_minuterie.Enabled) { ArreterLecture(); return; }
            if (_etapes.Count < 2) return;
            if (_courante >= _etapes.Count - 1) Aller(0);
            _minuterie.Start();
            _btnLecture.Glyphe = Icones.Pause;
        }

        private void ArreterLecture()
        {
            _minuterie.Stop();
            if (_btnLecture != null) _btnLecture.Glyphe = Icones.Lecture;
        }

        private void Afficher()
        {
            var t = ThemeManager.Courant;
            if (_etapes.Count == 0)
            {
                _vue.Definir(null, null);
                _ligneCode.Text = "";
                _position.Text = "";
                _variables.Items.Clear();
                _console.Text = "";
                return;
            }
            var e = _etapes[_courante];
            var avant = _courante > 0 ? _etapes[_courante - 1] : null;
            _vue.Definir(e.Tableaux, avant?.Tableaux);

            bool fin = _courante == _etapes.Count - 1;
            _ligneCode.Text = fin
                ? (_erreurExecution != null ? "⚠ " + _erreurExecution : L("✓ Fin de l'algorithme", "✓ End of the algorithm"))
                : $"{L("Ligne", "Line")} {e.Ligne}   ›   {(e.Ligne >= 1 && e.Ligne <= _lignesSource.Length ? _lignesSource[e.Ligne - 1].Trim() : "")}";
            _ligneCode.ForeColor = fin ? (_erreurExecution != null ? t.Erreur : t.Succes) : t.Texte;
            _position.Text = $"{L("Étape", "Step")} {_courante + 1:N0} / {_etapes.Count:N0}";

            _variables.BeginUpdate();
            _variables.Items.Clear();
            foreach (var kv in e.Variables.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                string v = kv.Value;
                int eg = v.IndexOf(" = ", StringComparison.Ordinal);
                var item = new ListViewItem(kv.Key) { ToolTipText = v };
                item.SubItems.Add(eg >= 0 ? v.Substring(eg + 3) : v);
                if (avant != null && (!avant.Variables.TryGetValue(kv.Key, out var ancien) || ancien != v))
                {
                    item.BackColor = Color.FromArgb(t.EstSombre ? 80 : 50, t.Accent);
                    item.Font = new Font(_variables.Font, FontStyle.Bold);
                }
                _variables.Items.Add(item);
            }
            _variables.EndUpdate();

            string sortie = fin ? _sortie : _sortie.Substring(0, Math.Min(e.LongueurSortie, _sortie.Length));
            _console.Text = sortie.Replace("\r\n", "\n").Replace("\n", "\r\n");
            _console.SelectionStart = _console.TextLength;
            _console.ScrollToCaret();
        }

        // ══════════════════════════════════════════════════════════════════
        // Dessin des tableaux
        // ══════════════════════════════════════════════════════════════════

        private sealed class VueTableaux : Panel
        {
            private List<Tableau> _tableaux, _avant;
            private Theme _t = Theme.Clair;
            private string _message;
            private readonly Font _police = new Font("Consolas", 10f);
            private readonly Font _petite = new Font("Segoe UI", 8f);
            private readonly Font _titre = new Font("Segoe UI Semibold", 10f);

            public VueTableaux()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                AutoScroll = true;
                Tag = "theme:ignorer";
            }

            public string Message { get => _message; set { _message = value; Invalidate(); } }

            public void Definir(List<Tableau> tableaux, List<Tableau> avant)
            {
                _tableaux = tableaux; _avant = avant;
                AutoScrollMinSize = Mesurer();
                Invalidate();
            }

            public void AppliquerTheme(Theme t) { _t = t; BackColor = t.Fond; Invalidate(); }

            private int LargeurCase(Tableau tb)
            {
                int max = tb.Cases.Length == 0 ? 0 : tb.Cases.Max(c => TextRenderer.MeasureText(c ?? "", _police).Width);
                return Math.Max(46, Math.Min(140, max + 16));
            }

            private (int lignes, int colonnes, int tranches) Forme(Tableau tb)
            {
                var d = tb.Tailles;
                if (d.Length == 1) return (1, d[0], 1);
                if (d.Length == 2) return (d[0], d[1], 1);
                return (d[d.Length - 2], d[d.Length - 1], d.Take(d.Length - 2).Aggregate(1, (a, b) => a * b));
            }

            private Size Mesurer()
            {
                if (_tableaux == null) return Size.Empty;
                int y = 20, l = 0;
                foreach (var tb in _tableaux)
                {
                    var (li, co, tr) = Forme(tb);
                    int w = LargeurCase(tb);
                    int colonnesVisibles = tb.Tailles.Length == 1 ? Math.Min(co, MaxCases) : co;
                    l = Math.Max(l, 70 + colonnesVisibles * w);
                    y += 34 + tr * (22 + li * 34 + 14) + 18;
                }
                return new Size(l + 20, y);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(_t.Fond);
                if (_tableaux == null || _tableaux.Count == 0)
                {
                    if (!string.IsNullOrEmpty(_message))
                        TextRenderer.DrawText(g, _message, new Font("Segoe UI", 10.5f), ClientRectangle, _t.TexteSecondaire,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                    return;
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
                int y = 20;
                foreach (var tb in _tableaux)
                {
                    var ancien = _avant?.FirstOrDefault(a => a.Nom == tb.Nom);
                    string dims = string.Join("][", tb.Tailles);
                    TextRenderer.DrawText(g, tb.Nom, _titre, new Point(20, y), _t.Texte);
                    int lt = TextRenderer.MeasureText(tb.Nom, _titre).Width;
                    string info = $"  tableau[{dims}] de {tb.Type}" + (tb.Total > tb.Cases.Length ? L($"  ({tb.Cases.Length} premières cases sur {tb.Total})", $"  (first {tb.Cases.Length} of {tb.Total} cells)") : "");
                    TextRenderer.DrawText(g, info, _petite, new Point(20 + lt, y + 3), _t.TexteSecondaire);
                    y += 34;

                    var (li, co, tr) = Forme(tb);
                    int w = LargeurCase(tb), h = 34;
                    for (int s = 0; s < tr; s++)
                    {
                        if (tb.Tailles.Length > 2)
                        {
                            TextRenderer.DrawText(g, $"{tb.Nom}[{s}][…][…]", _petite, new Point(20, y), _t.TexteSecondaire);
                        }
                        // indices de colonnes
                        for (int c = 0; c < co; c++)
                            TextRenderer.DrawText(g, c.ToString(), _petite, new Rectangle(60 + c * w, y + (tb.Tailles.Length > 2 ? 14 : 2), w, 16), _t.TexteSecondaire, TextFormatFlags.HorizontalCenter);
                        int y0 = y + 22;
                        for (int r = 0; r < li; r++)
                        {
                            if (tb.Tailles.Length > 1)
                                TextRenderer.DrawText(g, r.ToString(), _petite, new Rectangle(20, y0 + r * h, 34, h), _t.TexteSecondaire, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                            for (int c = 0; c < co; c++)
                            {
                                int k = (s * li + r) * co + c;
                                if (k >= tb.Cases.Length) break;
                                var rc = new Rectangle(60 + c * w, y0 + r * h, w - 4, h - 4);
                                bool change = ancien != null && k < ancien.Cases.Length && ancien.Cases[k] != tb.Cases[k];
                                DessinerCase(g, rc, tb.Cases[k], change);
                            }
                        }
                        y = y0 + li * h + 14;
                    }
                    y += 18;
                }
            }

            private void DessinerCase(Graphics g, Rectangle r, string texte, bool change)
            {
                using var chemin = new GraphicsPath();
                int d = 8;
                chemin.AddArc(r.X, r.Y, d, d, 180, 90); chemin.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                chemin.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); chemin.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                chemin.CloseFigure();
                Color fond = change ? _t.Accent : _t.FondPanneau;
                Color bord = change ? _t.Accent : _t.Bordure;
                using (var b = new SolidBrush(fond)) g.FillPath(b, chemin);
                using (var p = new Pen(bord, change ? 2f : 1f)) g.DrawPath(p, chemin);
                TextRenderer.DrawText(g, texte ?? "", _police, r, change ? _t.TexteSurAccent : _t.Texte,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    /// <summary>Petite boîte de saisie aux couleurs du thème (remplace Interaction.InputBox).</summary>
    public static class DemandeSaisie
    {
        public static string Demander(IWin32Window proprietaire, string titre, string invite, string valeur = "")
        {
            using var f = new Form
            {
                Text = titre, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(420, 150), ShowInTaskbar = false, Font = new Font("Segoe UI", 9.5f)
            };
            Adaptatif.Activer(f);
            var lbl = new Label { Text = invite, Location = new Point(16, 14), Size = new Size(388, 52) };
            var tb = new TextBox { Text = valeur, Location = new Point(16, 70), Width = 388 };
            var ok = new BoutonModerne { Text = "OK", Accent = true, DialogResult = DialogResult.OK, Location = new Point(222, 108), Size = new Size(88, 30) };
            var annuler = new BoutonModerne { Text = FenetreOutils.L("Annuler", "Cancel"), FondVisible = true, DialogResult = DialogResult.Cancel, Location = new Point(316, 108), Size = new Size(88, 30) };
            ok.Click += (s, e) => { f.DialogResult = DialogResult.OK; f.Close(); };
            annuler.Click += (s, e) => { f.DialogResult = DialogResult.Cancel; f.Close(); };
            f.Controls.AddRange(new Control[] { lbl, tb, ok, annuler });
            f.AcceptButton = ok; f.CancelButton = annuler;
            ThemeManager.Appliquer(f);
            return f.ShowDialog(proprietaire) == DialogResult.OK ? tb.Text : null;
        }
    }
}
