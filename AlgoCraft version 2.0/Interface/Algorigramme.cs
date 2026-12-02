using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Construction d'un algorigramme (organigramme normalisé) à partir de l'arbre syntaxique de l'algorithme :
    /// les Si ont leurs deux branches côte à côte qui se rejoignent, les boucles ont leur flèche de retour,
    /// chaque fonction ou procédure a son propre diagramme.
    /// Le résultat est une liste de primitives (formes, liaisons, étiquettes) dessinée à l'écran par
    /// <see cref="VueAlgorigramme"/> et exportée en SVG par <see cref="Algorigramme.VersSvg"/>.
    /// </summary>
    public sealed class Algorigramme
    {
        public enum Forme { Terminal, Traitement, EntreeSortie, Decision, Preparation, Appel, Retour }
        public enum Role { Terminal, Traitement, EntreeSortie, Decision, Boucle, Appel, Retour, Oui, Non, Liaison }

        public sealed class Primitive
        {
            public Forme? Forme;            // forme (nœud) ; null = ligne ou étiquette
            public RectangleF Cadre;
            public string[] Lignes;         // texte d'une forme
            public PointF[] Points;         // ligne brisée
            public bool Fleche;             // flèche à la fin de la ligne
            public string Etiquette;        // texte court (Oui / Non) placé en Cadre.Location
            public bool Jonction;           // point de jonction en Cadre.Location
            public Role Role;
            /// <summary>Version 5 : ligne du pseudo-code (double-clic sur la forme → le curseur y va). 0 = aucune.</summary>
            public int Ligne;
        }

        public string Titre { get; private set; }
        public List<Primitive> Primitives { get; } = new List<Primitive>();
        public RectangleF Limites { get; private set; }

        private const float Ecart = 30f;       // espace vertical entre deux formes
        private const float LargeurTexteMax = 230f;
        internal static readonly Font PoliceNoeud = new Font("Segoe UI", 9.5f);
        internal static readonly Font PoliceEtiquette = new Font("Segoe UI Semibold", 8f);

        // ══════════════════════════════════════════════════════════════════
        // Construction
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Diagramme du programme principal.</summary>
        public static Algorigramme DuProgramme(Programme p, bool anglais)
        {
            var seq = new Sequence();
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, anglais ? "Start" : "Début"));
            seq.Ajouter(DuBloc(p.Corps, anglais));
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, anglais ? "End" : "Fin"));
            return Construire(seq, p.Nom);
        }

        /// <summary>Diagramme d'une fonction ou d'une procédure.</summary>
        public static Algorigramme DeLaRoutine(Routine r, bool anglais)
        {
            string ps = string.Join(", ", r.Parametres.Select(x => x.Nom));
            var seq = new Sequence();
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, $"{(anglais ? "Start" : "Début")} {r.Nom}({ps})"));
            seq.Ajouter(DuBloc(r.Corps, anglais));
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, $"{(anglais ? "End" : "Fin")} {r.Nom}"));
            return Construire(seq, (r.EstFonction ? (anglais ? "Function " : "Fonction ") : (anglais ? "Procedure " : "Procédure ")) + r.Nom);
        }

        private static Algorigramme Construire(Figure f, string titre)
        {
            var a = new Algorigramme { Titre = titre };
            float marge = 40;
            f.Placer(marge + f.G, marge, a.Primitives);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in a.Primitives)
            {
                IEnumerable<PointF> pts = p.Points ?? new[] { p.Cadre.Location, new PointF(p.Cadre.Right, p.Cadre.Bottom) };
                foreach (var pt in pts)
                {
                    minX = Math.Min(minX, pt.X); minY = Math.Min(minY, pt.Y);
                    maxX = Math.Max(maxX, pt.X); maxY = Math.Max(maxY, pt.Y);
                }
            }
            a.Limites = a.Primitives.Count == 0 ? RectangleF.Empty : RectangleF.FromLTRB(minX - marge, minY - marge, maxX + marge, maxY + marge);
            return a;
        }

        private static string T(Expression e) => AnalyseurSemantique.Texte(e);

        private static Figure DuBloc(Bloc b, bool en)
        {
            var seq = new Sequence();
            if (b != null)
                foreach (var i in b.Instructions) seq.Ajouter(DeLInstruction(i, en));
            return seq;
        }

        private static Figure DeLInstruction(Instruction i, bool en)
        {
            switch (i)
            {
                case Bloc b: return DuBloc(b, en);
                case Affectation a: return new Noeud(Forme.Traitement, Role.Traitement, $"{T(a.Cible)} ← {T(a.Valeur)}") { Ligne = i.Position.Ligne };
                case Ecriture e: return new Noeud(Forme.EntreeSortie, Role.EntreeSortie, (en ? "Print " : "Afficher ") + string.Join(", ", e.Elements.Select(T))) { Ligne = i.Position.Ligne };
                case Lecture l: return new Noeud(Forme.EntreeSortie, Role.EntreeSortie, (en ? "Read " : "Lire ") + string.Join(", ", l.Cibles.Select(T))) { Ligne = i.Position.Ligne };
                case Retour r: return new Noeud(Forme.Retour, Role.Retour, (en ? "Return " : "Retourner ") + (r.Valeur != null ? T(r.Valeur) : "")) { Ligne = i.Position.Ligne };
                case AppelInstruction ap: return new Noeud(Forme.Appel, Role.Appel, T(ap.Appel)) { Ligne = i.Position.Ligne };
                case Si si: return DuSi(si, 0, en);
                case TantQue tq: return new FigureTantQue(new Noeud(Forme.Decision, Role.Decision, T(tq.Condition) + " ?") { Ligne = i.Position.Ligne }, DuBloc(tq.Corps, en), en ? "Yes" : "Oui", en ? "No" : "Non");
                case Pour p when p.Forme == FormePour.Chaque:
                {
                    // « x ← t[indice] » ajouté par AlgoCraft : on ne le montre pas, l'en-tête dit déjà ce que fait la boucle
                    var corps = new Bloc();
                    corps.Instructions.AddRange(p.Corps.Instructions.Where(x => x != p.AffectationElement));
                    string tete = (en ? "For each " : "Pour chaque ") + p.Element.Nom + (en ? " in " : " dans ") + T(p.Collection);
                    return new FigureTantQue(new Noeud(Forme.Preparation, Role.Boucle, tete) { Ligne = i.Position.Ligne }, DuBloc(corps, en), en ? "next" : "suivant", en ? "done" : "fini");
                }
                case Pour p when p.Forme == FormePour.Fois:
                    return new FigureTantQue(new Noeud(Forme.Preparation, Role.Boucle, (en ? "Repeat " : "Répéter ") + T(p.NbFois) + (en ? " times" : " fois")) { Ligne = i.Position.Ligne },
                        DuBloc(p.Corps, en), en ? "loop" : "tour", en ? "done" : "fini");
                case Pour p:
                    string pas = p.Pas != null ? (en ? " step " : " pas ") + T(p.Pas) : "";
                    string texte = $"{p.Compteur.Nom} : {T(p.Debut)} → {T(p.Fin)}{pas}";
                    return new FigureTantQue(new Noeud(Forme.Preparation, Role.Boucle, (en ? "For " : "Pour ") + texte) { Ligne = i.Position.Ligne }, DuBloc(p.Corps, en), en ? "loop" : "tour", en ? "done" : "fini");
                case Interruption it:
                    return new Noeud(Forme.Traitement, Role.Traitement, it.Continuer ? (en ? "Continue (next round)" : "Continuer (tour suivant)") : (en ? "Break (leave the loop)" : "Sortir de la boucle")) { Ligne = i.Position.Ligne };
                case Repeter rp: return new FigureRepeter(DuBloc(rp.Corps, en), new Noeud(Forme.Decision, Role.Decision, T(rp.Condition) + " ?") { Ligne = i.Position.Ligne }, en ? "Yes" : "Oui", en ? "No" : "Non");
                default: return new Noeud(Forme.Traitement, Role.Traitement, i.GetType().Name) { Ligne = i.Position.Ligne };
            }
        }

        /// <summary>Si / SinonSi / Sinon : chaque SinonSi devient un Si imbriqué dans la branche « Non ».</summary>
        private static Figure DuSi(Si si, int k, bool en)
        {
            var br = si.Branches[k];
            Figure sinon = k + 1 < si.Branches.Count ? DuSi(si, k + 1, en) : (si.Sinon != null && si.Sinon.Instructions.Count > 0 ? DuBloc(si.Sinon, en) : null);
            return new FigureSi(new Noeud(Forme.Decision, Role.Decision, T(br.Condition) + " ?") { Ligne = br.Condition.Position.Ligne }, DuBloc(br.Bloc, en), sinon, en ? "Yes" : "Oui", en ? "No" : "Non");
        }

        // ══════════════════════════════════════════════════════════════════
        // Mise en page (chaque figure connaît son encombrement autour d'un axe vertical)
        // ══════════════════════════════════════════════════════════════════

        private abstract class Figure
        {
            /// <summary>Largeur à gauche de l'axe, à droite de l'axe, hauteur totale.</summary>
            public float G, D, H;
            public abstract void Placer(float cx, float y, List<Primitive> sortie);
        }

        private static Primitive Ligne(Role role, bool fleche, params PointF[] pts) => new Primitive { Points = pts, Fleche = fleche, Role = role };
        private static Primitive Etiq(string t, float x, float y, Role r) => new Primitive { Etiquette = t, Cadre = new RectangleF(x, y, 0, 0), Role = r };

        private sealed class Noeud : Figure
        {
            public readonly Forme Forme; public readonly Role Role; public readonly string[] Lignes;
            public readonly float L, Hn;
            public int Ligne;   // version 5 : lien vers la ligne du pseudo-code
            public Noeud(Forme f, Role r, string texte)
            {
                Forme = f; Role = r;
                Lignes = Couper(texte, f == Forme.Decision ? LargeurTexteMax * 0.8f : LargeurTexteMax);
                float tw = Lignes.Max(l => TextRenderer.MeasureText(l, PoliceNoeud).Width);
                float lh = PoliceNoeud.Height + 1;
                float th = Lignes.Length * lh;
                switch (f)
                {
                    case Forme.Decision:
                        L = Math.Max(130, tw * 1.55f + 36); Hn = Math.Max(64, th * 1.7f + 26); break;
                    case Forme.Terminal: case Forme.Retour:
                        L = Math.Max(110, tw + 48); Hn = Math.Max(38, th + 16); break;
                    case Forme.EntreeSortie: case Forme.Preparation:
                        L = Math.Max(140, tw + 60); Hn = Math.Max(42, th + 20); break;
                    case Forme.Appel:
                        L = Math.Max(140, tw + 52); Hn = Math.Max(42, th + 20); break;
                    default:
                        L = Math.Max(130, tw + 36); Hn = Math.Max(42, th + 20); break;
                }
                G = D = L / 2; H = Hn;
            }
            public override void Placer(float cx, float y, List<Primitive> s) =>
                s.Add(new Primitive { Forme = Forme, Role = Role, Lignes = Lignes, Cadre = new RectangleF(cx - L / 2, y, L, Hn), Ligne = Ligne });

            private static string[] Couper(string texte, float max)
            {
                var lignes = new List<string>();
                var mots = (texte ?? "").Split(' ');
                var courant = new StringBuilder();
                foreach (var m in mots)
                {
                    string essai = courant.Length == 0 ? m : courant + " " + m;
                    if (courant.Length > 0 && TextRenderer.MeasureText(essai, PoliceNoeud).Width > max)
                    {
                        lignes.Add(courant.ToString());
                        courant.Clear().Append(m);
                    }
                    else { courant.Clear().Append(essai); }
                    if (lignes.Count == 3) break;
                }
                if (lignes.Count < 3 && courant.Length > 0) lignes.Add(courant.ToString());
                if (lignes.Count == 3 && string.Join(" ", lignes).Length < (texte ?? "").Length) lignes[2] = lignes[2].TrimEnd() + "…";
                return lignes.Count == 0 ? new[] { "" } : lignes.ToArray();
            }
        }

        private sealed class Sequence : Figure
        {
            private readonly List<Figure> _f = new List<Figure>();
            public void Ajouter(Figure f)
            {
                if (f is Sequence s) { foreach (var x in s._f) Ajouter(x); return; }
                _f.Add(f);
                G = _f.Max(x => x.G); D = _f.Max(x => x.D);
                H = _f.Sum(x => x.H) + Ecart * (_f.Count - 1);
            }
            public bool Vide => _f.Count == 0;
            public override void Placer(float cx, float y, List<Primitive> s)
            {
                for (int i = 0; i < _f.Count; i++)
                {
                    if (i > 0)
                    {
                        s.Add(Ligne(Role.Liaison, true, new PointF(cx, y), new PointF(cx, y + Ecart)));
                        y += Ecart;
                    }
                    _f[i].Placer(cx, y, s);
                    y += _f[i].H;
                }
            }
        }

        /// <summary>Décision à deux branches : « Oui » en dessous, « Non » à droite, jonction en bas.</summary>
        private sealed class FigureSi : Figure
        {
            private readonly Noeud _d; private readonly Figure _alors, _sinon; private readonly string _oui, _non;
            private readonly float _decalage, _hBranches;
            public FigureSi(Noeud d, Figure alors, Figure sinon, string oui, string non)
            {
                _d = d; _alors = alors; _sinon = (sinon is Sequence sq && sq.Vide) ? null : sinon; _oui = oui; _non = non;
                float gaucheSinon = _sinon?.G ?? 0;
                _decalage = Math.Max(_d.D + 34, Math.Max(_alors.D, 20) + 44 + gaucheSinon);
                _hBranches = Math.Max(_alors.H, _sinon?.H ?? 0);
                G = Math.Max(_d.G, _alors.G);
                D = Math.Max(_d.D, _decalage + (_sinon?.D ?? 8));
                H = _d.H + Ecart + _hBranches + 26;
            }
            public override void Placer(float cx, float y, List<Primitive> s)
            {
                _d.Placer(cx, y, s);
                float yMilieu = y + _d.H / 2, yBas = y + _d.H, yBranches = yBas + Ecart, yJonction = yBranches + _hBranches + 26;
                float xNon = cx + _decalage;

                // Oui : vers le bas
                s.Add(Ligne(Role.Liaison, !(_alors is Sequence sa && sa.Vide), new PointF(cx, yBas), new PointF(cx, yBranches)));
                s.Add(Etiq(_oui, cx + 6, yBas + 3, Role.Oui));
                bool alorsVide = _alors is Sequence sv && sv.Vide;
                if (!alorsVide) _alors.Placer(cx, yBranches, s);
                float finAlors = alorsVide ? yBranches : yBranches + _alors.H;
                s.Add(Ligne(Role.Liaison, false, new PointF(cx, finAlors), new PointF(cx, yJonction)));

                // Non : vers la droite puis le bas
                s.Add(Etiq(_non, cx + _d.D + 6, yMilieu - 16, Role.Non));
                if (_sinon != null)
                {
                    s.Add(Ligne(Role.Liaison, true, new PointF(cx + _d.D, yMilieu), new PointF(xNon, yMilieu), new PointF(xNon, yBranches)));
                    _sinon.Placer(xNon, yBranches, s);
                    s.Add(Ligne(Role.Liaison, true, new PointF(xNon, yBranches + _sinon.H), new PointF(xNon, yJonction), new PointF(cx + 5, yJonction)));
                }
                else
                {
                    s.Add(Ligne(Role.Liaison, true, new PointF(cx + _d.D, yMilieu), new PointF(xNon, yMilieu), new PointF(xNon, yJonction), new PointF(cx + 5, yJonction)));
                }
                s.Add(new Primitive { Jonction = true, Cadre = new RectangleF(cx, yJonction, 0, 0), Role = Role.Liaison });
            }
        }

        /// <summary>Boucle à test en tête (Tant que, Pour) : retour à gauche, sortie à droite.</summary>
        private sealed class FigureTantQue : Figure
        {
            private readonly Noeud _tete; private readonly Figure _corps; private readonly string _oui, _non;
            private readonly float _gauche, _droite;
            private const float Entree = 18;
            public FigureTantQue(Noeud tete, Figure corps, string oui, string non)
            {
                _tete = tete; _corps = corps; _oui = oui; _non = non;
                _gauche = Math.Max(_tete.G, _corps.G) + 30;
                _droite = Math.Max(_tete.D, _corps.D) + 34;
                G = _gauche + 6; D = _droite + 6;
                H = Entree + _tete.H + Ecart + _corps.H + 22 + 26;
            }
            public override void Placer(float cx, float y, List<Primitive> s)
            {
                float yTete = y + Entree;
                s.Add(Ligne(Role.Liaison, true, new PointF(cx, y), new PointF(cx, yTete)));
                _tete.Placer(cx, yTete, s);
                float yMilieu = yTete + _tete.H / 2, yCorps = yTete + _tete.H + Ecart;
                s.Add(Ligne(Role.Liaison, true, new PointF(cx, yTete + _tete.H), new PointF(cx, yCorps)));
                s.Add(Etiq(_oui, cx + 6, yTete + _tete.H + 3, Role.Oui));
                bool vide = _corps is Sequence sv && sv.Vide;
                if (!vide) _corps.Placer(cx, yCorps, s);
                float finCorps = vide ? yCorps : yCorps + _corps.H;
                float yRetour = finCorps + 22;
                // Retour vers l'entrée de la boucle (à gauche)
                s.Add(Ligne(Role.Boucle, true, new PointF(cx, finCorps), new PointF(cx, yRetour), new PointF(cx - _gauche, yRetour),
                    new PointF(cx - _gauche, y + Entree / 2), new PointF(cx - 5, y + Entree / 2)));
                // Sortie (à droite)
                float ySortie = yRetour + 26;
                s.Add(Etiq(_non, cx + _tete.D + 6, yMilieu - 16, Role.Non));
                s.Add(Ligne(Role.Liaison, true, new PointF(cx + _tete.D, yMilieu), new PointF(cx + _droite, yMilieu),
                    new PointF(cx + _droite, ySortie), new PointF(cx + 5, ySortie)));
                s.Add(new Primitive { Jonction = true, Cadre = new RectangleF(cx, ySortie, 0, 0), Role = Role.Liaison });
            }
        }

        /// <summary>Boucle à test en fin (Répéter … Jusqu'à) : corps, puis décision ; « Non » revient au début.</summary>
        private sealed class FigureRepeter : Figure
        {
            private readonly Figure _corps; private readonly Noeud _d; private readonly string _oui, _non;
            private readonly float _gauche;
            private const float Entree = 18;
            public FigureRepeter(Figure corps, Noeud d, string oui, string non)
            {
                _corps = corps; _d = d; _oui = oui; _non = non;
                _gauche = Math.Max(_d.G, _corps.G) + 30;
                G = _gauche + 6; D = Math.Max(_d.D, _corps.D) + 6;
                H = Entree + _corps.H + Ecart + _d.H;
            }
            public override void Placer(float cx, float y, List<Primitive> s)
            {
                float yCorps = y + Entree;
                s.Add(Ligne(Role.Liaison, true, new PointF(cx, y), new PointF(cx, yCorps)));
                bool vide = _corps is Sequence sv && sv.Vide;
                if (!vide) _corps.Placer(cx, yCorps, s);
                float yDecision = (vide ? yCorps : yCorps + _corps.H) + Ecart;
                s.Add(Ligne(Role.Liaison, true, new PointF(cx, yDecision - Ecart), new PointF(cx, yDecision)));
                _d.Placer(cx, yDecision, s);
                float yMilieu = yDecision + _d.H / 2;
                s.Add(Etiq(_non, cx - _d.G - 26, yMilieu - 16, Role.Non));
                s.Add(Ligne(Role.Boucle, true, new PointF(cx - _d.G, yMilieu), new PointF(cx - _gauche, yMilieu),
                    new PointF(cx - _gauche, y + Entree / 2), new PointF(cx - 5, y + Entree / 2)));
                s.Add(Etiq(_oui, cx + 6, yDecision + _d.H + 3, Role.Oui));
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // Couleurs et dessin
        // ══════════════════════════════════════════════════════════════════

        public static Color Couleur(Role r, Theme t) => r switch
        {
            Role.Terminal => t.Accent,
            Role.Traitement => t.Info,
            Role.EntreeSortie => t.SyntaxeFonction,
            Role.Decision => t.SyntaxeControle,
            Role.Boucle => t.SyntaxeType,
            Role.Appel => t.SyntaxeStructure,
            Role.Retour => t.Accent,
            Role.Oui => t.Succes,
            Role.Non => t.Erreur,
            _ => t.TexteSecondaire
        };

        private static Color Melanger(Color a, Color b, float k) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));

        internal static GraphicsPath Contour(Forme f, RectangleF r)
        {
            var p = new GraphicsPath();
            switch (f)
            {
                case Forme.Terminal:
                case Forme.Retour:
                    float d = r.Height;
                    p.AddArc(r.X, r.Y, d, d, 90, 180);
                    p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
                    p.CloseFigure();
                    break;
                case Forme.Decision:
                    p.AddPolygon(new[] { new PointF(r.X + r.Width / 2, r.Y), new PointF(r.Right, r.Y + r.Height / 2), new PointF(r.X + r.Width / 2, r.Bottom), new PointF(r.X, r.Y + r.Height / 2) });
                    break;
                case Forme.EntreeSortie:
                    float k = 14;
                    p.AddPolygon(new[] { new PointF(r.X + k, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right - k, r.Bottom), new PointF(r.X, r.Bottom) });
                    break;
                case Forme.Preparation:
                    float h = 16;
                    p.AddPolygon(new[] { new PointF(r.X + h, r.Y), new PointF(r.Right - h, r.Y), new PointF(r.Right, r.Y + r.Height / 2), new PointF(r.Right - h, r.Bottom), new PointF(r.X + h, r.Bottom), new PointF(r.X, r.Y + r.Height / 2) });
                    break;
                default:
                    float rr = 7, dd = rr * 2;
                    p.AddArc(r.X, r.Y, dd, dd, 180, 90); p.AddArc(r.Right - dd, r.Y, dd, dd, 270, 90);
                    p.AddArc(r.Right - dd, r.Bottom - dd, dd, dd, 0, 90); p.AddArc(r.X, r.Bottom - dd, dd, dd, 90, 90);
                    p.CloseFigure();
                    break;
            }
            return p;
        }

        /// <summary>Dessine le diagramme (coordonnées du diagramme ; la transformation est déjà appliquée).</summary>
        public void Dessiner(Graphics g, Theme t)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // Liaisons d'abord (sous les formes)
            foreach (var p in Primitives.Where(p => p.Points != null))
            {
                Color c = p.Role == Role.Boucle ? Melanger(t.TexteSecondaire, Couleur(Role.Boucle, t), 0.6f) : t.TexteSecondaire;
                using var stylo = new Pen(c, 1.6f) { LineJoin = LineJoin.Round };
                if (p.Fleche)
                    stylo.CustomEndCap = new AdjustableArrowCap(4.5f, 5.5f, true);
                g.DrawLines(stylo, p.Points);
            }
            foreach (var p in Primitives.Where(p => p.Jonction))
                using (var b = new SolidBrush(t.TexteSecondaire)) g.FillEllipse(b, p.Cadre.X - 3.5f, p.Cadre.Y - 3.5f, 7, 7);

            // Formes
            foreach (var p in Primitives.Where(p => p.Forme.HasValue))
            {
                Color c = Couleur(p.Role, t);
                Color fond = Melanger(t.Fond, c, t.EstSombre ? 0.20f : 0.10f);
                using var chemin = Contour(p.Forme.Value, p.Cadre);
                using (var ombre = (GraphicsPath)chemin.Clone())
                {
                    using var m = new Matrix(); m.Translate(0, 2.5f); ombre.Transform(m);
                    using var bo = new SolidBrush(Color.FromArgb(t.EstSombre ? 70 : 28, 0, 0, 0));
                    g.FillPath(bo, ombre);
                }
                using (var b = new SolidBrush(fond)) g.FillPath(b, chemin);
                using (var stylo = new Pen(c, p.Role == Role.Terminal || p.Role == Role.Retour ? 2f : 1.6f)) g.DrawPath(stylo, chemin);
                if (p.Forme == Forme.Appel)
                    using (var stylo = new Pen(c, 1.2f))
                    {
                        g.DrawLine(stylo, p.Cadre.X + 9, p.Cadre.Y + 1, p.Cadre.X + 9, p.Cadre.Bottom - 1);
                        g.DrawLine(stylo, p.Cadre.Right - 9, p.Cadre.Y + 1, p.Cadre.Right - 9, p.Cadre.Bottom - 1);
                    }
                using var police = p.Role == Role.Terminal ? new Font(PoliceNoeud, FontStyle.Bold) : (Font)PoliceNoeud.Clone();
                using var bt = new SolidBrush(t.Texte);
                g.DrawString(string.Join("\n", p.Lignes), police, bt, p.Cadre, fmt);
            }

            // Étiquettes Oui / Non
            foreach (var p in Primitives.Where(p => p.Etiquette != null))
                using (var b = new SolidBrush(Couleur(p.Role, t)))
                    g.DrawString(p.Etiquette, PoliceEtiquette, b, p.Cadre.Location);
        }

        // ══════════════════════════════════════════════════════════════════
        // Export SVG
        // ══════════════════════════════════════════════════════════════════

        private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        private static string Xml(string s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

        public string VersSvg(Theme t)
        {
            var r = Limites;
            var sb = new StringBuilder();
            sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(r.Width)}\" height=\"{F(r.Height)}\" viewBox=\"{F(r.X)} {F(r.Y)} {F(r.Width)} {F(r.Height)}\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"12.5\">");
            sb.AppendLine($"<title>{Xml(Titre)}</title>");
            sb.AppendLine($"<defs><marker id=\"f\" markerWidth=\"10\" markerHeight=\"10\" refX=\"8\" refY=\"4\" orient=\"auto\"><path d=\"M0,0 L9,4 L0,8 z\" fill=\"{Hex(t.TexteSecondaire)}\"/></marker></defs>");
            sb.AppendLine($"<rect x=\"{F(r.X)}\" y=\"{F(r.Y)}\" width=\"{F(r.Width)}\" height=\"{F(r.Height)}\" fill=\"{Hex(t.Fond)}\"/>");
            foreach (var p in Primitives.Where(p => p.Points != null))
                sb.AppendLine($"<polyline points=\"{string.Join(" ", p.Points.Select(pt => F(pt.X) + "," + F(pt.Y)))}\" fill=\"none\" stroke=\"{Hex(t.TexteSecondaire)}\" stroke-width=\"1.6\" stroke-linejoin=\"round\"{(p.Fleche ? " marker-end=\"url(#f)\"" : "")}/>");
            foreach (var p in Primitives.Where(p => p.Jonction))
                sb.AppendLine($"<circle cx=\"{F(p.Cadre.X)}\" cy=\"{F(p.Cadre.Y)}\" r=\"3.5\" fill=\"{Hex(t.TexteSecondaire)}\"/>");
            foreach (var p in Primitives.Where(p => p.Forme.HasValue))
            {
                Color c = Couleur(p.Role, t);
                Color fond = Melanger(t.Fond, c, t.EstSombre ? 0.20f : 0.10f);
                var q = p.Cadre;
                string forme = p.Forme switch
                {
                    Forme.Terminal or Forme.Retour => $"<rect x=\"{F(q.X)}\" y=\"{F(q.Y)}\" width=\"{F(q.Width)}\" height=\"{F(q.Height)}\" rx=\"{F(q.Height / 2)}\"",
                    Forme.Decision => $"<polygon points=\"{F(q.X + q.Width / 2)},{F(q.Y)} {F(q.Right)},{F(q.Y + q.Height / 2)} {F(q.X + q.Width / 2)},{F(q.Bottom)} {F(q.X)},{F(q.Y + q.Height / 2)}\"",
                    Forme.EntreeSortie => $"<polygon points=\"{F(q.X + 14)},{F(q.Y)} {F(q.Right)},{F(q.Y)} {F(q.Right - 14)},{F(q.Bottom)} {F(q.X)},{F(q.Bottom)}\"",
                    Forme.Preparation => $"<polygon points=\"{F(q.X + 16)},{F(q.Y)} {F(q.Right - 16)},{F(q.Y)} {F(q.Right)},{F(q.Y + q.Height / 2)} {F(q.Right - 16)},{F(q.Bottom)} {F(q.X + 16)},{F(q.Bottom)} {F(q.X)},{F(q.Y + q.Height / 2)}\"",
                    _ => $"<rect x=\"{F(q.X)}\" y=\"{F(q.Y)}\" width=\"{F(q.Width)}\" height=\"{F(q.Height)}\" rx=\"7\"",
                };
                sb.AppendLine($"{forme} fill=\"{Hex(fond)}\" stroke=\"{Hex(c)}\" stroke-width=\"1.6\"/>");
                if (p.Forme == Forme.Appel)
                    sb.AppendLine($"<path d=\"M{F(q.X + 9)},{F(q.Y)} V{F(q.Bottom)} M{F(q.Right - 9)},{F(q.Y)} V{F(q.Bottom)}\" stroke=\"{Hex(c)}\" stroke-width=\"1.2\"/>");
                float lh = 16, y0 = q.Y + q.Height / 2 - (p.Lignes.Length - 1) * lh / 2 + 4.5f;
                for (int i = 0; i < p.Lignes.Length; i++)
                    sb.AppendLine($"<text x=\"{F(q.X + q.Width / 2)}\" y=\"{F(y0 + i * lh)}\" text-anchor=\"middle\" fill=\"{Hex(t.Texte)}\"{(p.Role == Role.Terminal ? " font-weight=\"bold\"" : "")}>{Xml(p.Lignes[i])}</text>");
            }
            foreach (var p in Primitives.Where(p => p.Etiquette != null))
                sb.AppendLine($"<text x=\"{F(p.Cadre.X)}\" y=\"{F(p.Cadre.Y + 10)}\" font-size=\"10.5\" font-weight=\"600\" fill=\"{Hex(Couleur(p.Role, t))}\">{Xml(p.Etiquette)}</text>");
            sb.AppendLine("</svg>");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Surface d'affichage d'un algorigramme : zoom (Ctrl+molette, boutons), défilement (molette, Maj+molette),
    /// déplacement à la souris (glisser), ajustement automatique à la fenêtre, fond quadrillé discret.
    /// </summary>
    public sealed class VueAlgorigramme : Control, IControleTheme
    {
        private Algorigramme _diagramme;
        private float _echelle = 1f;
        private PointF _decalage = new PointF(0, 0);
        private Point? _glisser;
        private Theme _theme = Theme.Clair;
        private string _message;

        public event EventHandler EchelleChange;
        /// <summary>Version 5 : double-clic sur une forme → numéro de la ligne correspondante du pseudo-code.</summary>
        public event Action<int> LigneChoisie;

        public VueAlgorigramme()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            AppliquerTheme(ThemeManager.Courant);
        }

        public Algorigramme Diagramme => _diagramme;
        public float Echelle => _echelle;

        public void Afficher(Algorigramme d)
        {
            _diagramme = d; _message = null;
            Ajuster();
        }

        /// <summary>Affiche un message à la place du diagramme (algorithme qui contient des erreurs…).</summary>
        public void AfficherMessage(string message)
        {
            _diagramme = null; _message = message; Invalidate();
        }

        public void Zoomer(float facteur, Point? centre = null)
        {
            var c = centre ?? new Point(Width / 2, Height / 2);
            float ancienne = _echelle;
            _echelle = Math.Max(0.15f, Math.Min(4f, _echelle * facteur));
            // Le point sous la souris reste fixe
            _decalage = new PointF(c.X - (c.X - _decalage.X) * _echelle / ancienne, c.Y - (c.Y - _decalage.Y) * _echelle / ancienne);
            Invalidate();
            EchelleChange?.Invoke(this, EventArgs.Empty);
        }

        public void DefinirEchelle(float e) => Zoomer(e / _echelle);

        /// <summary>Ajuste le zoom pour voir tout le diagramme en largeur (100 % maximum).</summary>
        public void Ajuster()
        {
            if (_diagramme == null || Width <= 0) { Invalidate(); return; }
            var r = _diagramme.Limites;
            _echelle = Math.Max(0.2f, Math.Min(1.15f, Math.Min((Width - 20) / r.Width, 1.15f)));
            if (r.Height * _echelle < Height) _echelle = Math.Min(1.15f, Math.Min((Width - 20) / r.Width, (Height - 20) / r.Height));
            _echelle = Math.Max(0.2f, _echelle);
            _decalage = new PointF((Width - r.Width * _echelle) / 2 - r.X * _echelle, 10 - r.Y * _echelle);
            Invalidate();
            EchelleChange?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Fond);
            // Quadrillage de points
            using (var b = new SolidBrush(Color.FromArgb(_theme.EstSombre ? 40 : 55, _theme.TexteSecondaire)))
            {
                float pas = 24 * _echelle;
                if (pas >= 8)
                {
                    float x0 = _decalage.X % pas, y0 = _decalage.Y % pas;
                    for (float x = x0; x < Width; x += pas)
                        for (float y = y0; y < Height; y += pas)
                            g.FillRectangle(b, x, y, 1.4f, 1.4f);
                }
            }
            if (_diagramme == null)
            {
                if (!string.IsNullOrEmpty(_message))
                    TextRenderer.DrawText(g, _message, new Font("Segoe UI", 10.5f), ClientRectangle, _theme.TexteSecondaire,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            var etat = g.Save();
            g.TranslateTransform(_decalage.X, _decalage.Y);
            g.ScaleTransform(_echelle, _echelle);
            _diagramme.Dessiner(g, _theme);
            g.Restore(etat);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0) Zoomer(e.Delta > 0 ? 1.12f : 1 / 1.12f, e.Location);
            else if ((ModifierKeys & Keys.Shift) != 0) { _decalage.X += e.Delta * 0.6f; Invalidate(); }
            else { _decalage.Y += e.Delta * 0.6f; Invalidate(); }
            base.OnMouseWheel(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Middle) { _glisser = e.Location; Cursor = Cursors.SizeAll; }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_glisser is Point p)
            {
                _decalage = new PointF(_decalage.X + e.X - p.X, _decalage.Y + e.Y - p.Y);
                _glisser = e.Location;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _glisser = null; Cursor = Cursors.Hand;
            base.OnMouseUp(e);
        }

        /// <summary>Forme sous le point de l'écran (ou null).</summary>
        private Algorigramme.Primitive FormeA(Point ecran)
        {
            if (_diagramme == null) return null;
            var p = new PointF((ecran.X - _decalage.X) / _echelle, (ecran.Y - _decalage.Y) / _echelle);
            return _diagramme.Primitives.LastOrDefault(x => x.Forme != null && x.Ligne > 0 && x.Cadre.Contains(p));
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            var f = FormeA(e.Location);
            if (f != null) LigneChoisie?.Invoke(f.Ligne);
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up: _decalage.Y += 40; break;
                case Keys.Down: _decalage.Y -= 40; break;
                case Keys.Left: _decalage.X += 40; break;
                case Keys.Right: _decalage.X -= 40; break;
                case Keys.Add: case Keys.Oemplus: Zoomer(1.12f); return;
                case Keys.Subtract: case Keys.OemMinus: Zoomer(1 / 1.12f); return;
                default: base.OnKeyDown(e); return;
            }
            Invalidate();
        }

        /// <summary>Image du diagramme entier (export PNG, copie).</summary>
        public Bitmap Image(float echelle = 2f)
        {
            if (_diagramme == null) return null;
            var r = _diagramme.Limites;
            int w = (int)Math.Ceiling(r.Width * echelle), h = (int)Math.Ceiling(r.Height * echelle);
            var bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h));
            using var g = Graphics.FromImage(bmp);
            g.Clear(_theme.Fond);
            g.ScaleTransform(echelle, echelle);
            g.TranslateTransform(-r.X, -r.Y);
            _diagramme.Dessiner(g, _theme);
            return bmp;
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.Fond;
            Invalidate();
        }
    }
}
