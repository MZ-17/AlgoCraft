using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Compilation.PseudoCode
{
    public sealed class ErreurAnalyse : Exception
    {
        public int Ligne { get; }
        public ErreurAnalyse(int ligne, string message) : base($"ligne {ligne} : {message}") { Ligne = ligne; }
    }

    /// <summary>
    /// Construit l'arbre syntaxique d'un algorithme écrit en pseudo-code français
    /// (même syntaxe que celle acceptée par l'interpréteur).
    /// </summary>
    public sealed class AnalyseurPseudoCode
    {
        private const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Ident = @"[\p{L}_][\p{L}\d_]*";

        private List<KeyValuePair<int, string>> _lignes;   // (numéro de ligne d'origine, texte)
        private int _i;
        private List<Declaration> _portee;                  // déclarations de la portée en cours

        public Programme Analyser(string code)
        {
            _lignes = Preparer(code);
            _i = 0;
            var programme = new Programme();
            _portee = programme.Variables;

            while (_i < _lignes.Count)
            {
                string l = Texte;
                Match m;
                if ((m = Regex.Match(l, @"^Algorithme\s+(.+)$", Opt)).Success) { programme.Nom = Regex.Replace(m.Groups[1].Value, @"\W", ""); _i++; }
                else if (Regex.IsMatch(l, @"^(Variables|Constantes?)\s*:?$", Opt)) _i++;
                else if (l.StartsWith("//")) _i++;
                else if (Regex.IsMatch(l, @"^Structure\s+", Opt)) programme.Structures.Add(AnalyserStructure());
                else if (Regex.IsMatch(l, @"^(Fonction|Proc[ée]dure)\s+", Opt)) programme.Routines.Add(AnalyserRoutine(programme));
                else if (EssayerDeclaration(l, programme.Variables)) _i++;
                else if (Regex.IsMatch(l, @"^D[ée]but\s*$", Opt))
                {
                    _i++;
                    _portee = programme.Variables;
                    programme.Corps.AddRange(AnalyserBloc(t => Regex.IsMatch(t, @"^Fin\s*\.?$", Opt)));
                    if (_i >= _lignes.Count) throw new ErreurAnalyse(DerniereLigne, "'Fin' manquant à la fin de l'algorithme.");
                    _i++;
                }
                else throw new ErreurAnalyse(Ligne, $"« {l} » doit se trouver entre Debut et Fin.");
            }
            MarquerParametresParReference(programme);
            return programme;
        }

        #region Lignes

        private string Texte => _lignes[_i].Value;
        private int Ligne => _lignes[_i].Key;
        private int DerniereLigne => _lignes.Count > 0 ? _lignes[_lignes.Count - 1].Key : 1;

        private static List<KeyValuePair<int, string>> Preparer(string code)
        {
            var resultat = new List<KeyValuePair<int, string>>();
            string[] brutes = code.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int n = 0; n < brutes.Length; n++)
            {
                string l = brutes[n].Trim();
                while (l.EndsWith(";") && !DansChaine(l, l.Length - 1)) l = l.Substring(0, l.Length - 1).TrimEnd();
                if (l.Length > 0) resultat.Add(new KeyValuePair<int, string>(n + 1, l));
            }
            return resultat;
        }

        private static bool DansChaine(string s, int position)
        {
            bool dedans = false;
            for (int k = 0; k < position; k++) if (s[k] == '"') dedans = !dedans;
            return dedans;
        }

        #endregion

        #region Déclarations

        private StructureDef AnalyserStructure()
        {
            var s = new StructureDef { Nom = Regex.Match(Texte, @"^Structure\s+(" + Ident + ")", Opt).Groups[1].Value };
            int debut = Ligne;
            _i++;
            while (_i < _lignes.Count && !Regex.IsMatch(Texte, @"^Fin\s*Structure\b", Opt))
            {
                if (!Texte.StartsWith("//") && !EssayerDeclaration(Texte, s.Champs))
                    throw new ErreurAnalyse(Ligne, $"champ de structure attendu (ex. nom : chaine), trouvé « {Texte} ».");
                _i++;
            }
            if (_i >= _lignes.Count) throw new ErreurAnalyse(debut, "FinStructure manquant.");
            _i++;
            return s;
        }

        private bool EssayerDeclaration(string l, List<Declaration> cible)
        {
            var mTab = Regex.Match(l, @"^(" + Ident + @"(?:\s*,\s*" + Ident + @")*)\s*:\s*tableau\s*\[(.+)\]\s*(?:de\s+|d'|d’)\s*(" + Ident + @")$", Opt);
            if (mTab.Success)
            {
                var dims = Decouper(mTab.Groups[2].Value, ',').Select(d => AnalyserExpression(d, Ligne)).ToList();
                foreach (string nom in mTab.Groups[1].Value.Split(','))
                {
                    var decl = new Declaration { Nom = nom.Trim(), Type = NormaliserType(mTab.Groups[3].Value) };
                    decl.Dimensions.AddRange(dims);
                    Ajouter(cible, decl);
                }
                return true;
            }

            var mSimple = Regex.Match(l, @"^(" + Ident + @"(?:\s*,\s*" + Ident + @")*)\s*:\s*(" + Ident + @")$", Opt);
            if (mSimple.Success && !Regex.IsMatch(l, @"^(Si|Pour|Tant|Ecrire|Lire)\b", Opt))
            {
                foreach (string nom in mSimple.Groups[1].Value.Split(','))
                    Ajouter(cible, new Declaration { Nom = nom.Trim(), Type = NormaliserType(mSimple.Groups[2].Value) });
                return true;
            }
            return false;
        }

        private static void Ajouter(List<Declaration> cible, Declaration d)
        {
            if (!cible.Any(x => string.Equals(x.Nom, d.Nom, StringComparison.OrdinalIgnoreCase)))
                cible.Add(d);
        }

        public static string NormaliserType(string type)
        {
            string t = type.Trim();
            switch (t.ToLowerInvariant())
            {
                case "entier": case "entiers": case "integer": case "int": return "entier";
                case "reel": case "réel": case "reels": case "réels": case "real": case "double": return "reel";
                case "chaine": case "chaîne": case "chaines": case "chaînes": case "string": case "caractere": case "caractère": return "chaine";
                case "booleen": case "booléen": case "booleens": case "booléens": case "boolean": case "bool": return "booleen";
                default: return t;   // nom de structure
            }
        }

        private Routine AnalyserRoutine(Programme programme)
        {
            int debut = Ligne;
            string l = Texte;
            var r = new Routine();
            var mF = Regex.Match(l, @"^Fonction\s+(" + Ident + @")\s*\((.*)\)\s*(?::\s*(" + Ident + @"))?$", Opt);
            var mP = Regex.Match(l, @"^Proc[ée]dure\s+(" + Ident + @")\s*(?:\((.*)\))?$", Opt);
            string parametres;
            if (mF.Success)
            {
                r.Nom = mF.Groups[1].Value;
                r.TypeRetour = mF.Groups[3].Success ? NormaliserType(mF.Groups[3].Value) : "entier";
                parametres = mF.Groups[2].Value;
            }
            else if (mP.Success)
            {
                r.Nom = mP.Groups[1].Value;
                parametres = mP.Groups[2].Value;
            }
            else throw new ErreurAnalyse(debut, "en-tête invalide. Exemple : Fonction carre(n : entier) : entier");

            // "a, b : entier" : un paramètre sans type prend celui du suivant
            string typeSuivant = "entier";
            var liste = new List<Parametre>();
            foreach (string p in Decouper(parametres ?? "", ',').Reverse())
            {
                if (string.IsNullOrWhiteSpace(p)) continue;
                var parts = p.Split(':');
                if (parts.Length > 1) typeSuivant = NormaliserType(parts[1]);
                liste.Insert(0, new Parametre { Nom = Regex.Replace(parts[0].Trim(), @"^(var|ref|E/S|ES|E|S)\s+", "", Opt), Type = typeSuivant });
            }
            r.Parametres.AddRange(liste);

            string fin = mF.Success ? @"^Fin\s*Fonction\b" : @"^Fin\s*Proc[ée]dure\b";
            _i++;
            var porteePrecedente = _portee;
            _portee = r.Locales;
            r.Corps.AddRange(AnalyserBloc(t => Regex.IsMatch(t, fin, Opt)));
            _portee = porteePrecedente;
            if (_i >= _lignes.Count) throw new ErreurAnalyse(debut, (mF.Success ? "FinFonction" : "FinProcedure") + " manquant.");
            _i++;
            return r;
        }

        // Paramètre de procédure modifié dans son corps → passage par référence (comme l'interpréteur)
        private static void MarquerParametresParReference(Programme programme)
        {
            foreach (var r in programme.Routines.Where(x => !x.EstFonction))
            {
                var modifies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                CollecterCibles(r.Corps, modifies);
                foreach (var p in r.Parametres) p.ParReference = modifies.Contains(p.Nom);
            }
        }

        private static void CollecterCibles(IEnumerable<Instruction> instructions, HashSet<string> noms)
        {
            foreach (var ins in instructions)
            {
                switch (ins)
                {
                    case Affectation a: noms.Add(NomRacine(a.Cible)); break;
                    case Lecture l: foreach (var c in l.Cibles) noms.Add(NomRacine(c)); break;
                    case Si s:
                        foreach (var b in s.Branches) CollecterCibles(b.Value, noms);
                        if (s.Sinon != null) CollecterCibles(s.Sinon, noms);
                        break;
                    case Pour p: noms.Add(p.Variable); CollecterCibles(p.Corps, noms); break;
                    case TantQue t: CollecterCibles(t.Corps, noms); break;
                    case Repeter rp: CollecterCibles(rp.Corps, noms); break;
                }
            }
        }

        public static string NomRacine(Expression e)
        {
            switch (e)
            {
                case VariableExpr v: return v.Nom;
                case IndexExpr ix: return ix.Nom;
                case ChampExpr c: return c.Variable;
                default: return "";
            }
        }

        #endregion

        #region Instructions

        private List<Instruction> AnalyserBloc(Func<string, bool> arret)
        {
            var bloc = new List<Instruction>();
            while (_i < _lignes.Count && !arret(Texte))
            {
                string l = Texte;
                int ligne = Ligne;
                Match m;

                if (l.StartsWith("//")) { bloc.Add(new Commentaire { Texte = l.Substring(2).Trim(), Ligne = ligne }); _i++; continue; }
                if (Regex.IsMatch(l, @"^(D[ée]but(Fonction|Proc[ée]dure)?|Variables|Fin)\s*$", Opt)) { _i++; continue; }
                if (EssayerDeclaration(l, _portee)) { _i++; continue; }

                if (Regex.IsMatch(l, @"^Si\b", Opt)) { bloc.Add(AnalyserSi()); continue; }
                if (Regex.IsMatch(l, @"^Pour\b", Opt)) { bloc.Add(AnalyserPour()); continue; }
                if (Regex.IsMatch(l, @"^Tant\s*que\b", Opt)) { bloc.Add(AnalyserTantQue()); continue; }
                if (Regex.IsMatch(l, @"^R[ée]p[ée]ter\s*$", Opt)) { bloc.Add(AnalyserRepeter()); continue; }

                if ((m = Regex.Match(l, @"^[EÉ]crire\s*\((.*)\)$", Opt)).Success)
                {
                    var e = new Ecriture { Ligne = ligne };
                    if (!string.IsNullOrWhiteSpace(m.Groups[1].Value))
                        e.Elements.AddRange(Decouper(m.Groups[1].Value, ',').Select(x => AnalyserExpression(x, ligne)));
                    bloc.Add(e);
                }
                else if ((m = Regex.Match(l, @"^Lire\s*\((.*)\)$", Opt)).Success)
                {
                    var lec = new Lecture { Ligne = ligne };
                    lec.Cibles.AddRange(Decouper(m.Groups[1].Value, ',').Select(x => AnalyserCible(x, ligne)));
                    bloc.Add(lec);
                }
                else if ((m = Regex.Match(l, @"^(?:Retourner|Retourne|Retour|Renvoyer|Renvoie)\b\s*(?:<-|←)?\s*(.*)$", Opt)).Success)
                {
                    string expr = m.Groups[1].Value.Trim();
                    bloc.Add(new Retour { Ligne = ligne, Valeur = expr.Length == 0 ? null : AnalyserExpression(expr, ligne) });
                }
                else if (DecouperAffectation(l, out string gauche, out string droite))
                {
                    bloc.Add(new Affectation { Ligne = ligne, Cible = AnalyserCible(gauche, ligne), Valeur = AnalyserExpression(droite, ligne) });
                }
                else if (Regex.IsMatch(l, @"^" + Ident + @"\s*\(.*\)$", Opt) && AnalyserExpression(l, ligne) is AppelExpr appel)
                {
                    bloc.Add(new AppelInstruction { Ligne = ligne, Appel = appel });
                }
                else
                {
                    throw new ErreurAnalyse(ligne, $"instruction non reconnue « {l} ».");
                }
                _i++;
            }
            return bloc;
        }

        private Si AnalyserSi()
        {
            int debut = Ligne;
            var m = Regex.Match(Texte, @"^Si\s+(.+?)\s+Alors$", Opt);
            if (!m.Success) throw new ErreurAnalyse(debut, "syntaxe : Si condition Alors");
            var si = new Si { Ligne = debut };
            Expression condition = AnalyserExpression(m.Groups[1].Value, debut);
            _i++;
            while (true)
            {
                var corps = AnalyserBloc(t => Regex.IsMatch(t, @"^(Sinon\b|Fin\s*Si\b)", Opt));
                if (condition != null) si.Branches.Add(new KeyValuePair<Expression, List<Instruction>>(condition, corps));
                else si.Sinon = corps;

                if (_i >= _lignes.Count) throw new ErreurAnalyse(debut, "FinSi manquant.");
                string l = Texte;
                _i++;
                if (Regex.IsMatch(l, @"^Fin\s*Si\b", Opt)) return si;

                var mSinonSi = Regex.Match(l, @"^Sinon\s*Si\s+(.+?)\s+Alors$", Opt);
                if (mSinonSi.Success)
                {
                    if (si.Sinon != null) throw new ErreurAnalyse(_lignes[_i - 1].Key, "SinonSi après Sinon.");
                    condition = AnalyserExpression(mSinonSi.Groups[1].Value, _lignes[_i - 1].Key);
                }
                else if (Regex.IsMatch(l, @"^Sinon$", Opt))
                {
                    if (si.Sinon != null) throw new ErreurAnalyse(_lignes[_i - 1].Key, "deux Sinon dans le même Si.");
                    condition = null;
                }
                else throw new ErreurAnalyse(_lignes[_i - 1].Key, $"« {l} » inattendu dans un Si.");
            }
        }

        private Pour AnalyserPour()
        {
            int debut = Ligne;
            var m = Regex.Match(Texte,
                @"^Pour\s+(" + Ident + @")\s*(?:allant\s+de|de|<-|←|=)\s*(.+?)\s+(?:à|a|jusqu'à|jusqu’à)\s+(.+?)(?:\s+pas\s+(?:de\s+)?(.+?))?\s+Faire$", Opt);
            if (!m.Success) throw new ErreurAnalyse(debut, "syntaxe : Pour i allant de 1 à N Faire");

            var pour = new Pour
            {
                Ligne = debut,
                Variable = m.Groups[1].Value,
                Debut = AnalyserExpression(m.Groups[2].Value, debut),
                Fin = AnalyserExpression(m.Groups[3].Value, debut),
                Pas = m.Groups[4].Success ? AnalyserExpression(m.Groups[4].Value, debut) : null
            };
            pour.Descendant = EstDescendant(pour);
            _i++;
            pour.Corps.AddRange(AnalyserBloc(t => Regex.IsMatch(t, @"^Fin\s*Pour\b", Opt)));
            if (_i >= _lignes.Count) throw new ErreurAnalyse(debut, "FinPour manquant.");
            _i++;
            return pour;
        }

        // Sens de la boucle : signe du pas s'il est connu ; sinon comme l'interpréteur (début > fin → vers le bas),
        // en supposant qu'une borne de fin 0 ou 1 avec un début calculé signifie un compte à rebours.
        private static bool EstDescendant(Pour p)
        {
            if (p.Pas != null)
            {
                double? pas = ValeurConstante(p.Pas);
                return pas.HasValue && pas.Value < 0;
            }
            double? d = ValeurConstante(p.Debut), f = ValeurConstante(p.Fin);
            if (d.HasValue && f.HasValue) return d.Value > f.Value;
            return !d.HasValue && f.HasValue && f.Value <= 1;
        }

        public static double? ValeurConstante(Expression e)
        {
            if (e is Litteral l && l.Valeur is double d) return d;
            if (e is UnaireExpr u && u.Operateur == "-" && ValeurConstante(u.Operande) is double v) return -v;
            return null;
        }

        private TantQue AnalyserTantQue()
        {
            int debut = Ligne;
            var m = Regex.Match(Texte, @"^Tant\s*que\s+(.+?)\s+Faire$", Opt);
            if (!m.Success) throw new ErreurAnalyse(debut, "syntaxe : TantQue condition Faire");
            var tq = new TantQue { Ligne = debut, Condition = AnalyserExpression(m.Groups[1].Value, debut) };
            _i++;
            tq.Corps.AddRange(AnalyserBloc(t => Regex.IsMatch(t, @"^Fin\s*Tant\s*que\b", Opt)));
            if (_i >= _lignes.Count) throw new ErreurAnalyse(debut, "FinTantQue manquant.");
            _i++;
            return tq;
        }

        private Repeter AnalyserRepeter()
        {
            int debut = Ligne;
            var r = new Repeter { Ligne = debut };
            _i++;
            r.Corps.AddRange(AnalyserBloc(t => Regex.IsMatch(t, @"^Jusqu", Opt)));
            if (_i >= _lignes.Count) throw new ErreurAnalyse(debut, "Jusqua manquant après Repeter.");
            string condition = Regex.Replace(Texte, @"^Jusqu(?:'|’)?\s*(?:à|a)?\s*", "", Opt).Trim();
            r.Condition = AnalyserExpression(condition, Ligne);
            _i++;
            return r;
        }

        private static bool DecouperAffectation(string ligne, out string gauche, out string droite)
        {
            gauche = droite = null;
            bool dansChaine = false;
            for (int k = 0; k < ligne.Length; k++)
            {
                char c = ligne[k];
                if (c == '"') dansChaine = !dansChaine;
                if (dansChaine) continue;
                int longueur = c == '←' ? 1
                    : (k + 1 < ligne.Length && ((c == '<' && ligne[k + 1] == '-') || (c == ':' && ligne[k + 1] == '='))) ? 2 : 0;
                if (longueur == 0) continue;
                gauche = ligne.Substring(0, k).Trim();
                droite = ligne.Substring(k + longueur).Trim();
                return gauche.Length > 0 && droite.Length > 0 &&
                       Regex.IsMatch(gauche, @"^" + Ident + @"\s*(\[.*\]\s*)*(\.\s*" + Ident + @")?$");
            }
            return false;
        }

        private Expression AnalyserCible(string texte, int ligne)
        {
            var e = AnalyserExpression(texte, ligne);
            if (e is VariableExpr || e is IndexExpr || e is ChampExpr) return e;
            throw new ErreurAnalyse(ligne, $"« {texte.Trim()} » n'est pas une variable modifiable.");
        }

        #endregion

        #region Expressions

        private List<Jeton> _jetons;
        private int _p;
        private int _ligneExpr;

        public Expression AnalyserExpression(string texte, int ligne)
        {
            _ligneExpr = ligne;
            _jetons = Tokeniser(texte.Trim(), ligne);
            _p = 0;
            var e = Ou();
            if (Courant.Type != TypeJeton.Fin) throw new ErreurAnalyse(ligne, $"symbole inattendu « {Courant.Texte} » dans « {texte.Trim()} ».");
            return e;
        }

        private Expression Ou()
        {
            var g = Et();
            while (Mot("OU", "OR")) { _p++; g = new BinaireExpr { Operateur = "OU", Gauche = g, Droite = Et() }; }
            return g;
        }

        private Expression Et()
        {
            var g = Non();
            while (Mot("ET", "AND")) { _p++; g = new BinaireExpr { Operateur = "ET", Gauche = g, Droite = Non() }; }
            return g;
        }

        private Expression Non()
        {
            if (Mot("NON", "NOT")) { _p++; return new UnaireExpr { Operateur = "NON", Operande = Non() }; }
            return Comparaison();
        }

        private static readonly Dictionary<string, string> _comparaisons = new Dictionary<string, string>
        { { "=", "=" }, { "==", "=" }, { "<>", "<>" }, { "!=", "<>" }, { "<", "<" }, { ">", ">" }, { "<=", "<=" }, { ">=", ">=" } };

        private Expression Comparaison()
        {
            var g = Addition();
            while (Courant.Type == TypeJeton.Operateur && _comparaisons.ContainsKey(Courant.Texte))
            {
                string op = _comparaisons[Courant.Texte]; _p++;
                g = new BinaireExpr { Operateur = op, Gauche = g, Droite = Addition() };
            }
            return g;
        }

        private Expression Addition()
        {
            var g = Multiplication();
            while (Op("+") || Op("-") || Op("&"))
            {
                string op = Courant.Texte == "&" ? "+" : Courant.Texte; _p++;
                g = new BinaireExpr { Operateur = op, Gauche = g, Droite = Multiplication() };
            }
            return g;
        }

        private Expression Multiplication()
        {
            var g = Unaire();
            while (Op("*") || Op("/") || Op("%") || Mot("MOD", "MODULO", "DIV"))
            {
                string op = Courant.Texte.ToUpperInvariant();
                if (op == "%" || op == "MODULO") op = "MOD";
                _p++;
                g = new BinaireExpr { Operateur = op, Gauche = g, Droite = Unaire() };
            }
            return g;
        }

        private Expression Unaire()
        {
            if (Op("-")) { _p++; return new UnaireExpr { Operateur = "-", Operande = Unaire() }; }
            if (Op("+")) { _p++; return Unaire(); }
            return Puissance();
        }

        private Expression Puissance()
        {
            var b = Primaire();
            if (Op("^")) { _p++; return new BinaireExpr { Operateur = "^", Gauche = b, Droite = Unaire() }; }
            return b;
        }

        private Expression Primaire()
        {
            var j = Courant;
            switch (j.Type)
            {
                case TypeJeton.Nombre:
                    _p++;
                    return new Litteral { Valeur = double.Parse(j.Texte, CultureInfo.InvariantCulture), Texte = j.Texte };
                case TypeJeton.Chaine:
                    _p++;
                    return new Litteral { Valeur = j.Texte };
                case TypeJeton.Operateur when j.Texte == "(":
                    _p++;
                    var e = Ou();
                    Attendre(")");
                    return e;
                case TypeJeton.Identifiant:
                    string mot = j.Texte.ToUpperInvariant();
                    if (mot == "VRAI" || mot == "TRUE") { _p++; return new Litteral { Valeur = true }; }
                    if (mot == "FAUX" || mot == "FALSE") { _p++; return new Litteral { Valeur = false }; }
                    _p++;
                    if (Op("("))
                    {
                        _p++;
                        var appel = new AppelExpr { Nom = j.Texte };
                        if (!Op(")"))
                        {
                            appel.Arguments.Add(Ou());
                            while (Op(",")) { _p++; appel.Arguments.Add(Ou()); }
                        }
                        Attendre(")");
                        return appel;
                    }
                    if (Op("["))
                    {
                        var ix = new IndexExpr { Nom = j.Texte };
                        while (Op("["))
                        {
                            _p++;
                            ix.Indices.Add(Ou());
                            while (Op(",")) { _p++; ix.Indices.Add(Ou()); }
                            Attendre("]");
                        }
                        return ix;
                    }
                    if (Op("."))
                    {
                        _p++;
                        if (Courant.Type != TypeJeton.Identifiant) throw new ErreurAnalyse(_ligneExpr, "nom de champ attendu après '.'");
                        var champ = new ChampExpr { Variable = j.Texte, Champ = Courant.Texte };
                        _p++;
                        return champ;
                    }
                    return new VariableExpr { Nom = j.Texte };
                case TypeJeton.Fin:
                    throw new ErreurAnalyse(_ligneExpr, "expression incomplète.");
                default:
                    throw new ErreurAnalyse(_ligneExpr, $"symbole inattendu « {j.Texte} ».");
            }
        }

        private void Attendre(string op)
        {
            if (!Op(op)) throw new ErreurAnalyse(_ligneExpr, $"« {op} » manquant.");
            _p++;
        }

        private enum TypeJeton { Nombre, Chaine, Identifiant, Operateur, Fin }
        private sealed class Jeton { public TypeJeton Type; public string Texte; }

        private Jeton Courant => _jetons[Math.Min(_p, _jetons.Count - 1)];
        private bool Op(string o) => Courant.Type == TypeJeton.Operateur && Courant.Texte == o;
        private bool Mot(params string[] mots) =>
            Courant.Type == TypeJeton.Identifiant && mots.Any(m => string.Equals(m, Courant.Texte, StringComparison.OrdinalIgnoreCase));

        private static List<Jeton> Tokeniser(string s, int ligne)
        {
            var jetons = new List<Jeton>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                int debut = i;
                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    while (i < s.Length && char.IsDigit(s[i])) i++;
                    if (i < s.Length - 1 && s[i] == '.' && char.IsDigit(s[i + 1])) { i++; while (i < s.Length && char.IsDigit(s[i])) i++; }
                    jetons.Add(new Jeton { Type = TypeJeton.Nombre, Texte = s.Substring(debut, i - debut) });
                    continue;
                }
                if (c == '"' || c == '«' || c == '“')
                {
                    char fin = c == '"' ? '"' : c == '«' ? '»' : '”';
                    var sb = new StringBuilder();
                    i++;
                    while (i < s.Length && s[i] != fin) sb.Append(s[i++]);
                    if (i >= s.Length) throw new ErreurAnalyse(ligne, "guillemet fermant manquant.");
                    i++;
                    jetons.Add(new Jeton { Type = TypeJeton.Chaine, Texte = sb.ToString() });
                    continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    jetons.Add(new Jeton { Type = TypeJeton.Identifiant, Texte = s.Substring(debut, i - debut) });
                    continue;
                }
                string deux = i + 1 < s.Length ? s.Substring(i, 2) : "";
                if (deux == "<=" || deux == ">=" || deux == "<>" || deux == "!=" || deux == "==")
                {
                    jetons.Add(new Jeton { Type = TypeJeton.Operateur, Texte = deux });
                    i += 2;
                    continue;
                }
                string op = c == '≤' ? "<=" : c == '≥' ? ">=" : c == '≠' ? "<>" : c == '×' ? "*" : c == '÷' ? "/" : c.ToString();
                if ("+-*/%^()[],.<>=&<=>=<>".IndexOf(op[0]) < 0 && op.Length == 1)
                    throw new ErreurAnalyse(ligne, $"caractère « {c} » non reconnu.");
                jetons.Add(new Jeton { Type = TypeJeton.Operateur, Texte = op });
                i++;
            }
            jetons.Add(new Jeton { Type = TypeJeton.Fin, Texte = "fin de l'expression" });
            return jetons;
        }

        // Découpe au premier niveau (hors parenthèses, crochets et chaînes)
        public static List<string> Decouper(string texte, char separateur)
        {
            var parts = new List<string>();
            int niveau = 0, debut = 0;
            bool dansChaine = false;
            for (int k = 0; k < texte.Length; k++)
            {
                char c = texte[k];
                if (c == '"') dansChaine = !dansChaine;
                else if (dansChaine) continue;
                else if (c == '(' || c == '[') niveau++;
                else if (c == ')' || c == ']') niveau--;
                else if (c == separateur && niveau == 0) { parts.Add(texte.Substring(debut, k - debut).Trim()); debut = k + 1; }
            }
            parts.Add(texte.Substring(debut).Trim());
            return parts;
        }

        #endregion
    }
}
