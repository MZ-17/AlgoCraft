using System.Collections.Generic;
using System.Linq;
using System.Text;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Generation
{
    /// <summary>
    /// Traduction vers C (C99). Les textes sont des tableaux de TAILLE_CHAINE caractères ; les opérations
    /// sur les textes (copie, concaténation, conversion) passent par de petites fonctions d'aide incluses
    /// dans le programme. Les tableaux dont la taille dépend d'une variable sont alloués avec calloc.
    /// Compilation : gcc programme.c -o programme -lm
    /// </summary>
    public sealed class GenerateurC : GenerateurAccolades
    {
        public override string Langage => "C";
        public override string Extension => ".c";

        private static readonly HashSet<string> _reserves = new HashSet<string>
        {
            "auto", "break", "case", "char", "const", "continue", "default", "do", "double", "else", "enum", "extern",
            "float", "for", "goto", "if", "inline", "int", "long", "register", "restrict", "return", "short", "signed",
            "sizeof", "static", "struct", "switch", "typedef", "union", "unsigned", "void", "volatile", "while", "bool",
            "true", "false", "main", "printf", "scanf", "puts", "gets", "fgets", "stdin", "stdout", "exit", "abs", "fabs",
            "pow", "sqrt", "floor", "round", "cos", "sin", "tan", "log", "log10", "exp", "fmod", "fmax", "fmin", "rand",
            "srand", "time", "strlen", "strcmp", "strcpy", "atoi", "atof", "calloc", "malloc", "free", "index", "y0", "y1",
            "j0", "j1", "max", "min", "NULL", "TAILLE_CHAINE", "remove", "rename", "signal", "div", "ldiv", "time_t", "errno"
        };
        protected override ISet<string> MotsReserves => _reserves;
        protected override ISet<string> NomsAides => new HashSet<string>
        {
            "copier", "concat", "tampon", "garder", "texte_entier", "texte_reel", "texte_booleen", "caractere", "majuscule",
            "minuscule", "sous_chaine", "max_entier", "min_entier", "arrondi", "lire_ligne", "lire_entier", "lire_reel",
            "lire_chaine", "lire_booleen", "en_reel", "longueur", "octet",
            "position", "remplacer", "inverser", "sans_espaces", "code_car", "car",
            "entier_sur", "somme_sure", "difference_sure", "produit_sur"
        };

        private readonly HashSet<Symbole> _parametresChaineModifies = new HashSet<Symbole>();

        // ── Types ────────────────────────────────────────────────────────────

        private string TypeScalaire(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "int",
            GenreType.Reel => "double",
            GenreType.Booleen => "bool",
            GenreType.Structure => Nom(t.Structure),
            GenreType.Chaine => "char",
            _ => "void"
        };

        /// <summary>Déclaration complète « type nom… » (les tableaux et les textes ont des crochets après le nom).</summary>
        private string Decl(TypeAlgo t, string nom)
        {
            if (t.Genre == GenreType.Chaine) { Aides.Add("chaine"); return $"char {nom}[TAILLE_CHAINE]"; }
            if (!t.EstTableau) return $"{TypeScalaire(t)} {nom}";
            string suffixeChaine = t.Element.Genre == GenreType.Chaine ? "[TAILLE_CHAINE]" : "";
            if (t.Element.Genre == GenreType.Chaine) Aides.Add("chaine");
            return $"{TypeScalaire(t.Element)} {nom}{string.Concat(t.Dimensions.Select(d => $"[{E(d)}]"))}{suffixeChaine}";
        }

        /// <summary>Tableau de taille variable : pointeur vers des cases rangées à plat.</summary>
        private string DeclPointeur(TypeAlgo t, string nom)
        {
            if (t.Element.Genre == GenreType.Chaine) { Aides.Add("chaine"); return $"char (*{nom})[TAILLE_CHAINE]"; }
            return $"{TypeScalaire(t.Element)} *{nom}";
        }

        private string ZeroAgrege(int niveaux) => new string('{', niveaux) + "0" + new string('}', niveaux);

        // ── Programme ────────────────────────────────────────────────────────

        protected override void GenererProgramme()
        {
            _parametresChaineModifies.Clear();
            _tableauxCopies.Clear();
            _tableauxPartages.Clear();
            foreach (var r in Prog.Routines)
                for (int k = 0; k < r.Parametres.Count; k++)
                {
                    var p = r.Parametres[k];
                    if (p.Type.Genre == GenreType.Chaine && !p.ParReference && Modifie(r.Corps, p.Symbole)) _parametresChaineModifies.Add(p.Symbole);
                    if (TableauACopier(r, k))
                    {
                        // Toutes les tailles doivent être connues pour réserver la copie ; sinon le tableau reste partagé (signalé)
                        var tailles = DimensionsCompletes(r, k);
                        if (tailles != null) _tableauxCopies[p.Symbole] = tailles;
                        else _tableauxPartages.Add(p.Symbole);
                    }
                }

            string contenu = Capturer(GenererCorpsProgramme);
            string aides = Capturer(GenererAides);

            L("/* " + EnTete);
            if (Aides.Contains("math")) L("   Compilation : gcc programme.c -o programme -lm */");
            else L("   Compilation : gcc programme.c -o programme */");
            L("#include <stdio.h>");
            L("#include <stdbool.h>");
            if (Aides.Contains("chaine") || Aides.Contains("string.h")) L("#include <string.h>");
            if (Aides.Contains("stdlib")) L("#include <stdlib.h>");
            if (Aides.Contains("math")) L("#include <math.h>");
            if (Aides.Contains("ctype")) L("#include <ctype.h>");
            if (Aides.Contains("hasard")) L("#include <time.h>");
            L();
            if (Aides.Contains("chaine")) { L("#define TAILLE_CHAINE 256   /* longueur maximale d'un texte */"); L(); }
            Brut(aides);
            Brut(contenu);
        }

        private void GenererCorpsProgramme()
        {
            foreach (var s in Prog.Structures)
            {
                L("typedef struct {");
                Indenter(() => { for (int k = 0; k < s.Champs.Count; k++) L(Decl(s.Champs[k].Type, NomChamp(s, k)) + ";"); });
                L($"}} {Nom(s)};");
                L();
            }
            foreach (var c in Prog.Constantes)
            {
                var t = c.Symbole.Type;
                if (t.Genre == GenreType.Entier || t.Genre == GenreType.Booleen) L($"#define {Nom(c.Symbole)} {E(c.Valeur)}");
                else if (t.Genre == GenreType.Chaine) L($"const char *{Nom(c.Symbole)} = {E(c.Valeur)};");
                else L($"const double {Nom(c.Symbole)} = {E(c.Valeur)};");
            }
            if (Prog.Constantes.Count > 0) L();
            foreach (var s in Prog.Globales) L(Declarer(s, true));
            if (Prog.Globales.Count > 0) L();

            if (Prog.Routines.Count > 0)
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
                    foreach (var p in r.Parametres.Where(p => _parametresChaineModifies.Contains(p.Symbole)))
                        L($"char {Nom(p.Symbole)}[TAILLE_CHAINE]; {Aide("copier")}({Nom(p.Symbole)}, {Nom(p.Symbole)}_param);");
                    foreach (var p in r.Parametres.Where(p => _tableauxCopies.ContainsKey(p.Symbole)))
                    {
                        // Passage par valeur : copie locale du tableau (les modifications ne touchent pas l'appelant)
                        Aides.Add("string.h");
                        string n = Nom(p.Symbole);
                        string suffixe = p.Type.Element.Genre == GenreType.Chaine ? "[TAILLE_CHAINE]" : "";
                        L($"{TypeScalaire(p.Type.Element)} {n}{string.Concat(_tableauxCopies[p.Symbole].Select(d => $"[{d}]"))}{suffixe};   /* copie : passage par valeur */");
                        L($"memcpy({n}, {n}_param, sizeof {n});");
                    }
                    foreach (var p in r.Parametres.Where(p => _tableauxPartages.Contains(p.Symbole)))
                        L($"/* Attention : en C, « {Nom(p.Symbole)} » (taille inconnue ici) est partagé avec l'appelant ; écrivez « E/S {p.Nom} » ou donnez sa taille dans le paramètre. */");
                    var locales = r.Symboles.Where(s => s.Genre == GenreSymbole.Locale).ToList();
                    foreach (var s in locales) L(Declarer(s, false));
                    Corps(r.Corps, locales);
                    if (r.EstFonction && !AnalyseurSemantique.TerminePartout(r.Corps))
                        L($"return {(r.TypeRetour.Genre == GenreType.Chaine ? "\"\"" : r.TypeRetour.EstStructure ? $"({Nom(r.TypeRetour.Structure)}) {{0}}" : "0")};   /* n'arrive pas si chaque chemin se termine par Retourne */");
                });
                L("}");
                L();
                RoutineCourante = null;
            }

            L("int main(void) {");
            Indenter(() =>
            {
                if (Aides.Contains("hasard")) L("srand((unsigned) time(NULL));");
                Corps(Prog.Corps, Prog.Globales);
                L("return 0;");
            });
            L("}");
        }

        private string Signature(Routine r)
        {
            string retour = !r.EstFonction ? "void" : r.TypeRetour.Genre == GenreType.Chaine ? "const char *" : TypeScalaire(r.TypeRetour) + " ";
            var ps = r.Parametres.Select((p, k) => Parametre(r, k)).ToList();
            return $"{retour.TrimEnd()}{(retour.EndsWith("*") ? "" : " ")}{Nom(r)}({(ps.Count == 0 ? "void" : string.Join(", ", ps))})";
        }

        private string Parametre(Routine r, int k)
        {
            var p = r.Parametres[k];
            string nom = Nom(p.Symbole);
            var t = p.Type;
            if (t.Genre == GenreType.Chaine)
                return p.ParReference ? $"char *{nom}" : _parametresChaineModifies.Contains(p.Symbole) ? $"const char *{nom}_param" : $"const char *{nom}";
            if (!t.EstTableau) return p.ParReference ? $"{TypeScalaire(t)} *{nom}" : $"{TypeScalaire(t)} {nom}";
            // Tableau : la première dimension peut rester vide, les suivantes doivent être connues
            var interieures = DimensionsInterieures(r, k);
            string suffixeChaine = t.Element.Genre == GenreType.Chaine ? "[TAILLE_CHAINE]" : "";
            // Passage par valeur d'un tableau modifié : on reçoit l'original sous un autre nom, la routine travaille sur une copie
            if (_tableauxCopies.ContainsKey(p.Symbole)) nom += "_param";
            if (interieures == null)
                return $"{TypeScalaire(t.Element)} {nom}[]{string.Concat(Enumerable.Repeat("[/* taille ? */]", t.NbDimensions - 1))}{suffixeChaine}";
            return $"{TypeScalaire(t.Element)} {nom}[]{string.Concat(interieures.Select(d => $"[{d}]"))}{suffixeChaine}";
        }

        private readonly Dictionary<Symbole, List<string>> _tableauxCopies = new Dictionary<Symbole, List<string>>();
        private readonly HashSet<Symbole> _tableauxPartages = new HashSet<Symbole>();

        /// <summary>Toutes les tailles d'un paramètre tableau (écrites dans le paramètre, ou identiques et constantes sur tous les appels).</summary>
        private List<string> DimensionsCompletes(Routine r, int k)
        {
            var t = r.Parametres[k].Type;
            if (t.TaillesConstantes) return t.Dimensions.Select(E).ToList();
            List<string> trouve = null;
            foreach (var appel in Appels(Prog.Corps).Concat(Prog.Routines.SelectMany(x => Appels(x.Corps))))
            {
                if (appel.Routine != r || appel.Arguments.Count <= k) continue;
                var ta = appel.Arguments[k].Type;
                if (!ta.EstTableau || !ta.TaillesConstantes || ta.Dimensions.Count != t.NbDimensions) return null;
                var tailles = ta.Dimensions.Select(E).ToList();
                if (trouve == null) trouve = tailles;
                else if (!trouve.SequenceEqual(tailles)) return null;
            }
            return trouve;
        }

        /// <summary>Tailles des dimensions 2, 3… d'un paramètre tableau : écrites dans le paramètre, sinon prises sur un appel.</summary>
        private List<string> DimensionsInterieures(Routine r, int k)
        {
            var t = r.Parametres[k].Type;
            if (t.NbDimensions == 1) return new List<string>();
            if (t.Dimensions.Count == t.NbDimensions) return t.Dimensions.Skip(1).Select(E).ToList();
            foreach (var appel in Appels(Prog.Corps).Concat(Prog.Routines.SelectMany(x => Appels(x.Corps))))
            {
                if (appel.Routine != r || appel.Arguments.Count <= k) continue;
                var ta = appel.Arguments[k].Type;
                if (ta.EstTableau && ta.TaillesConstantes) return ta.Dimensions.Skip(1).Select(E).ToList();
            }
            return null;
        }

        private static IEnumerable<AppelExpr> Appels(Noeud n)
        {
            if (n == null) yield break;
            if (n is AppelExpr a) yield return a;
            foreach (var e in Enfants(n)) foreach (var x in Appels(e)) yield return x;
        }

        protected override string Declarer(Symbole s, bool global)
        {
            var t = s.Type;
            string nom = Nom(s);
            if (ValeurDeclaree(s) is Expression v) return $"{Decl(t, nom)} = {(v is TableauExpr tv ? Accolades(tv, t) : Converti(v, t))};";
            if (t.EstTableau)
            {
                if (TailleVariable(s))
                {
                    var lignes = new List<string> { $"{DeclPointeur(t, nom)} = NULL;" };
                    // Plusieurs dimensions variables : on garde les tailles pour calculer la position des cases
                    for (int d = 1; d < t.NbDimensions; d++) lignes.Add($"int {nom}_taille{d} = 0;");
                    Aides.Add("stdlib");
                    return string.Join(" ", lignes);
                }
                if (global) return Decl(t, nom) + ";";
                int niveaux = t.NbDimensions + (t.Element.Genre == GenreType.Chaine || t.Element.EstStructure ? 1 : 0);
                return $"{Decl(t, nom)} = {ZeroAgrege(niveaux)};";
            }
            if (global && !t.EstStructure && t.Genre != GenreType.Chaine) return $"{Decl(t, nom)} = {Defaut(t)};";
            if (global) return Decl(t, nom) + ";";
            return t.EstStructure ? $"{Decl(t, nom)} = {{0}};" : $"{Decl(t, nom)} = {Defaut(t)};";
        }

        private static string Defaut(TypeAlgo t) => t.Genre switch
        {
            GenreType.Entier => "0",
            GenreType.Reel => "0.0",
            GenreType.Booleen => "false",
            GenreType.Chaine => "\"\"",
            _ => "{0}"
        };

        protected override IEnumerable<string> CreerTableau(Symbole s)
        {
            var t = s.Type;
            string nom = Nom(s);
            for (int d = 1; d < t.NbDimensions; d++) yield return $"{nom}_taille{d} = {E(t.Dimensions[d])};";
            string total = string.Join(" * ", t.Dimensions.Select(d => Par(Expr(d), P_MUL + 1)));
            Aides.Add("stdlib");
            yield return $"{nom} = calloc({total}, sizeof *{nom});";
        }

        // ── Aides ────────────────────────────────────────────────────────────

        public override string NonPrisEnCharge(Programme p) =>
            UtiliseListes(p)
                ? (AlgoCraft.Core.Diagnostics.Diagnostic.Anglais
                    ? "Lists (stacks, queues) cannot be translated to C: C has no array whose size changes. Choose another language, or use a fixed-size array."
                    : "Les listes (piles, files) ne se traduisent pas en C : le C n'a pas de tableau dont la taille change. Choisissez un autre langage, ou utilisez un tableau de taille fixe.")
                : null;

        private string Aide(string nom)
        {
            Aides.Add(nom);
            switch (nom)
            {
                case "copier": case "texte_entier": case "texte_reel": case "texte_booleen": case "concat": case "garder":
                case "caractere": case "sous_chaine": case "majuscule": case "minuscule":
                case "remplacer": case "inverser": case "sans_espaces": case "car":
                    Aides.Add("chaine"); Aides.Add("tampon"); break;
                case "longueur": case "position": case "code_car": Aides.Add("chaine"); break;
                case "lire_fichier": Aides.Add("chaine"); Aides.Add("tampon"); Aides.Add("stdlib"); break;
                case "ecrire_fichier": Aides.Add("stdlib"); break;
                case "lire_entier": case "lire_reel": case "lire_booleen": case "lire_chaine":
                    Aides.Add("chaine"); Aides.Add("lire_ligne"); break;
            }
            if (nom is "majuscule" or "minuscule") Aides.Add("ctype");
            if (nom is "caractere" or "sous_chaine") Aides.Add("octet");
            if (nom is "lire_entier" or "lire_reel" or "en_reel") Aides.Add("stdlib");
            if (nom is "arrondi") Aides.Add("math");
            if (nom is "somme_sure" or "difference_sure" or "produit_sur") { Aides.Add("entier_sur"); Aides.Add("stdlib"); }
            return nom;
        }

        private void GenererAides()
        {
            void F(string nom, params string[] lignes)
            {
                if (!Aides.Contains(nom)) return;
                foreach (var l in lignes) L(l);
                L();
            }
            if (Aides.Contains("tampon"))
            {
                L("/* Textes temporaires (résultats de concaténations et de conversions) */");
                L("static char *tampon(void) {");
                Indenter(() => { L("static char t[16][4 * TAILLE_CHAINE];"); L("static int k = 0;"); L("k = (k + 1) % 16;"); L("return t[k];"); });
                L("}");
                L();
            }
            F("copier", "/* Copie d'un texte dans une variable (tronqué si trop long) */",
                "static void copier(char *dest, const char *src) { snprintf(dest, TAILLE_CHAINE, \"%s\", src); }");
            F("garder", "static const char *garder(const char *s) { char *t = tampon(); snprintf(t, 4 * TAILLE_CHAINE, \"%s\", s); return t; }");
            F("concat", "static const char *concat(const char *a, const char *b) { char *t = tampon(); snprintf(t, 4 * TAILLE_CHAINE, \"%s%s\", a, b); return t; }");
            F("texte_entier", "static const char *texte_entier(int n) { char *t = tampon(); snprintf(t, 32, \"%d\", n); return t; }");
            if (Aides.Contains("texte_reel"))
            {
                L("/* Affichage comme AlgoCraft : au plus 10 décimales, sans zéros inutiles */");
                L("static const char *texte_reel(double x) {");
                Indenter(() =>
                {
                    L("char *t = tampon();");
                    L("snprintf(t, 4 * TAILLE_CHAINE, \"%.10f\", x);");
                    L("char *fin = t + strlen(t) - 1;");
                    L("while (fin > t && *fin == '0') *fin-- = '\\0';");
                    L("if (*fin == '.') *fin = '\\0';");
                    L("if (strcmp(t, \"-0\") == 0) strcpy(t, \"0\");");
                    L("return t;");
                });
                L("}");
                L();
            }
            F("texte_booleen", "static const char *texte_booleen(bool b) { return b ? \"Vrai\" : \"Faux\"; }");
            if (Aides.Contains("octet"))
            {
                L("/* Les textes sont en UTF-8 : un caractère accentué occupe plusieurs octets.");
                L("   Ces fonctions comptent les caractères, comme l'algorithme. */");
                L("static int octet(const char *s, int i) { int k = 0; while (s[k] && i > 0) { k++; while (((unsigned char) s[k] & 0xC0) == 0x80) k++; i--; } return k; }");
                L();
            }
            F("lire_fichier", "static const char *lire_fichier(const char *nom) { char *t = tampon(); FILE *f = fopen(nom, \"r\"); size_t n; char *w = t, *r; if (!f) { fprintf(stderr, \"Impossible de lire %s\\n\", nom); exit(1); } n = fread(t, 1, TAILLE_CHAINE - 1, f); t[n] = '\\0'; fclose(f); for (r = t; *r; r++) if (*r != '\\r') *w++ = *r; *w = '\\0'; return t; }");
            F("ecrire_fichier", "static void ecrire_fichier(const char *nom, const char *texte, bool ajouter) { FILE *f = fopen(nom, ajouter ? \"a\" : \"w\"); if (!f) { fprintf(stderr, \"Impossible d'écrire %s\\n\", nom); exit(1); } fputs(texte, f); if (ajouter) fputc('\\n', f); fclose(f); }");
            F("fichier_existe", "static bool fichier_existe(const char *nom) { FILE *f = fopen(nom, \"r\"); if (f) { fclose(f); return true; } return false; }");
            F("longueur", "static int longueur(const char *s) { int n = 0; for (; *s; s++) if (((unsigned char) *s & 0xC0) != 0x80) n++; return n; }");
            F("caractere", "static const char *caractere(const char *s, int i) { char *t = tampon(); int d = octet(s, i); snprintf(t, octet(s, i + 1) - d + 1, \"%s\", s + d); return t; }");
            F("sous_chaine", "static const char *sous_chaine(const char *s, int debut, int n) { char *t = tampon(); int d = octet(s, debut); snprintf(t, octet(s, debut + n) - d + 1, \"%s\", s + d); return t; }");
            F("majuscule", "static const char *majuscule(const char *s) { char *t = tampon(); int i = 0; for (; s[i]; i++) t[i] = (char) toupper((unsigned char) s[i]); t[i] = '\\0'; return t; }");
            F("minuscule", "static const char *minuscule(const char *s) { char *t = tampon(); int i = 0; for (; s[i]; i++) t[i] = (char) tolower((unsigned char) s[i]); t[i] = '\\0'; return t; }");
            F("position", "/* Position du motif en nombre de caractères (UTF-8), ou -1 s'il est absent */",
                "static int position(const char *s, const char *motif) { const char *p = strstr(s, motif); if (p == NULL) return -1; int n = 0; for (const char *c = s; c < p; c++) if (((unsigned char) *c & 0xC0) != 0x80) n++; return n; }");
            F("remplacer", "static const char *remplacer(const char *s, const char *ancien, const char *nouveau) { char *t = tampon(); int n = 0, la = (int) strlen(ancien), ln = (int) strlen(nouveau), max = 4 * TAILLE_CHAINE - 1; while (*s && n < max) { if (la > 0 && strncmp(s, ancien, la) == 0) { for (int k = 0; k < ln && n < max; k++) t[n++] = nouveau[k]; s += la; } else t[n++] = *s++; } t[n] = '\\0'; return t; }");
            F("inverser", "/* Texte à l'envers, caractère par caractère (un caractère accentué occupe plusieurs octets) */",
                "static const char *inverser(const char *s) { char *t = tampon(); int k = 0, i = (int) strlen(s); while (i > 0) { int d = i - 1; while (d > 0 && ((unsigned char) s[d] & 0xC0) == 0x80) d--; for (int j = d; j < i; j++) t[k++] = s[j]; i = d; } t[k] = '\\0'; return t; }");
            F("sans_espaces", "static const char *sans_espaces(const char *s) { char *t = tampon(); while (*s == ' ' || *s == '\\t' || *s == '\\r' || *s == '\\n') s++; int n = (int) strlen(s); while (n > 0 && (s[n - 1] == ' ' || s[n - 1] == '\\t' || s[n - 1] == '\\r' || s[n - 1] == '\\n')) n--; snprintf(t, n + 1, \"%s\", s); return t; }");
            F("code_car", "/* Code Unicode du premier caractère (décodage UTF-8) */",
                "static int code_car(const char *s) { unsigned char c = (unsigned char) s[0]; if (c < 0x80) return c; int n = c >= 0xF0 ? 3 : c >= 0xE0 ? 2 : 1; int v = c & (0x3F >> n); for (int k = 1; k <= n && s[k]; k++) v = (v << 6) | ((unsigned char) s[k] & 0x3F); return v; }");
            F("car", "/* Caractère de code c (encodage UTF-8) */",
                "static const char *car(int c) { char *t = tampon(); int k = 0; if (c < 0x80) t[k++] = (char) c; else if (c < 0x800) { t[k++] = (char) (0xC0 | (c >> 6)); t[k++] = (char) (0x80 | (c & 0x3F)); } else { t[k++] = (char) (0xE0 | (c >> 12)); t[k++] = (char) (0x80 | ((c >> 6) & 0x3F)); t[k++] = (char) (0x80 | (c & 0x3F)); } t[k] = '\\0'; return t; }");
            F("entier_sur", "/* Calculs vérifiés : un résultat trop grand pour un int arrête le programme (sinon il serait faux) */",
                "static int entier_sur(long long r) { if (r > 2147483647LL || r < -2147483647LL - 1) { fflush(stdout); fprintf(stderr, \"Dépassement de capacité : %lld ne tient pas dans un entier\\n\", r); exit(1); } return (int) r; }");
            F("somme_sure", "static int somme_sure(int a, int b) { return entier_sur((long long) a + b); }");
            F("difference_sure", "static int difference_sure(int a, int b) { return entier_sur((long long) a - b); }");
            F("produit_sur", "static int produit_sur(int a, int b) { return entier_sur((long long) a * b); }");
            F("max_entier", "static int max_entier(int a, int b) { return a > b ? a : b; }");
            F("min_entier", "static int min_entier(int a, int b) { return a < b ? a : b; }");
            F("arrondi", "static double arrondi(double x, int decimales) { double f = pow(10, decimales); return round(x * f) / f; }");
            F("en_reel", "static double en_reel(const char *s) { char t[64]; snprintf(t, sizeof t, \"%s\", s); for (char *c = t; *c; c++) if (*c == ',') *c = '.'; return atof(t); }");
            if (Aides.Contains("lire_ligne"))
            {
                L("/* Lecture d'une ligne au clavier, sans le retour à la ligne final */");
                L("static void lire_ligne(char *s) {");
                Indenter(() => { L("if (fgets(s, TAILLE_CHAINE, stdin) == NULL) s[0] = '\\0';"); L("s[strcspn(s, \"\\r\\n\")] = '\\0';"); });
                L("}");
                L();
            }
            F("lire_entier", "static int lire_entier(void) { char s[TAILLE_CHAINE]; lire_ligne(s); return atoi(s); }");
            F("lire_reel", "static double lire_reel(void) { char s[TAILLE_CHAINE]; lire_ligne(s); for (char *c = s; *c; c++) if (*c == ',') *c = '.'; return atof(s); }");
            F("lire_chaine", "static void lire_chaine(char *s) { lire_ligne(s); }");
            F("lire_booleen", "static bool lire_booleen(void) { char s[TAILLE_CHAINE]; lire_ligne(s); return strcmp(s, \"vrai\") == 0 || strcmp(s, \"Vrai\") == 0 || strcmp(s, \"true\") == 0 || strcmp(s, \"1\") == 0; }");
            EcrireBibliotheque(Bibliotheque.Langue.C);
        }

        // ── Instructions propres au C ────────────────────────────────────────

        protected override string Affecter(Expression cible, Expression valeur)
        {
            if (cible.Type.Genre == GenreType.Chaine) return $"{Aide("copier")}({E(cible)}, {Converti(valeur, cible.Type)});";
            return base.Affecter(cible, valeur);
        }

        protected override string NouveauTableau(TableauExpr t, TypeAlgo type) => Accolades(t, type);

        protected override void Instruction(Instruction i)
        {
            if (i is Affectation a && a.Valeur is TableauExpr valeurs)
            {
                // En C, les accolades ne servent que dans la déclaration : on remplit les cases une par une
                foreach (var (indices, valeur) in valeurs.Cases())
                {
                    var ix = new IndexExpr { Objet = a.Cible, Type = a.Cible.Type.Element, Position = a.Position };
                    ix.Indices.AddRange(indices.Select(n => new Litteral { Valeur = n, Texte = n.ToString(), Type = TypeAlgo.Entier }));
                    L(Affecter(ix, valeur));
                }
                return;
            }
            if (i is Retour r && r.Valeur != null && RoutineCourante?.TypeRetour?.Genre == GenreType.Chaine)
            {
                L($"return {Aide("garder")}({Converti(r.Valeur, RoutineCourante.TypeRetour)});");
                return;
            }
            base.Instruction(i);
        }

        protected override string Ecrire(List<Expression> morceaux)
        {
            var format = new StringBuilder();
            var args = new List<string>();
            foreach (var m in morceaux)
            {
                if (m is Litteral l && l.Valeur is string s) { format.Append(EchapperFormat(s)); continue; }
                switch (m.Type.Genre)
                {
                    case GenreType.Entier: format.Append("%d"); args.Add(E(m)); break;
                    case GenreType.Chaine: format.Append("%s"); args.Add(E(m)); break;
                    case GenreType.Reel: format.Append("%s"); args.Add($"{Aide("texte_reel")}({E(m)})"); break;
                    case GenreType.Booleen: format.Append("%s"); args.Add($"{Par(Expr(m), P_OU + 1)} ? \"Vrai\" : \"Faux\""); break;
                }
            }
            string f = ChaineC(format.ToString()).TrimEnd('"') + "\\n\"";
            return args.Count == 0 ? $"printf({f});" : $"printf({f}, {string.Join(", ", args)});";
        }

        private static string EchapperFormat(string s) => s.Replace("%", "%%");

        protected override IEnumerable<string> Lire(Expression c)
        {
            switch (c.Type.Genre)
            {
                case GenreType.Entier: yield return $"{E(c)} = {Aide("lire_entier")}();"; break;
                case GenreType.Reel: yield return $"{E(c)} = {Aide("lire_reel")}();"; break;
                case GenreType.Booleen: yield return $"{E(c)} = {Aide("lire_booleen")}();"; break;
                default: yield return $"{Aide("lire_chaine")}({E(c)});"; break;
            }
        }

        // ── Expressions propres au C ─────────────────────────────────────────

        protected override string Texte(Expression e) => e.Type.Genre switch
        {
            GenreType.Chaine => E(e),
            GenreType.Entier => $"{Aide("texte_entier")}({E(e)})",
            GenreType.Reel => $"{Aide("texte_reel")}({E(e)})",
            _ => $"{Aide("texte_booleen")}({E(e)})"
        };

        protected override string Concatener(Expression g, Expression d) => $"{Aide("concat")}({Texte(g)}, {Texte(d)})";

        protected override string ComparerChaines(Expression g, Expression d, string op)
        {
            Aides.Add("string.h");
            return $"strcmp({E(g)}, {E(d)}) {op} 0";
        }

        protected override string Index(IndexExpr ix)
        {
            if (ix.Objet.Type.Genre == GenreType.Chaine) return CaractereDe(ix);
            var racine = ix.Objet as VariableExpr;
            var s = racine?.Symbole;
            if (s != null && TailleVariable(s) && s.Type.NbDimensions > 1 && s.Genre != GenreSymbole.Parametre)
            {
                // Tableau de taille variable rangé à plat : t[(i * taille1 + j) * taille2 + k]
                string pos = E(ix.Indices[0]);
                for (int d = 1; d < ix.Indices.Count; d++) pos = $"({pos}) * {Nom(s)}_taille{d} + {Par(Expr(ix.Indices[d]), P_ADD + 1)}";
                return $"{Nom(s)}[{pos}]";
            }
            return base.Index(ix);
        }

        /// <summary>Paramètre modifié par la procédure : on passe l'adresse de la variable (sauf pour un texte, déjà une adresse).</summary>
        protected override string ArgumentReference(Expression arg) => EstChaine(arg) ? E(arg) : "&" + Par(Expr(arg), P_ATOME);

        protected override R Expr(Expression e)
        {
            // Dans la procédure, un paramètre passé par adresse s'utilise avec * (et p->champ pour une structure)
            if (e is VariableExpr v && EstParametreReference(v.Symbole) && !EstChaine(v))
                return new R($"*{Nom(v.Symbole)}", P_UNAIRE);
            if (e is ChampExpr c && c.Objet is VariableExpr vo && EstParametreReference(vo.Symbole))
                return new R($"{Nom(vo.Symbole)}->{NomChamp(c.Objet.Type.Structure, c.IndexChamp)}", P_ATOME);
            return base.Expr(e);
        }

        protected override string CopieStructure(string expr) => expr;   // l'affectation copie la structure
        protected override string EnEntier(Expression reel) => $"(int) {Par(Expr(reel), P_ATOME)}";
        protected override string CalculVerifie(string op, Expression g, Expression d) =>
            $"{Aide(op == "*" ? "produit_sur" : op == "+" ? "somme_sure" : "difference_sure")}({E(g)}, {E(d)})";
        protected override string Puissance(Expression g, Expression d) { Aides.Add("math"); return $"pow({E(g)}, {E(d)})"; }
        protected override string Reste(Expression g, Expression d)
        {
            if (EstEntier(g) && EstEntier(d)) return base.Reste(g, d);
            Aides.Add("math");
            return $"fmod({E(g)}, {E(d)})";
        }
        protected override string CaractereDe(IndexExpr ix) => $"{Aide("caractere")}({E(ix.Objet)}, {E(ix.Indices[0])})";

        protected override IEnumerable<string> Pause()
        {
            Aides.Add("chaine"); Aides.Add("lire_ligne");
            yield return $"printf(\"%s\\n\", \"{MessagePause}\");";
            yield return "{ char pause_[TAILLE_CHAINE]; lire_ligne(pause_); }";
        }

        protected override R Integree(AppelExpr a)
        {
            var x = a.Arguments.Select(E).ToList();
            if (Bibliotheque.Fonctions.Contains(a.Integree.Nom)) { Aides.Add("math"); Aides.Add("stdlib"); return new R(Bibliotheque.Appel(Bibliotheque.Langue.C, a, x, Biblio), P_ATOME); }
            bool entiers = a.Arguments.All(EstEntier);
            string M(string f) { Aides.Add("math"); return f; }
            string r;
            switch (a.Integree.Nom)
            {
                case "Racine": r = M($"sqrt({x[0]})"); break;
                case "Absolu": if (entiers) { Aides.Add("stdlib"); r = $"abs({x[0]})"; } else r = M($"fabs({x[0]})"); break;
                case "Puissance": r = M($"pow({x[0]}, {x[1]})"); break;
                case "Maximum": r = entiers ? Imbriquer(Aide("max_entier"), x) : M(Imbriquer("fmax", x)); break;
                case "Minimum": r = entiers ? Imbriquer(Aide("min_entier"), x) : M(Imbriquer("fmin", x)); break;
                case "Arrondi": r = x.Count == 1 ? M($"(int) round({x[0]})") : $"{Aide("arrondi")}({x[0]}, {x[1]})"; break;
                case "Ent": r = M($"(int) floor({x[0]})"); break;
                case "Cos": r = M($"cos({x[0]})"); break;
                case "Sin": r = M($"sin({x[0]})"); break;
                case "Tan": r = M($"tan({x[0]})"); break;
                case "Logarithme": r = M($"log({x[0]})"); break;
                case "Log10": r = M($"log10({x[0]})"); break;
                case "Exponentielle": r = M($"exp({x[0]})"); break;
                case "Modulo": r = entiers ? $"{Par(Expr(a.Arguments[0]), P_MUL)} % {Par(Expr(a.Arguments[1]), P_MUL + 1)}" : M($"fmod({x[0]}, {x[1]})"); break;
                case "Alea":
                    Aides.Add("hasard"); Aides.Add("stdlib");
                    r = x.Count == 0 ? "rand() / (RAND_MAX + 1.0)" : $"rand() % {Par(Expr(a.Arguments[0]), P_MUL + 1)}";
                    break;
                case "AleaEntre":
                    Aides.Add("hasard"); Aides.Add("stdlib");
                    r = $"{Par(Expr(a.Arguments[0]), P_ADD)} + rand() % ({x[1]} - {Par(Expr(a.Arguments[0]), P_ADD + 1)} + 1)";
                    break;
                case "Longueur":
                    // Tableau : sa taille déclarée (première dimension)
                    r = a.Arguments[0].Type.EstTableau ? E(((VariableExpr) a.Arguments[0]).Symbole.Type.Dimensions[0]) : $"{Aide("longueur")}({x[0]})";
                    break;
                case "Majuscule": r = $"{Aide("majuscule")}({x[0]})"; break;
                case "Minuscule": r = $"{Aide("minuscule")}({x[0]})"; break;
                case "SousChaine": r = $"{Aide("sous_chaine")}({x[0]}, {x[1]}, {x[2]})"; break;
                case "EnEntier":
                    if (EstChaine(a.Arguments[0])) { Aides.Add("stdlib"); r = $"atoi({x[0]})"; }
                    else r = entiers ? Par(Expr(a.Arguments[0]), P_ATOME) : $"(int) {Par(Expr(a.Arguments[0]), P_ATOME)}";
                    break;
                case "EnReel": r = EstChaine(a.Arguments[0]) ? $"{Aide("en_reel")}({x[0]})" : $"(double) {Par(Expr(a.Arguments[0]), P_ATOME)}"; break;
                case "EnChaine": r = Texte(a.Arguments[0]); break;
                case "Plafond": r = M($"(int) ceil({x[0]})"); break;
                case "Acos": r = M($"acos({x[0]})"); break;
                case "Asin": r = M($"asin({x[0]})"); break;
                case "Atan": r = M($"atan({x[0]})"); break;
                case "Signe": r = $"((({x[0]}) > 0) - (({x[0]}) < 0))"; break;
                case "EstPair": r = $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 == 0"; break;
                case "EstImpair": r = $"{Par(Expr(a.Arguments[0]), P_MUL)} % 2 != 0"; break;
                case "Pi": r = "3.141592653589793"; break;
                case "Position": r = $"{Aide("position")}({x[0]}, {x[1]})"; break;
                case "Contient": Aides.Add("string.h"); r = $"strstr({x[0]}, {x[1]}) != NULL"; break;
                case "Remplacer": r = $"{Aide("remplacer")}({x[0]}, {x[1]}, {x[2]})"; break;
                case "Inverser": r = $"{Aide("inverser")}({x[0]})"; break;
                case "SansEspaces": r = $"{Aide("sans_espaces")}({x[0]})"; break;
                case "CodeCar": r = $"{Aide("code_car")}({x[0]})"; break;
                // ── Version 5 : fichiers texte (le contenu lu est limité à TAILLE_CHAINE - 1 octets) ──
                case "LireFichier": r = $"{Aide("lire_fichier")}({x[0]})"; break;
                case "EcrireFichier": r = $"{Aide("ecrire_fichier")}({x[0]}, {Texte(a.Arguments[1])}, false)"; break;
                case "AjouterFichier": r = $"{Aide("ecrire_fichier")}({x[0]}, {Texte(a.Arguments[1])}, true)"; break;
                case "FichierExiste": r = $"{Aide("fichier_existe")}({x[0]})"; break;
                case "Car": r = $"{Aide("car")}({x[0]})"; break;
                default: r = $"{a.Integree.Nom}({string.Join(", ", x)})"; break;
            }
            int prio = (a.Integree.Nom is "Modulo" && entiers) || a.Integree.Nom == "Alea" ? P_MUL
                     : a.Integree.Nom == "AleaEntre" ? P_ADD
                     : a.Integree.Nom is "EstPair" or "EstImpair" or "Contient" ? P_CMP
                     : a.Integree.Nom == "Longueur" && a.Arguments[0].Type.EstTableau ? Expr(((VariableExpr) a.Arguments[0]).Symbole.Type.Dimensions[0]).P
                     : r.StartsWith("(int)") || r.StartsWith("(double)") ? P_UNAIRE : P_ATOME;
            return new R(r, prio);
        }
    }
}
