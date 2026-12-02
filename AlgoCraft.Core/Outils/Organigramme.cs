using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Outils
{
    /// <summary>
    /// Construction d'un algorigramme (organigramme normalisé) à partir de l'arbre syntaxique, partagée par
    /// AlgoCraft pour Windows (dessin GDI et export SVG) et AlgoCraft pour macOS (dessin Avalonia) :
    /// les Si ont leurs deux branches côte à côte qui se rejoignent, les boucles ont leur flèche de retour,
    /// chaque fonction ou procédure a son propre diagramme. Le résultat est une liste de primitives
    /// (formes, liaisons, étiquettes) en coordonnées du diagramme ; l'interface les dessine.
    /// </summary>
    public sealed class Organigramme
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
        /// <summary>Largeur d'un texte dans la police des formes (fournie par l'interface : WinForms, Avalonia). Par défaut, une estimation.</summary>
        public static Func<string, float> MesurerTexte { get; set; } = s => (s ?? "").Length * 7f;
        /// <summary>Hauteur d'une ligne de texte dans une forme.</summary>
        public static float HauteurLigneTexte { get; set; } = 18f;

        // ══════════════════════════════════════════════════════════════════
        // Construction
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Diagramme du programme principal.</summary>
        public static Organigramme DuProgramme(Programme p, bool anglais)
        {
            var seq = new Sequence();
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, anglais ? "Start" : "Début"));
            seq.Ajouter(DuBloc(p.Corps, anglais));
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, anglais ? "End" : "Fin"));
            return Construire(seq, p.Nom);
        }

        /// <summary>Diagramme d'une fonction ou d'une procédure.</summary>
        public static Organigramme DeLaRoutine(Routine r, bool anglais)
        {
            string ps = string.Join(", ", r.Parametres.Select(x => x.Nom));
            var seq = new Sequence();
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, $"{(anglais ? "Start" : "Début")} {r.Nom}({ps})"));
            seq.Ajouter(DuBloc(r.Corps, anglais));
            seq.Ajouter(new Noeud(Forme.Terminal, Role.Terminal, $"{(anglais ? "End" : "Fin")} {r.Nom}"));
            return Construire(seq, (r.EstFonction ? (anglais ? "Function " : "Fonction ") : (anglais ? "Procedure " : "Procédure ")) + r.Nom);
        }

        private static Organigramme Construire(Figure f, string titre)
        {
            var a = new Organigramme { Titre = titre };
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
                float tw = Lignes.Max(l => MesurerTexte(l));
                float lh = HauteurLigneTexte;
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
                    if (courant.Length > 0 && MesurerTexte(essai) > max)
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
    }
}
