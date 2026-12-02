using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Execution;

namespace AlgoCraft_version_2._0
{
    // ═════════════════════════════════════════════════════════════════════════
    // Version 5 — onglets pédagogiques du pas-à-pas
    //
    //  • Mémoire  : la pile d'appels, un cadre par routine en cours. Un paramètre par valeur porte
    //               l'étiquette « copie » ; un paramètre par référence (E/S, S) une flèche « → x » vers
    //               la variable de l'appelant. C'est la différence que les élèves confondent.
    //  • Tableaux : chaque tableau ou liste dessiné case par case ; la case lue à l'étape s'allume en bleu,
    //               la case écrite en orange.
    //  • Appels   : l'arbre des appels (récursivité) avec arguments et résultat.
    //
    // Les instantanés sont pris sur le fil d'exécution (les valeurs changent ensuite) puis dessinés ici.
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Copie figée de la pile d'appels à une étape.</summary>
    public sealed class InstantaneMemoire
    {
        public sealed class Variable { public string Nom, Type, Valeur, Cible; public ModeVariable Mode; }
        public sealed class Cadre { public string Titre; public List<Variable> Variables = new List<Variable>(); }
        public sealed class Tableau
        {
            public string Nom;
            public string[] Cases;
            public int[] Tailles;
            public HashSet<int> Lues = new HashSet<int>(), Ecrites = new HashSet<int>();
            public bool EstListe;
        }

        public List<Cadre> Cadres = new List<Cadre>();
        public List<Tableau> Tableaux = new List<Tableau>();

        /// <summary>Construit l'instantané (à appeler sur le fil d'exécution, pendant la pause).</summary>
        public static InstantaneMemoire Prendre(IReadOnlyList<CadreObserve> pile, Dictionary<TableauValeur, (HashSet<int> lues, HashSet<int> ecrites)> acces, bool anglais)
        {
            var r = new InstantaneMemoire();
            var vus = new HashSet<TableauValeur>();
            foreach (var c in pile)
            {
                var cadre = new Cadre
                {
                    Titre = c.Routine == null
                        ? (anglais ? "Main program" : "Programme principal")
                        : $"{c.Routine}  ·  {(anglais ? "called on line" : "appelée ligne")} {c.LigneAppel}"
                };
                foreach (var v in c.Variables)
                {
                    cadre.Variables.Add(new Variable { Nom = v.Nom, Type = v.Type, Valeur = Court(v.Valeur), Cible = v.Cible, Mode = v.Mode });
                    // Un tableau par référence est le MÊME objet que l'original : dessiné une seule fois
                    if (v.Brute is TableauValeur tv && vus.Add(tv) && r.Tableaux.Count < 12)
                    {
                        var t = new Tableau
                        {
                            Nom = c.Routine == null ? v.Nom : $"{c.Routine}.{v.Nom}",
                            Tailles = (int[])tv.Tailles.Clone(),
                            Cases = tv.Cases.Take(400).Select(x => Court(x is string s ? "\"" + s + "\"" : Valeurs.Formater(x, anglais), 10)).ToArray(),
                            EstListe = v.Type != null && (v.Type.StartsWith("liste") || v.Type.StartsWith("list"))
                        };
                        if (acces != null && acces.TryGetValue(tv, out var a)) { t.Lues = new HashSet<int>(a.lues); t.Ecrites = new HashSet<int>(a.ecrites); }
                        r.Tableaux.Add(t);
                    }
                }
                r.Cadres.Add(cadre);
            }
            return r;
        }

        private static string Court(string s, int max = 40) => s == null ? "" : s.Length <= max ? s : s.Substring(0, max - 1) + "…";
    }

