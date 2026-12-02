using System;
using System.ComponentModel;
using System.Drawing;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Affichage en lecture seule du code traduit (Python, C, C++, C#, Java, JavaScript) avec la coloration
    /// des lexers Scintilla intégrés. Remplace la RichTextBox jaune de FormCodeTraduit.
    /// </summary>
    public class VisionneuseCode : Scintilla, IControleTheme
    {
        private string _langage = "Python";
        private Theme _theme = Theme.Clair;

        private const string MotsC = "auto break case char const continue default do double else enum extern float for goto if int long register return short signed sizeof static struct switch typedef union unsigned void volatile while bool true false NULL include define";
        private const string MotsCpp = MotsC + " class namespace using std string vector new delete public private protected template typename this nullptr";
        private const string MotsCSharp = "abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using var virtual void volatile while";
        private const string MotsJava = "abstract assert boolean break byte case catch char class const continue default do double else enum extends final finally float for goto if implements import instanceof int interface long native new package private protected public return short static strictfp super switch synchronized this throw throws transient try void volatile while true false null var String";
        private const string MotsJs = "break case catch class const continue debugger default delete do else export extends false finally for function if import in instanceof let new null return super switch this throw true try typeof var void while with yield async await of undefined";
        private const string MotsPython = "False None True and as assert async await break class continue def del elif else except finally for from global if import in is lambda nonlocal not or pass raise return try while with yield print input int float str len range";

        public VisionneuseCode()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            BorderStyle = ScintillaNET.BorderStyle.None;
            Technology = EditeurCode.RenduAccelere ? Technology.DirectWrite : Technology.Default;
            ReadOnly = true;
            WrapMode = WrapMode.None;
            IndentationGuides = IndentView.LookBoth;
            ScrollWidthTracking = true;
            ScrollWidth = 1;
            // Ligne courante : affichée dès que CaretLineBackColor est définie (AppliquerTheme)
            Margins[0].Type = MarginType.Number;
            for (int m = 1; m < Margins.Count; m++) Margins[m].Width = 0;
            AppliquerTheme(ThemeManager.Courant);
        }

        /// <summary>Langage du code affiché (choisit le lexer et les mots-clés).</summary>
        [DefaultValue("Python")]
        public string Langage
        {
            get => _langage;
            set { _langage = value ?? "Python"; AppliquerTheme(_theme); }
        }

        /// <summary>Remplace le texte affiché (le contrôle reste en lecture seule).</summary>
        public void Afficher(string code)
        {
            int premiere = FirstVisibleLine;
            ReadOnly = false;
            Text = code ?? "";
            ReadOnly = true;
            EmptyUndoBuffer();
            FirstVisibleLine = Math.Min(premiere, Math.Max(0, Lines.Count - 1));
            Margins[0].Width = TextWidth(Style.LineNumber, new string('9', Math.Max(3, Lines.Count.ToString().Length) + 1)) + 6;
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t ?? Theme.Clair;
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            bool python = _langage.Equals("Python", StringComparison.OrdinalIgnoreCase);

            var d = Styles[Style.Default];
            d.Font = EditeurCode.PoliceCode;
            d.SizeF = 10.5f;
            d.BackColor = t.EditeurFond;
            d.ForeColor = t.EditeurTexte;
            StyleClearAll();

            Styles[Style.LineNumber].BackColor = t.MargeFond;
            Styles[Style.LineNumber].ForeColor = t.MargeTexte;
            Styles[Style.IndentGuide].ForeColor = t.GuideIndentation;
            CaretLineBackColor = t.EditeurLigneCourante;
            CaretForeColor = t.EditeurCurseur;
            SelectionBackColor = t.EditeurSelection;

            if (python)
            {
                LexerName = "python";
                SetKeywords(0, MotsPython);
                Styles[Style.Python.Default].ForeColor = t.EditeurTexte;
                Styles[Style.Python.CommentLine].ForeColor = t.SyntaxeCommentaire;
                Styles[Style.Python.CommentLine].Italic = true;
                Styles[Style.Python.CommentBlock].ForeColor = t.SyntaxeCommentaire;
                Styles[Style.Python.Number].ForeColor = t.SyntaxeNombre;
                Styles[Style.Python.String].ForeColor = t.SyntaxeChaine;
                Styles[Style.Python.Character].ForeColor = t.SyntaxeChaine;
                Styles[Style.Python.Triple].ForeColor = t.SyntaxeChaine;
                Styles[Style.Python.TripleDouble].ForeColor = t.SyntaxeChaine;
                Styles[Style.Python.Word].ForeColor = t.SyntaxeControle;
                Styles[Style.Python.Word].Bold = true;
                Styles[Style.Python.DefName].ForeColor = t.SyntaxeFonction;
                Styles[Style.Python.ClassName].ForeColor = t.SyntaxeType;
                Styles[Style.Python.Operator].ForeColor = t.SyntaxeOperateur;
                Styles[Style.Python.Identifier].ForeColor = t.EditeurTexte;
                Styles[Style.Python.Decorator].ForeColor = t.SyntaxeType;
            }
            else
            {
                LexerName = "cpp";
                string mots = _langage switch
                {
                    "C" => MotsC,
                    "C++" => MotsCpp,
                    "C#" => MotsCSharp,
                    "Java" => MotsJava,
                    "JavaScript" => MotsJs,
                    _ => MotsCpp
                };
                SetKeywords(0, mots);
                Styles[Style.Cpp.Default].ForeColor = t.EditeurTexte;
                Styles[Style.Cpp.Comment].ForeColor = t.SyntaxeCommentaire;
                Styles[Style.Cpp.Comment].Italic = true;
                Styles[Style.Cpp.CommentLine].ForeColor = t.SyntaxeCommentaire;
                Styles[Style.Cpp.CommentLine].Italic = true;
                Styles[Style.Cpp.CommentDoc].ForeColor = t.SyntaxeCommentaire;
                Styles[Style.Cpp.CommentLineDoc].ForeColor = t.SyntaxeCommentaire;
                Styles[Style.Cpp.Number].ForeColor = t.SyntaxeNombre;
                Styles[Style.Cpp.Word].ForeColor = t.SyntaxeControle;
                Styles[Style.Cpp.Word].Bold = true;
                Styles[Style.Cpp.Word2].ForeColor = t.SyntaxeType;
                Styles[Style.Cpp.String].ForeColor = t.SyntaxeChaine;
                Styles[Style.Cpp.Character].ForeColor = t.SyntaxeChaine;
                Styles[Style.Cpp.Verbatim].ForeColor = t.SyntaxeChaine;
                Styles[Style.Cpp.StringEol].ForeColor = t.SyntaxeChaine;
                Styles[Style.Cpp.Preprocessor].ForeColor = t.SyntaxeStructure;
                Styles[Style.Cpp.Operator].ForeColor = t.SyntaxeOperateur;
                Styles[Style.Cpp.Identifier].ForeColor = t.EditeurTexte;
            }
            Colorize(0, TextLength);
        }
    }
}
