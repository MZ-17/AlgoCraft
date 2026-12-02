using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Xml;
using AlgoCraft.Core.Semantique;
using Avalonia.Media;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;

namespace AlgoCraft.Mac
{
    /// <summary>Couleurs de l'interface et de l'éditeur, reprises des thèmes « Light+ » et « Dark+ » de VS Code.</summary>
    public sealed class Palette
    {
        public bool Sombre;
        public Color Fond, FondPanneau, FondBarre, FondSurvol, Bordure, Texte, TexteSecondaire, Accent;
        public Color EditeurFond, EditeurTexte, LigneCourante, Selection, NumerosLignes;
        public Color Structure, Controle, Type, Fonction, Chaine, Nombre, Commentaire, Operateur, Logique, Mode;
        public Color Erreur, Avertissement, Succes;

        public static readonly Palette Claire = new Palette
        {
            Sombre = false,
            Fond = C("#FFFFFF"), FondPanneau = C("#F8F8F8"), FondBarre = C("#F3F3F3"), FondSurvol = C("#E8E8E8"), Bordure = C("#E5E5E5"),
            Texte = C("#1F1F1F"), TexteSecondaire = C("#616161"), Accent = C("#005FB8"),
            EditeurFond = C("#FFFFFF"), EditeurTexte = C("#1F1F1F"), LigneCourante = C("#F3F6FB"), Selection = C("#ADD6FF"), NumerosLignes = C("#6E7681"),
            Structure = C("#0000FF"), Controle = C("#AF00DB"), Type = C("#267F99"), Fonction = C("#795E26"), Chaine = C("#A31515"),
            Nombre = C("#098658"), Commentaire = C("#008000"), Operateur = C("#383838"), Logique = C("#0000FF"), Mode = C("#E36209"),
            Erreur = C("#E51400"), Avertissement = C("#BF8803"), Succes = C("#388A34"),
        };

        public static readonly Palette Sombre_ = new Palette
        {
            Sombre = true,
            Fond = C("#1E1E1E"), FondPanneau = C("#181818"), FondBarre = C("#1F1F1F"), FondSurvol = C("#2A2D2E"), Bordure = C("#2B2B2B"),
            Texte = C("#CCCCCC"), TexteSecondaire = C("#9D9D9D"), Accent = C("#0078D4"),
            EditeurFond = C("#1E1E1E"), EditeurTexte = C("#D4D4D4"), LigneCourante = C("#282828"), Selection = C("#264F78"), NumerosLignes = C("#6E7681"),
            Structure = C("#569CD6"), Controle = C("#C586C0"), Type = C("#4EC9B0"), Fonction = C("#DCDCAA"), Chaine = C("#CE9178"),
            Nombre = C("#B5CEA8"), Commentaire = C("#6A9955"), Operateur = C("#D4D4D4"), Logique = C("#569CD6"), Mode = C("#FFAB70"),
            Erreur = C("#F14C4C"), Avertissement = C("#CCA700"), Succes = C("#89D185"),
        };

        private static Color C(string hex) => Color.Parse(hex);
        public static IBrush B(Color c) => new SolidColorBrush(c);
    }

    /// <summary>Coloration syntaxique du pseudo-code AlgoCraft (mots-clés français et anglais, accents facultatifs).</summary>
    public static class Coloration
    {
        private static readonly string[] MotsStructure =
        {
            "algorithme", "algo", "programme", "variables", "variable", "constantes", "constante", "debut", "début", "fin",
            "structure", "finstructure", "type", "fintype", "enregistrement", "finenregistrement",
            "fonction", "finfonction", "procedure", "procédure", "finprocedure", "finprocédure", "debutfonction", "debutprocedure",
            "algorithm", "program", "constants", "constant", "begin", "end", "function", "endfunction", "endprocedure", "importer", "import", "inclure", "include",
            "struct", "endstruct", "record", "endrecord", "endtype", "appeler", "call"
        };

        private static readonly string[] MotsControle =
        {
            "si", "alors", "sinon", "sinonsi", "finsi", "pour", "de", "à", "allant", "faire", "finpour", "pas", "suivant",
            "tantque", "tant", "que", "fintantque", "repeter", "répéter", "jusqua", "jusque", "chaque", "dans", "fois", "finrepeter", "finrépéter",
            "sortir", "quitter", "continuer", "retourne", "retourner", "renvoyer", "renvoie", "retour",
            "if", "then", "else", "elseif", "endif", "for", "from", "to", "step", "do", "endfor", "next",
            "while", "endwhile", "repeat", "until", "each", "in", "times", "endrepeat", "break", "continue", "return"
        };