    /// <summary>Base : panneau dessiné à la main, avec défilement vertical.</summary>
    public abstract class PanneauDessine : Panel
    {
        protected InstantaneMemoire Donnees;
        protected readonly Font Police = new Font("Segoe UI", 9f);
        protected readonly Font PoliceGras = new Font("Segoe UI Semibold", 9f);
        protected readonly Font PoliceCode = new Font("Consolas", 9.5f);
        protected static readonly Color Fond = Color.FromArgb(35, 40, 54);
        protected static readonly Color Carte = Color.FromArgb(45, 52, 70);
        protected static readonly Color Texte = Color.FromArgb(220, 230, 245);
        protected static readonly Color Secondaire = Color.FromArgb(140, 160, 190);
        protected static readonly Color Accent = Color.FromArgb(0, 200, 170);
        protected static readonly Color Reference = Color.FromArgb(255, 170, 60);
        protected static readonly Color Lecture = Color.FromArgb(70, 150, 255);
        protected static readonly Color Ecriture = Color.FromArgb(255, 140, 40);

        private readonly Panel _toile = new Panel();

        protected PanneauDessine()
        {
            Dock = DockStyle.Fill;
            AutoScroll = true;
            BackColor = Fond;
            _toile.Location = new Point(0, 0);
            _toile.BackColor = Fond;
            typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(_toile, true);
            _toile.Paint += (s, e) => { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; Dessiner(e.Graphics, _toile.Width); };
            Controls.Add(_toile);
            Resize += (s, e) => Actualiser();
        }

        public void Afficher(InstantaneMemoire d) { Donnees = d; Actualiser(); }

        private void Actualiser()
        {
            int largeur = Math.Max(200, ClientSize.Width);
            int hauteur = Math.Max(ClientSize.Height, Mesurer(largeur));
            _toile.Size = new Size(largeur, hauteur);
            _toile.Invalidate();
        }

        /// <summary>Hauteur nécessaire pour tout dessiner.</summary>
        protected abstract int Mesurer(int largeur);
        protected abstract void Dessiner(Graphics g, int largeur);

        protected static GraphicsPath Arrondi(RectangleF r, float rayon)
        {
            var p = new GraphicsPath();
            float d = rayon * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected void Message(Graphics g, string texte)
        {
            using var b = new SolidBrush(Secondaire);
            g.DrawString(texte, Police, b, new RectangleF(12, 12, Math.Max(100, Width - 24), 80));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Police.Dispose(); PoliceGras.Dispose(); PoliceCode.Dispose(); }
            base.Dispose(disposing);
        }
    }

    /// <summary>Onglet « Mémoire » : la pile d'appels, la routine en cours en haut.</summary>
    public sealed class PanneauMemoire : PanneauDessine
    {
        private const int HauteurLigne = 24, HauteurTitre = 28, Marge = 10;

        protected override int Mesurer(int largeur) =>
            Donnees == null ? 0 : Donnees.Cadres.Sum(c => HauteurTitre + Math.Max(1, c.Variables.Count) * HauteurLigne + Marge + 6) + Marge;

