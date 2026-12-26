using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Traduction vers C++17 : std::string, std::vector, entrées-sorties avec iostream.</summary>
    public sealed class GenerateurCpp : GenerateurAccolades
    {
        public override string Langage => "C++";
        public override string Extension => ".cpp";

        private static readonly HashSet<string> _reserves = new HashSet<string>
        {
            "alignas", "alignof", "and", "and_eq", "asm", "auto", "bitand", "bitor", "bool", "break", "case", "catch", "char",
            "class", "compl", "const", "constexpr", "const_cast", "continue", "decltype", "default", "delete", "do", "double",
            "dynamic_cast", "else", "enum", "explicit", "export", "extern", "false", "float", "for", "friend", "goto", "if",
            "inline", "int", "long", "mutable", "namespace", "new", "noexcept", "not", "not_eq", "nullptr", "operator", "or",
            "or_eq", "private", "protected", "public", "register", "reinterpret_cast", "return", "short", "signed", "sizeof",
            "static", "static_assert", "static_cast", "struct", "switch", "template", "this", "throw", "true", "try", "typedef",
            "typeid", "typename", "union", "unsigned", "using", "virtual", "void", "volatile", "wchar_t", "while", "xor", "xor_eq",
            "main", "std", "string", "vector", "cout", "cin", "endl", "max", "min", "abs", "pow", "sqrt", "floor", "round",
            "cos", "sin", "tan", "log", "log10", "exp", "rand", "srand", "time", "fmod", "fmax", "fmin", "count", "size", "y0", "y1", "j0", "j1"
        };
        protected override ISet<string> MotsReserves => _reserves;
        protected override ISet<string> NomsAides => new HashSet<string> { "texte", "arrondi", "majuscule", "minuscule", "lireEntier", "lireReel", "lireChaine", "lireBooleen", "longueur", "caractere", "sous_chaine", "octet", "en_reel",
            "position", "remplacer", "inverser", "sans_espaces", "code_car", "car", "depiler", "defiler", "indice_de", "lire_fichier", "lignes_fichier", "ecrire_fichier", "ifstream", "ofstream",
            "entier_sur", "somme_sure", "difference_sure", "produit_sur" };

        private string Type(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "int",
            GenreType.Reel => "double",
            GenreType.Chaine => "string",
            GenreType.Booleen => "bool",
            GenreType.Structure => Nom(t.Structure),
            GenreType.Tableau => Vecteur(t.Element, t.NbDimensions),
            _ => "void"
        };

        private string Vecteur(TypeAlgo element, int dims)
        {
            string r = Type(element);
            for (int d = 0; d < dims; d++) r = $"vector<{r}>";
            return r;
        }

        private string Defaut(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "0",
            GenreType.Reel => "0.0",
            GenreType.Chaine => "\"\"",
            GenreType.Booleen => "false",
            GenreType.Structure => "{}",
            _ => "{}"
        };

        protected override void GenererProgramme()
        {
            string contenu = Capturer(GenererCorpsProgramme);
            L("// " + EnTete);
            L("#include <iostream>");
            L("#include <string>");
            if (Prog.Globales.Concat(Prog.Routines.SelectMany(r => r.Symboles)).Any(s => s.Type.EstTableau)) L("#include <vector>");
            if (Aides.Contains("cmath")) L("#include <cmath>");
            if (Aides.Contains("texte")) { L("#include <sstream>"); L("#include <iomanip>"); }
            if (Aides.Contains("algorithm")) L("#include <algorithm>");
            if (Aides.Contains("hasard")) { L("#include <cstdlib>"); L("#include <ctime>"); }
            else if (Aides.Contains("cstdlib")) L("#include <cstdlib>");
            if (Aides.Contains("fichiers")) { L("#include <fstream>"); if (!Aides.Contains("texte")) L("#include <sstream>"); }
            if (Aides.Contains("stdexcept")) L("#include <stdexcept>");
            L("using namespace std;");
            L();
            GenererAides();
            EcrireBibliotheque(Bibliotheque.Langue.Cpp);
            Brut(contenu);
        }

        private void GenererCorpsProgramme()
        {
            foreach (var s in Prog.Structures)
            {
                L($"struct {Nom(s)} {{");
                Indenter(() => { for (int k = 0; k < s.Champs.Count; k++) L($"{Type(s.Champs[k].Type)} {NomChamp(s, k)} = {Defaut(s.Champs[k].Type)};"); });
                L("};");
                L();
            }
            foreach (var c in Prog.Constantes) L($"const {Type(c.Symbole.Type)} {Nom(c.Symbole)} = {E(c.Valeur)};");
            if (Prog.Constantes.Count > 0) L();
            foreach (var s in Prog.Globales) L(Declarer(s, true));
            if (Prog.Globales.Count > 0) L();

            // Prototypes : les fonctions peuvent s'appeler dans n'importe quel ordre
            if (Prog.Routines.Count > 1)
            {
                foreach (var r in Prog.Routines) L(Signature(r) + ";");
                L();
            }
            foreach (var r in Prog.Routines)
            {
                RoutineCourante = r;
                L(Signature(r) + " {");
                Indenter(() =>
                {
                    var locales = r.Symboles.Where(s => s.Genre == GenreSymbole.Locale).ToList();
                    foreach (var s in locales) L(Declarer(s, false));
                    Corps(r.Corps, locales);
                    if (r.EstFonction && !AnalyseurSemantique.TerminePartout(r.Corps))
                        L($"return {Defaut(r.TypeRetour)};   // n'arrive pas si chaque chemin se termine par Retourne");
                });
                L("}");
                L();
                RoutineCourante = null;
            }

            L("int main() {");
            Indenter(() =>
            {
                if (Aides.Contains("hasard")) L("srand((unsigned) time(nullptr));");
                Corps(Prog.Corps, Prog.Globales);
                L("return 0;");
            });
            L("}");
        }

        private string Signature(Routine r)
        {
            string retour = r.EstFonction ? Type(r.TypeRetour) : "void";
            // Paramètres S et E/S : référence (&). Tableau passé par valeur : référence s'il n'est pas modifié (pas de copie
            // inutile), copie du vector sinon (passage par valeur réel).
            string ps = string.Join(", ", r.Parametres.Select((p, k) =>
                p.ParReference || (p.Type.EstTableau && !TableauACopier(r, k)) ? $"{Type(p.Type)}& {Nom(p.Symbole)}" : $"{Type(p.Type)} {Nom(p.Symbole)}"));
            return $"{retour} {Nom(r)}({ps})";
        }

        protected override string Declarer(Symbole s, bool global)
        {
            if (ValeurDeclaree(s) is Expression v) return $"{Type(s.Type)} {Nom(s)} = {(v is TableauExpr t ? Accolades(t, s.Type) : Converti(v, s.Type))};";
            if (s.Type.EstListe) return $"{Type(s.Type)} {Nom(s)};";   // liste : vector vide au départ
            if (s.Type.EstTableau)
                return TailleVariable(s) ? $"{Type(s.Type)} {Nom(s)};" : $"{Type(s.Type)} {Nom(s)}{Construction(s.Type)};";
            if (s.Type.EstStructure) return $"{Type(s.Type)} {Nom(s)};";
            return $"{Type(s.Type)} {Nom(s)} = {Defaut(s.Type)};";
        }

        // En C++, un entier ne devient pas tout seul un double entre accolades : conversion écrite
        protected override string NouveauTableau(TableauExpr t, TypeAlgo type) =>
            Type(type) + EntreCrochets(t, "{", "}", e => type.Element.Genre == GenreType.Reel && EstEntier(e) && !(e is Litteral)
                ? $"(double) {Par(Expr(e), P_UNAIRE)}" : Converti(e, type.Element));

        /// <summary>« (5) » ou « (3, vector&lt;int&gt;(4)) ».</summary>
        private string Construction(TypeAlgo t)
        {
            var dims = t.Dimensions.Select(E).ToList();
            string r = $"({dims[^1]})";
            for (int d = dims.Count - 2; d >= 0; d--) r = $"({dims[d]}, {Vecteur(t.Element, dims.Count - d - 1)}{r})";
            return r;
        }

        protected override IEnumerable<string> CreerTableau(Symbole s)
        {
            yield return $"{Nom(s)} = {Type(s.Type)}{Construction(s.Type)};";
        }

        private void GenererAides()
        {
            // Version 5 : piles, files et fichiers texte
            if (Aides.Contains("depiler"))
                L("template <typename T> T depiler(vector<T>& pile) { T x = pile.back(); pile.pop_back(); return x; }");
            if (Aides.Contains("defiler"))
                L("template <typename T> T defiler(vector<T>& file) { T x = file.front(); file.erase(file.begin()); return x; }");
            if (Aides.Contains("indice_de"))
                L("template <typename T, typename U> int indice_de(const vector<T>& l, const U& x) { for (size_t i = 0; i < l.size(); i++) if (l[i] == x) return (int) i; return -1; }");
            if (Aides.Contains("fichiers"))
            {
                L("string lire_fichier(const string& nom) {");
                Indenter(() =>
                {
                    L("ifstream f(nom);");
                    L("if (!f) { cerr << \"Impossible de lire \" << nom << endl; exit(1); }");
                    L("stringstream ss; ss << f.rdbuf(); string s = ss.str();");
                    L("string r; for (char c : s) if (c != '\\r') r += c;");
                    L("return r;");
                });
                L("}");
                L("vector<string> lignes_fichier(const string& nom) {");
                Indenter(() =>
                {
                    L("vector<string> lignes; string texte = lire_fichier(nom), ligne;");
                    L("stringstream ss(texte);");
                    L("while (getline(ss, ligne)) lignes.push_back(ligne);");
                    L("return lignes;");
                });
                L("}");
                L("void ecrire_fichier(const string& nom, const string& texte, bool ajouter) {");
                Indenter(() =>
                {
                    L("ofstream f(nom, ajouter ? ios::app : ios::trunc);");
                    L("if (!f) { cerr << \"Impossible d'écrire \" << nom << endl; exit(1); }");
                    L("f << texte;");
                    L("if (ajouter) f << '\\n';   // AjouterFichier : le texte puis un retour à la ligne");
                });
                L("}");
            }
            if (Aides.Overlaps(new[] { "depiler", "defiler", "indice_de", "fichiers" })) L();
            if (Aides.Contains("texte"))
            {
                L("// Affichage comme AlgoCraft : réels sans zéros inutiles (10 décimales au plus), Vrai / Faux");
                L("string texte(double x) {");
                Indenter(() =>
                {
                    L("ostringstream o;");
                    L("o << fixed << setprecision(10) << x;");
                    L("string s = o.str();");
                    L("s.erase(s.find_last_not_of('0') + 1);");
                    L("if (!s.empty() && s.back() == '.') s.pop_back();");
                    L("return s == \"-0\" ? \"0\" : s;");
                });
                L("}");
                L();
                L("string texte(bool b) { return b ? \"Vrai\" : \"Faux\"; }");
                L();
            }
            if (Aides.Contains("entier_sur"))
            {
                L("// Calculs vérifiés : un résultat trop grand pour un int arrête le programme (sinon il serait faux)");
                L("int entier_sur(long long r) { if (r > 2147483647LL || r < -2147483647LL - 1) throw overflow_error(\"Dépassement de capacité : \" + to_string(r) + \" ne tient pas dans un entier\"); return (int) r; }");
                if (Aides.Contains("somme_sure")) L("int somme_sure(int a, int b) { return entier_sur((long long) a + b); }");
                if (Aides.Contains("difference_sure")) L("int difference_sure(int a, int b) { return entier_sur((long long) a - b); }");
                if (Aides.Contains("produit_sur")) L("int produit_sur(int a, int b) { return entier_sur((long long) a * b); }");
                L();
            }
            if (Aides.Contains("arrondi"))
            {
                L("double arrondi(double x, int decimales) {");
                Indenter(() => { L("double f = pow(10.0, decimales);"); L("return round(x * f) / f;"); });
                L("}");
                L();
            }
            if (Aides.Contains("longueur") || Aides.Contains("caractere") || Aides.Contains("sous_chaine"))
            {
                L("// Les textes sont en UTF-8 : un caractère accentué occupe plusieurs octets.");
                L("// Ces fonctions comptent les caractères, comme l'algorithme.");
                L("size_t octet(const string& s, int i) { size_t k = 0; while (k < s.size() && i > 0) { k++; while (k < s.size() && ((unsigned char) s[k] & 0xC0) == 0x80) k++; i--; } return k; }");
                if (Aides.Contains("longueur")) L("int longueur(const string& s) { int n = 0; for (unsigned char c : s) if ((c & 0xC0) != 0x80) n++; return n; }");
                if (Aides.Contains("caractere")) L("string caractere(const string& s, int i) { size_t d = octet(s, i); return s.substr(d, octet(s, i + 1) - d); }");
                if (Aides.Contains("sous_chaine")) L("string sous_chaine(const string& s, int debut, int n) { size_t d = octet(s, debut); return s.substr(d, octet(s, debut + n) - d); }");
                L();
            }
            if (Aides.Contains("en_reel"))
            {
                L("double en_reel(string s) { for (char& c : s) if (c == ',') c = '.'; return stod(s); }");
                L();
            }
            if (Aides.Contains("position"))
            {
                L("// Position du motif en nombre de caractères (UTF-8), ou -1 s'il est absent");
                L("int position(const string& s, const string& motif) { size_t k = s.find(motif); if (k == string::npos) return -1; int n = 0; for (size_t i = 0; i < k; i++) if (((unsigned char) s[i] & 0xC0) != 0x80) n++; return n; }");
                L();
            }
            if (Aides.Contains("remplacer"))
            {
                L("string remplacer(string s, const string& ancien, const string& nouveau) { size_t k = 0; while ((k = s.find(ancien, k)) != string::npos) { s.replace(k, ancien.size(), nouveau); k += nouveau.size(); } return s; }");
                L();
            }
            if (Aides.Contains("inverser"))
            {
                L("// Texte à l'envers, caractère par caractère (un caractère accentué occupe plusieurs octets)");
                L("string inverser(const string& s) { string r; size_t i = s.size(); while (i > 0) { size_t d = i - 1; while (d > 0 && ((unsigned char) s[d] & 0xC0) == 0x80) d--; r += s.substr(d, i - d); i = d; } return r; }");
                L();
            }
            if (Aides.Contains("sans_espaces"))
            {
                L("string sans_espaces(const string& s) { size_t d = s.find_first_not_of(\" \\t\\r\\n\"); if (d == string::npos) return \"\"; size_t f = s.find_last_not_of(\" \\t\\r\\n\"); return s.substr(d, f - d + 1); }");
                L();
            }
            if (Aides.Contains("code_car"))
            {
                L("// Code Unicode du premier caractère (décodage UTF-8)");
                L("int code_car(const string& s) { unsigned char c = s[0]; if (c < 0x80) return c; int n = c >= 0xF0 ? 3 : c >= 0xE0 ? 2 : 1; int v = c & (0x3F >> n); for (int k = 1; k <= n && k < (int) s.size(); k++) v = (v << 6) | ((unsigned char) s[k] & 0x3F); return v; }");
                L();
            }
            if (Aides.Contains("car"))
            {
                L("// Caractère de code c (encodage UTF-8)");
                L("string car(int c) { string r; if (c < 0x80) r += (char) c; else if (c < 0x800) { r += (char) (0xC0 | (c >> 6)); r += (char) (0x80 | (c & 0x3F)); } else { r += (char) (0xE0 | (c >> 12)); r += (char) (0x80 | ((c >> 6) & 0x3F)); r += (char) (0x80 | (c & 0x3F)); } return r; }");
                L();
            }
            if (Aides.Contains("majuscule"))
            {
                L("string majuscule(string s) { for (char& c : s) c = (char) toupper((unsigned char) c); return s; }");
                L();
            }
            if (Aides.Contains("minuscule"))
            {
                L("string minuscule(string s) { for (char& c : s) c = (char) tolower((unsigned char) c); return s; }");
                L();
            }
            if (Aides.Contains("lireChaine") || Aides.Contains("lireEntier") || Aides.Contains("lireReel") || Aides.Contains("lireBooleen"))
            {
                L("// Lecture ligne par ligne (évite les problèmes de cin >> suivi de getline)");
                L("string lireChaine() { string s; getline(cin, s); return s; }");
                if (Aides.Contains("lireEntier")) L("int lireEntier() { return stoi(lireChaine()); }");
                if (Aides.Contains("lireReel")) L("double lireReel() { string s = lireChaine(); for (char& c : s) if (c == ',') c = '.'; return stod(s); }");
                if (Aides.Contains("lireBooleen")) L("bool lireBooleen() { string s = lireChaine(); return s == \"vrai\" || s == \"Vrai\" || s == \"true\" || s == \"1\" || s == \"oui\"; }");
                L();
            }
        }

        // ── Spécificités C++ ─────────────────────────────────────────────────

        private string Aide(string nom)
        {
            Aides.Add(nom);
            if (nom is "arrondi") Aides.Add("cmath");
            if (nom is "somme_sure" or "difference_sure" or "produit_sur") { Aides.Add("entier_sur"); Aides.Add("stdexcept"); }
            return nom;
        }

        private string Cmath(string expr) { Aides.Add("cmath"); return expr; }

        protected override string Ecrire(List<Expression> morceaux)
        {
            if (morceaux.Count == 0) return "cout << endl;";
            var parties = morceaux.Select(m => EstChaine(m) || EstEntier(m) ? Par(Expr(m), P_ADD) : Texte(m));
            return $"cout << {string.Join(" << ", parties)} << endl;";
        }

        protected override IEnumerable<string> Lire(Expression c)
        {
            string f = c.Type.Genre switch { GenreType.Entier => "lireEntier", GenreType.Reel => "lireReel", GenreType.Booleen => "lireBooleen", _ => "lireChaine" };
            Aides.Add("lireChaine");
            yield return $"{E(c)} = {Aide(f)}();";
        }

        protected override string Texte(Expression e) =>
            EstChaine(e) ? E(e)
            : EstEntier(e) ? $"to_string({E(e)})"
            : $"{Aide("texte")}({E(e)})";

        protected override string Concatener(Expression g, Expression d)
        {
            // "a" + "b" n'est pas permis en C++ : le premier texte devient une string
            string gauche = g is Litteral l && l.Valeur is string s && (d is Litteral || !EstChaine(d)) ? $"string({ChaineC(s)})" : TexteOperande(g, P_ADD);
            return $"{gauche} + {TexteOperande(d, P_ADD + 1)}";
        }

        protected override string ComparerChaines(Expression g, Expression d, string op)
        {
            string gauche = g is Litteral l && l.Valeur is string s && d is Litteral ? $"string({ChaineC(s)})" : Par(Expr(g), P_ADD);
            return $"{gauche} {op} {Par(Expr(d), P_ADD)}";
        }

        protected override string CopieStructure(string expr) => expr;   // les structures C++ se copient d'elles-mêmes
        protected override string EnEntier(Expression reel) => $"(int) {Par(Expr(reel), P_ATOME)}";
        protected override string CalculVerifie(string op, Expression g, Expression d) =>
            $"{Aide(op == "*" ? "produit_sur" : op == "+" ? "somme_sure" : "difference_sure")}({E(g)}, {E(d)})";
        protected override string Puissance(Expression g, Expression d) => Cmath($"pow({E(g)}, {E(d)})");
        protected override string Reste(Expression g, Expression d) =>
            EstEntier(g) && EstEntier(d) ? base.Reste(g, d) : Cmath($"fmod({E(g)}, {E(d)})");
        protected override string CaractereDe(IndexExpr ix) => $"{Aide("caractere")}({E(ix.Objet)}, {E(ix.Indices[0])})";

        protected override IEnumerable<string> Pause()
        {
            yield return $"cout << \"{MessagePause}\" << endl;";
            yield return "{ string pause_; getline(cin, pause_); }";
        }

        /// <summary>Version 5 — listes (std::vector) et fichiers texte (fstream).</summary>
        private string ListeOuFichier(AppelExpr a, List<string> x)
        {
            string L0 = Par(Expr(a.Arguments[0]), P_ATOME);
            switch (a.Integree.Nom)
            {
                case "Ajouter": case "Empiler": case "Enfiler": return $"{L0}.push_back({ElementListe(a, 1)})";
                case "Inserer": return $"{L0}.insert({L0}.begin() + {Par(Expr(a.Arguments[1]), P_ADD + 1)}, {ElementListe(a, 2)})";
                case "Supprimer": return $"{L0}.erase({L0}.begin() + {Par(Expr(a.Arguments[1]), P_ADD + 1)})";
                case "Vider": return $"{L0}.clear()";
                case "Depiler": Aides.Add("depiler"); return $"depiler({x[0]})";
                case "Sommet": return $"{L0}.back()";
                case "Defiler": Aides.Add("defiler"); return $"defiler({x[0]})";
                case "Tete": return $"{L0}.front()";
                case "EstVide": return $"{L0}.empty()";
                case "IndiceDe": Aides.Add("indice_de"); return $"indice_de({x[0]}, {ElementListe(a, 1)})";
                case "LireFichier": Aides.Add("fichiers"); return $"lire_fichier({x[0]})";
                case "LignesFichier": Aides.Add("fichiers"); return $"lignes_fichier({x[0]})";
                case "EcrireFichier": Aides.Add("fichiers"); return $"ecrire_fichier({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)}, false)";
                case "AjouterFichier": Aides.Add("fichiers"); return $"ecrire_fichier({x[0]}, {Converti(a.Arguments[1], TypeAlgo.Chaine)}, true)";
                case "FichierExiste": Aides.Add("fichiers"); return $"ifstream({x[0]}).good()";
            }
            return $"{a.Integree.Nom}({string.Join(", ", x)})";
        }

        protected override R Integree(AppelExpr a)
        {
            var x = a.Arguments.Select(E).ToList();
            if (a.Integree.SurListe || a.Integree.SurFichier) return new R(ListeOuFichier(a, x), P_ATOME);
            if (Bibliotheque.Fonctions.Contains(a.Integree.Nom)) { Aides.Add("cmath"); Aides.Add("algorithm"); Aides.Add("cstdlib"); return new R(Bibliotheque.Appel(Bibliotheque.Langue.Cpp, a, x, Biblio), P_ATOME); }
            // Un texte écrit en dur devient une string pour pouvoir appeler ses méthodes
            string P(int k) => a.Arguments[k] is Litteral lt && lt.Valeur is string st ? $"string({ChaineC(st)})" : Par(Expr(a.Arguments[k]), P_ATOME);
            bool entiers = a.Arguments.All(EstEntier);
            string r = a.Integree.Nom switch
            {
                "Racine" => Cmath($"sqrt({x[0]})"),
                "Absolu" => Cmath($"abs({x[0]})"),
                "Puissance" => Cmath($"pow({x[0]}, {x[1]})"),
                "Maximum" => entiers ? Imbriquer("max", x) : Cmath(Imbriquer("fmax", x)),
                "Minimum" => entiers ? Imbriquer("min", x) : Cmath(Imbriquer("fmin", x)),
                "Arrondi" => x.Count == 1 ? Cmath($"(int) round({x[0]})") : $"{Aide("arrondi")}({x[0]}, {x[1]})",
                "Ent" => Cmath($"(int) floor({x[0]})"),
                "Cos" => Cmath($"cos({x[0]})"),
                "Sin" => Cmath($"sin({x[0]})"),
                "Tan" => Cmath($"tan({x[0]})"),
                "Logarithme" => Cmath($"log({x[0]})"),
                "Log10" => Cmath($"log10({x[0]})"),
                "Exponentielle" => Cmath($"exp({x[0]})"),
                "Modulo" => entiers ? $"{P(0)} % {P(1)}" : Cmath($"fmod({x[0]}, {x[1]})"),
                "Alea" => Hasard(x.Count == 0 ? "rand() / (RAND_MAX + 1.0)" : $"rand() % {Par(Expr(a.Arguments[0]), P_MUL + 1)}"),
                "AleaEntre" => Hasard($"{Par(Expr(a.Arguments[0]), P_ADD)} + rand() % ({x[1]} - {Par(Expr(a.Arguments[0]), P_ADD + 1)} + 1)"),
                "Longueur" => a.Arguments[0].Type.EstTableau ? $"(int) {Par(Expr(a.Arguments[0]), P_ATOME)}.size()" : $"{Aide("longueur")}({x[0]})",
                "Majuscule" => $"{Aide("majuscule")}({x[0]})",
                "Minuscule" => $"{Aide("minuscule")}({x[0]})",
                "SousChaine" => $"{Aide("sous_chaine")}({x[0]}, {x[1]}, {x[2]})",
                "EnEntier" => EstChaine(a.Arguments[0]) ? $"stoi({x[0]})" : EstEntier(a.Arguments[0]) ? P(0) : $"(int) {P(0)}",
                "EnReel" => EstChaine(a.Arguments[0]) ? $"{Aide("en_reel")}({x[0]})" : $"(double) {P(0)}",
                "EnChaine" => Texte(a.Arguments[0]),
                "Plafond" => Cmath($"(int) ceil({x[0]})"),
                "Acos" => Cmath($"acos({x[0]})"),
                "Asin" => Cmath($"asin({x[0]})"),
                "Atan" => Cmath($"atan({x[0]})"),
                "Signe" => $"((({x[0]}) > 0) - (({x[0]}) < 0))",
                "EstPair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 == 0",
                "EstImpair" => $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 != 0",
                "Pi" => "3.141592653589793",
                "Position" => $"{Aide("position")}({x[0]}, {x[1]})",
                "Contient" => $"{P(0)}.find({x[1]}) != string::npos",
                "Remplacer" => $"{Aide("remplacer")}({x[0]}, {x[1]}, {x[2]})",
                "Inverser" => $"{Aide("inverser")}({x[0]})",
                "SansEspaces" => $"{Aide("sans_espaces")}({x[0]})",
                "CodeCar" => $"{Aide("code_car")}({x[0]})",
                "Car" => $"{Aide("car")}({x[0]})",
                _ => $"{a.Integree.Nom}({string.Join(", ", x)})"
            };
            int prio = a.Integree.Nom is "Modulo" && entiers ? P_MUL : a.Integree.Nom is "AleaEntre" ? P_ADD
                     : a.Integree.Nom is "EstPair" or "EstImpair" or "Contient" ? P_CMP
                     : a.Integree.Nom is "Alea" ? P_MUL : r.StartsWith("(int)") || r.StartsWith("(double)") ? P_UNAIRE : P_ATOME;
            return new R(r, prio);
        }

        private string Hasard(string expr) { Aides.Add("hasard"); return expr; }
    }
}