        private static readonly string[] MotsTypes =
        {
            "entier", "entiers", "reel", "réel", "reels", "réels", "chaine", "chaîne", "chaines", "booleen", "booléen", "logique",
            "caractere", "caractère", "tableau", "integer", "int", "real", "float", "double", "string", "boolean", "bool", "char", "array", "of", "liste", "pile", "file", "list", "stack", "queue"
        };

        private static readonly string[] MotsModes = { "var", "ref", "inout", "out", "entree", "entrée", "sortie", "entreesortie" };

        private static readonly string[] MotsLogiques = { "et", "ou", "non", "vrai", "faux", "div", "mod", "and", "or", "not", "true", "false", "xor" };

        private static readonly string[] Entrees = { "ecrire", "écrire", "afficher", "lire", "saisir", "print", "read", "write", "pause" };

        /// <summary>Définition AvaloniaEdit construite pour la palette (claire ou sombre).</summary>
        public static IHighlightingDefinition Definition(Palette p)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\"?>");
            sb.AppendLine("<SyntaxDefinition name=\"AlgoCraft\" xmlns=\"http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008\">");
            void Couleur(string nom, Color c, bool gras = false, bool italique = false) =>
                sb.AppendLine($"  <Color name=\"{nom}\" foreground=\"{Hex(c)}\"{(gras ? " fontWeight=\"bold\"" : "")}{(italique ? " fontStyle=\"italic\"" : "")} />");
            Couleur("Commentaire", p.Commentaire, italique: true);
            Couleur("Chaine", p.Chaine);
            Couleur("Nombre", p.Nombre);
            Couleur("Structure", p.Structure, gras: true);
            Couleur("Controle", p.Controle);
            Couleur("Type", p.Type);
            Couleur("Mode", p.Mode, gras: true);
            Couleur("Logique", p.Logique);
            Couleur("Fonction", p.Fonction);
            Couleur("Operateur", p.Operateur);
            sb.AppendLine("  <RuleSet ignoreCase=\"true\">");
            sb.AppendLine("    <Span color=\"Commentaire\" begin=\"//\" />");
            sb.AppendLine("    <Span color=\"Commentaire\" begin=\"\\#\" />");
            sb.AppendLine("    <Span color=\"Commentaire\" multiline=\"true\" begin=\"/\\*\" end=\"\\*/\" />");
            sb.AppendLine("    <Span color=\"Chaine\"><Begin>\"</Begin><End>\"</End></Span>");
            sb.AppendLine("    <Rule color=\"Mode\">\\bE\\s*/\\s*S\\b</Rule>");
            void Mots(string couleur, System.Collections.Generic.IEnumerable<string> mots)
            {
                sb.AppendLine($"    <Keywords color=\"{couleur}\">");
                foreach (var m in mots.Distinct()) sb.AppendLine($"      <Word>{SecurityElement.Escape(m)}</Word>");
                sb.AppendLine("    </Keywords>");
            }
            Mots("Structure", MotsStructure);
            Mots("Controle", MotsControle);
            Mots("Type", MotsTypes);
            Mots("Mode", MotsModes);
            Mots("Logique", MotsLogiques);
            Mots("Fonction", Entrees.Concat(FonctionsIntegrees.Noms.Select(n => n.ToLowerInvariant())));
            sb.AppendLine("    <Rule color=\"Nombre\">\\b[0-9]+(\\.[0-9]+)?\\b</Rule>");
            sb.AppendLine("    <Rule color=\"Operateur\">&lt;-|←|&lt;=|&gt;=|&lt;&gt;|!=|[=&lt;&gt;+\\-*/^%]</Rule>");
            sb.AppendLine("  </RuleSet>");
            sb.AppendLine("</SyntaxDefinition>");
            using var lecteur = XmlReader.Create(new StringReader(sb.ToString()));
            return HighlightingLoader.Load(lecteur, HighlightingManager.Instance);
        }

        private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    }
}