        protected override void Dessiner(Graphics g, int largeur)
        {
            bool en = Libelles.Anglais;
            if (Donnees == null || Donnees.Cadres.Count == 0) { Message(g, en ? "Start the step-by-step execution (F10) to see the memory." : "Lancez le pas-à-pas (F10) pour voir la mémoire."); return; }
            float y = Marge;
            using var bTexte = new SolidBrush(Texte);
            using var bSec = new SolidBrush(Secondaire);
            using var bAccent = new SolidBrush(Accent);
            using var bRef = new SolidBrush(Reference);
            // La routine en cours d'abord (sommet de la pile), comme la pile d'appels de VS Code
            for (int k = Donnees.Cadres.Count - 1; k >= 0; k--)
            {
                var c = Donnees.Cadres[k];
                bool courant = k == Donnees.Cadres.Count - 1;
                float h = HauteurTitre + Math.Max(1, c.Variables.Count) * HauteurLigne + 6;
                var zone = new RectangleF(Marge, y, largeur - 2 * Marge - 1, h);
                using (var fond = new SolidBrush(Carte)) using (var chemin = Arrondi(zone, 6)) g.FillPath(fond, chemin);
                using (var bord = new Pen(courant ? Accent : Color.FromArgb(70, 80, 105), courant ? 2 : 1)) using (var chemin = Arrondi(zone, 6)) g.DrawPath(bord, chemin);
                g.DrawString((courant ? "▶ " : "") + c.Titre, PoliceGras, courant ? bAccent : bTexte, zone.X + 10, y + 6);

                float ly = y + HauteurTitre;
                if (c.Variables.Count == 0) g.DrawString(en ? "(no variable)" : "(aucune variable)", Police, bSec, zone.X + 14, ly + 3);
                float colType = zone.X + 14 + Math.Min(160, zone.Width * 0.28f), colValeur = colType + Math.Min(120, zone.Width * 0.2f);
                foreach (var v in c.Variables)
                {
                    g.DrawString(v.Nom, PoliceCode, bTexte, zone.X + 14, ly + 3);
                    g.DrawString(v.Type, Police, bSec, colType, ly + 3);
                    float x = colValeur;
                    // Étiquette du mode de passage
                    string etiquette = v.Mode switch
                    {
                        ModeVariable.ParReference => "→ " + (v.Cible ?? "?"),
                        ModeVariable.ParValeur => en ? "copy" : "copie",
                        _ => null
                    };
                    if (etiquette != null)
                    {
                        var taille = g.MeasureString(etiquette, Police);
                        var pastille = new RectangleF(x, ly + 3, taille.Width + 8, HauteurLigne - 6);
                        Color couleur = v.Mode == ModeVariable.ParReference ? Reference : Accent;
                        using (var f = new SolidBrush(Color.FromArgb(50, couleur))) using (var ch = Arrondi(pastille, 4)) g.FillPath(f, ch);
                        using (var b = new SolidBrush(couleur)) g.DrawString(etiquette, Police, b, x + 4, ly + 4);
                        x += pastille.Width + 8;
                    }
                    string valeur = v.Mode == ModeVariable.ParReference ? "= " + v.Valeur : v.Valeur;
                    g.DrawString(valeur, PoliceCode, v.Mode == ModeVariable.ParReference ? bRef : bTexte, new RectangleF(x, ly + 3, Math.Max(20, zone.Right - x - 8), HauteurLigne));
                    ly += HauteurLigne;
                }
                y += h + Marge;
            }
        }
    }

    /// <summary>Onglet « Tableaux » : cases dessinées, la dernière lecture en bleu et la dernière écriture en orange.</summary>
    public sealed class PanneauTableaux : PanneauDessine
    {
        private const int Case = 46, HauteurCase = 34, Marge = 12;

        private static int Colonnes(int largeur) => Math.Max(1, (largeur - 2 * Marge) / Case);

        protected override int Mesurer(int largeur)
        {
            if (Donnees == null) return 0;
            int h = Marge + 24;
            foreach (var t in Donnees.Tableaux)
            {
                int lignes = t.Tailles.Length == 2 ? t.Tailles[0] : (int)Math.Ceiling(Math.Max(1, t.Cases.Length) / (double)Colonnes(largeur));
                h += 26 + lignes * (HauteurCase + 18) + Marge;
            }
            return h;
        }

