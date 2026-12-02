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

        // Version 5.1 : identité AlgoCraft (la même que le site et la version Windows) — papier beige, encre noire.
        public static readonly Palette Claire = new Palette
        {
            Sombre = false,
            Fond = C("#FBF8F2"), FondPanneau = C("#F2EBDD"), FondBarre = C("#EDE4D3"), FondSurvol = C("#E5DAC4"), Bordure = C("#D9CBAF"),
            Texte = C("#1B1915"), TexteSecondaire = C("#6B6254"), Accent = C("#8A5A1F"),
            EditeurFond = C("#FBF8F2"), EditeurTexte = C("#1B1915"), LigneCourante = C("#F3ECDF"), Selection = C("#E6D5B3"), NumerosLignes = C("#A89C86"),
            Structure = C("#5B3A12"), Controle = C("#8A3B7A"), Type = C("#2F6B6B"), Fonction = C("#8A5A12"), Chaine = C("#A23B2A"),
            Nombre = C("#3F6B3A"), Commentaire = C("#8C8372"), Operateur = C("#5B5346"), Logique = C("#2F5B8A"), Mode = C("#B4621A"),
            Erreur = C("#B3261E"), Avertissement = C("#A0620F"), Succes = C("#3F6B3A"),
        };

        public static readonly Palette Sombre_ = new Palette
        {
            Sombre = true,
            Fond = C("#141311"), FondPanneau = C("#0F0E0C"), FondBarre = C("#181714"), FondSurvol = C("#26231F"), Bordure = C("#2A2723"),
            Texte = C("#E9E1D2"), TexteSecondaire = C("#A39883"), Accent = C("#C9A96A"),
            EditeurFond = C("#141311"), EditeurTexte = C("#E9E1D2"), LigneCourante = C("#1C1A17"), Selection = C("#3D362B"), NumerosLignes = C("#5E574B"),
            Structure = C("#F0CF8F"), Controle = C("#D9A0C8"), Type = C("#D6A46A"), Fonction = C("#8FC0B5"), Chaine = C("#B9C48E"),
            Nombre = C("#E6B98A"), Commentaire = C("#7D7464"), Operateur = C("#CFC6B5"), Logique = C("#9FB7E0"), Mode = C("#E0A060"),
            Erreur = C("#E8836E"), Avertissement = C("#E0B45E"), Succes = C("#9FC48E"),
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