        protected override void Dessiner(Graphics g, int largeur)
        {
            bool en = Libelles.Anglais;
            if (Donnees == null || Donnees.Tableaux.Count == 0) { Message(g, en ? "No array or list at this step." : "Aucun tableau ni liste à cette étape."); return; }
            using var bTexte = new SolidBrush(Texte);
            using var bSec = new SolidBrush(Secondaire);
            using var centre = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            // Légende
            float lx = Marge;
            foreach (var (c, texte) in new[] { (Lecture, en ? "read" : "lue"), (Ecriture, en ? "written" : "écrite") })
            {
                using (var b = new SolidBrush(c)) g.FillRectangle(b, lx, Marge + 4, 12, 12);
                g.DrawString(texte, Police, bSec, lx + 16, Marge + 2);
                lx += 80;
            }
            float y = Marge + 26;
            int colonnes = Colonnes(largeur);
            foreach (var t in Donnees.Tableaux)
            {
                string dims = t.EstListe ? (en ? $"list, {t.Cases.Length} element(s)" : $"liste, {t.Cases.Length} élément(s)") : string.Join(" × ", t.Tailles);
                g.DrawString($"{t.Nom}   ({dims})", PoliceGras, bTexte, Marge, y);
                y += 24;
                bool deuxD = t.Tailles.Length == 2 && !t.EstListe;
                int parLigne = deuxD ? Math.Max(1, t.Tailles[1]) : colonnes;
                for (int i = 0; i < t.Cases.Length; i++)
                {
                    int ligne = i / parLigne, col = i % parLigne;
                    var r = new RectangleF(Marge + col * Case, y + ligne * (HauteurCase + 18), Case - 4, HauteurCase);
                    if (r.Right > largeur) continue;   // 2D trop large : les colonnes cachées restent dans la grille de variables
                    Color fond = t.Ecrites.Contains(i) ? Ecriture : t.Lues.Contains(i) ? Lecture : Carte;
                    using (var b = new SolidBrush(fond)) using (var ch = Arrondi(r, 4)) g.FillPath(b, ch);
                    using (var p = new Pen(Color.FromArgb(80, 95, 125))) using (var ch = Arrondi(r, 4)) g.DrawPath(p, ch);
                    using (var b = new SolidBrush(fond == Carte ? Texte : Color.Black)) g.DrawString(t.Cases[i], PoliceCode, b, r, centre);
                    string indice = deuxD ? $"{ligne},{col}" : i.ToString();
                    g.DrawString(indice, Police, bSec, new RectangleF(r.X, r.Bottom, r.Width, 16), centre);
                }
                int lignes = deuxD ? t.Tailles[0] : (int)Math.Ceiling(Math.Max(1, t.Cases.Length) / (double)colonnes);
                if (t.Cases.Length == 0) g.DrawString(en ? "(empty)" : "(vide)", Police, bSec, Marge, y + 8);
                y += lignes * (HauteurCase + 18) + Marge;
            }
        }
    }

    /// <summary>Copie figée d'un nœud de l'arbre des appels.</summary>
    public sealed class NoeudFige
    {
        public string Texte;
        public bool EnCours;
        public List<NoeudFige> Enfants = new List<NoeudFige>();

        public static NoeudFige Copier(NoeudAppel racine, int max = 600)
        {
            int n = 0;
            NoeudFige Copie(NoeudAppel a)
            {
                var f = new NoeudFige { Texte = a.ToString(), EnCours = !a.Termine };
                foreach (var e in a.Enfants) { if (++n > max) break; f.Enfants.Add(Copie(e)); }
                return f;
            }
            return racine == null ? null : Copie(racine);
        }

        /// <summary>Remplit un TreeView (racine invisible : ses enfants sont les appels du programme principal).</summary>
        public void Remplir(TreeView arbre)
        {
            arbre.BeginUpdate();
            try
            {
                arbre.Nodes.Clear();
                TreeNode dernierEnCours = null;
                void Ajouter(TreeNodeCollection dans, NoeudFige f)
                {
                    var tn = new TreeNode((f.EnCours ? "▶ " : "") + f.Texte) { ForeColor = f.EnCours ? Color.FromArgb(0, 200, 170) : Color.FromArgb(220, 230, 245) };
                    dans.Add(tn);
                    if (f.EnCours) dernierEnCours = tn;
                    foreach (var e in f.Enfants) Ajouter(tn.Nodes, e);
                }
                foreach (var e in Enfants) Ajouter(arbre.Nodes, e);
                arbre.ExpandAll();
                if (dernierEnCours != null) dernierEnCours.EnsureVisible();
            }
            finally { arbre.EndUpdate(); }
        }
    }
}
