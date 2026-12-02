using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Exports de l'algorithme (PDF, LaTeX, HTML autonome, texte).
    /// Étape 5 : code sorti de MainForm sans changement de résultat ; il ne dépend plus de l'interface
    /// (il reçoit le code et le texte de la console) et peut donc être testé seul.
    /// </summary>
    public static class ServiceExport
    {
        /// <summary>« Exporté le … » dans la langue de l'interface (date au format du pays).</summary>
        private static string DateExport() => Libelles.Anglais
            ? "Exported on " + DateTime.Now.ToString("dddd, MMMM d, yyyy 'at' HH:mm", System.Globalization.CultureInfo.GetCultureInfo("en-US"))
            : "Exporté le " + DateTime.Now.ToString("dddd dd MMMM yyyy 'à' HH:mm", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));

        private static string[] Lignes(string code) => (code ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

        // ══════════════════════════════════════════════════════════════════
        // PDF (iTextSharp)
        // ══════════════════════════════════════════════════════════════════
        public static void ExporterPdf(string code, string resultatConsole, string chemin)
        {
            using var fs = new FileStream(chemin, FileMode.Create, FileAccess.Write);
            var doc = new iTextSharp.text.Document(iTextSharp.text.PageSize.A4, 40f, 40f, 50f, 50f);
            iTextSharp.text.pdf.PdfWriter.GetInstance(doc, fs);
            doc.Open();

            var fontTitre = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 16f, iTextSharp.text.BaseColor.DARK_GRAY);
            var fontMeta = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 9f, iTextSharp.text.BaseColor.GRAY);
            var fontCode = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.COURIER, 9.5f, iTextSharp.text.BaseColor.BLACK);
            var fontNumero = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.COURIER, 8f, iTextSharp.text.BaseColor.GRAY);

            doc.Add(new iTextSharp.text.Paragraph(Libelles.Tr("AlgoCraft — Algorithme", "AlgoCraft — Algorithm"), fontTitre));
            doc.Add(new iTextSharp.text.Paragraph(DateExport(), fontMeta));
            doc.Add(new iTextSharp.text.Chunk(iTextSharp.text.Chunk.NEWLINE));

            var table = new iTextSharp.text.pdf.PdfPTable(2) { WidthPercentage = 100f };
            table.SetWidths(new float[] { 5f, 95f });
            table.DefaultCell.Border = iTextSharp.text.Rectangle.NO_BORDER;

            string[] lignes = Lignes(code);
            for (int i = 0; i < lignes.Length; i++)
            {
                var cellNum = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase((i + 1).ToString(), fontNumero))
                {
                    Border = iTextSharp.text.Rectangle.NO_BORDER,
                    HorizontalAlignment = iTextSharp.text.Element.ALIGN_RIGHT,
                    PaddingRight = 6f,
                    BackgroundColor = new iTextSharp.text.BaseColor(245, 245, 245)
                };
                var cellCode = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(lignes[i], fontCode))
                {
                    Border = iTextSharp.text.Rectangle.NO_BORDER,
                    BackgroundColor = (i % 2 == 0) ? iTextSharp.text.BaseColor.WHITE : new iTextSharp.text.BaseColor(250, 250, 255)
                };
                table.AddCell(cellNum);
                table.AddCell(cellCode);
            }
            doc.Add(table);

            string resultat = (resultatConsole ?? "").Trim();
            if (!string.IsNullOrEmpty(resultat))
            {
                doc.Add(new iTextSharp.text.Chunk(iTextSharp.text.Chunk.NEWLINE));
                var fontSec = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 11f, iTextSharp.text.BaseColor.DARK_GRAY);
                doc.Add(new iTextSharp.text.Paragraph(Libelles.Tr("Résultats d'exécution :", "Execution results:"), fontSec));
                doc.Add(new iTextSharp.text.Paragraph(resultat, fontCode));
            }
            doc.Close();
        }

        // ══════════════════════════════════════════════════════════════════
        // LaTeX
        // ══════════════════════════════════════════════════════════════════
        public static string GenererLatex(string code, string resultatConsole)
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"\documentclass[a4paper,11pt]{article}");
            sb.AppendLine(@"\usepackage[utf8]{inputenc}");
            sb.AppendLine(@"\usepackage[T1]{fontenc}");
            sb.AppendLine(@"\usepackage[french]{babel}");
            sb.AppendLine(@"\usepackage{listings}");
            sb.AppendLine(@"\usepackage{xcolor}");
            sb.AppendLine(@"\usepackage{geometry}");
            sb.AppendLine(@"\geometry{margin=2.5cm}");
            sb.AppendLine();
            sb.AppendLine(@"\lstdefinelanguage{AlgoCraft}{");
            sb.AppendLine(@"  morekeywords={Algorithme,Variables,Debut,Fin,Si,Alors,Sinon,FinSi,");
            sb.AppendLine(@"    TantQue,Faire,FinTantQue,Pour,Pas,FinPour,Repeter,Jusqua,");
            sb.AppendLine(@"    Ecrire,Lire,Fonction,Procedure,Retourner,entier,reel,chaine,booleen,");
            sb.AppendLine(@"    Vrai,Faux,et,ou,non,mod,div},");
            sb.AppendLine(@"  sensitive=false,");
            sb.AppendLine(@"  morecomment=[l]{//},");
            sb.AppendLine(@"  morestring=[b]"",");
            sb.AppendLine(@"}");
            sb.AppendLine(@"\lstset{");
            sb.AppendLine(@"  language=AlgoCraft,");
            sb.AppendLine(@"  basicstyle=\ttfamily\small,");
            sb.AppendLine(@"  keywordstyle=\bfseries\color{blue!70!black},");
            sb.AppendLine(@"  commentstyle=\itshape\color{gray},");
            sb.AppendLine(@"  stringstyle=\color{orange!80!black},");
            sb.AppendLine(@"  numbers=left, numberstyle=\tiny\color{gray},");
            sb.AppendLine(@"  frame=single, breaklines=true, showstringspaces=false,");
            sb.AppendLine(@"  literate={é}{\'e}1 {è}{\`e}1 {ê}{\^e}1 {à}{\`a}1 {â}{\^a}1");
            sb.AppendLine(@"           {ù}{\`u}1 {û}{\^u}1 {î}{\^i}1 {ô}{\^o}1 {ç}{\c{c}}1");
            sb.AppendLine(@"           {É}{\'E}1 {È}{\`E}1 {À}{\`A}1,");
            sb.AppendLine(@"}");
            sb.AppendLine();
            sb.AppendLine(@"\begin{document}");
            sb.AppendLine(@"\begin{center}");
            sb.AppendLine(Libelles.Tr(@"  {\Large\bfseries AlgoCraft --- Algorithme}\\[0.5em]", @"  {\Large\bfseries AlgoCraft --- Algorithm}\\[0.5em]"));
            sb.AppendLine(Libelles.Tr($@"  \textit{{Exporté le {DateTime.Now:dd/MM/yyyy à HH:mm}}}", $@"  \textit{{Exported on {DateTime.Now:yyyy-MM-dd HH:mm}}}"));
            sb.AppendLine(@"\end{center}");
            sb.AppendLine(@"\vspace{1em}");
            sb.AppendLine(@"\begin{lstlisting}");
            sb.AppendLine(code);
            sb.AppendLine(@"\end{lstlisting}");

            string resultat = (resultatConsole ?? "").Trim();
            if (!string.IsNullOrEmpty(resultat))
            {
                sb.AppendLine();
                sb.AppendLine(Libelles.Tr(@"\subsection*{Résultats d'exécution}", @"\subsection*{Execution results}"));
                sb.AppendLine(@"\begin{lstlisting}[language={},basicstyle=\ttfamily\small,frame=single]");
                sb.AppendLine(resultat);
                sb.AppendLine(@"\end{lstlisting}");
            }
            sb.AppendLine(@"\end{document}");
            return sb.ToString();
        }

        // ══════════════════════════════════════════════════════════════════
        // HTML autonome
        // ══════════════════════════════════════════════════════════════════
        private static string EscHtml(string s) => s
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

        private static readonly string[] MotsClesHtml =
        {
            "Algorithme","Variables","Debut","Fin","Si","Alors","Sinon","FinSi",
            "TantQue","Tant que","Faire","FinTantQue","Pour","Pas","FinPour",
            "Repeter","Jusqua","Ecrire","Lire","Fonction","Procedure","Retourner",
            "entier","reel","chaine","booleen","Vrai","Faux","et","ou","non","mod","div"
        };

        private static string ColorerLigneHtml(string ligne)
        {
            string result = EscHtml(ligne);
            foreach (var mot in MotsClesHtml)
                result = Regex.Replace(result, $@"\b{Regex.Escape(EscHtml(mot))}\b",
                    $@"<span class=""kw"">{EscHtml(mot)}</span>", RegexOptions.IgnoreCase);
            int slashIdx = result.IndexOf("//", StringComparison.Ordinal);
            if (slashIdx >= 0)
                result = result.Substring(0, slashIdx) + $@"<span class=""comment"">{result.Substring(slashIdx)}</span>";
            return result;
        }

        public static string GenererHtml(string code, string resultatConsole)
        {
            string resultat = (resultatConsole ?? "").Trim();
            var sbLines = new StringBuilder();
            int lineNum = 1;
            foreach (var ligne in Lignes(code))
                sbLines.AppendLine($@"<tr><td class=""ln"">{lineNum++}</td><td>{ColorerLigneHtml(ligne)}</td></tr>");

            return $@"<!DOCTYPE html>
<html lang=""{(Libelles.Anglais ? "en" : "fr")}"">
<head>
<meta charset=""UTF-8""/>
<meta name=""viewport"" content=""width=device-width, initial-scale=1.0""/>
<title>AlgoCraft — Algorithme</title>
<style>
  body {{ font-family: 'Segoe UI', sans-serif; background:#1e2030; color:#cdd6f4; margin:0; padding:20px; }}
  h1   {{ color:#89b4fa; border-bottom:2px solid #313244; padding-bottom:8px; }}
  .meta{{ color:#6c7086; font-size:.85em; margin-bottom:16px; }}
  .code-block {{ background:#181825; border-radius:8px; overflow:auto; border:1px solid #313244; }}
  table {{ border-collapse:collapse; width:100%; font-family:'Courier New',monospace; font-size:13px; }}
  td   {{ padding:2px 8px; vertical-align:top; white-space:pre; }}
  .ln  {{ color:#45475a; text-align:right; user-select:none; min-width:36px; border-right:1px solid #313244; }}
  tr:hover td {{ background:#1e2030; }}
  .kw  {{ color:#89b4fa; font-weight:bold; }}
  .comment {{ color:#6c7086; font-style:italic; }}
  .result-block {{ background:#181825; border-radius:8px; padding:12px 16px; margin-top:20px;
                   border:1px solid #313244; font-family:'Courier New',monospace; white-space:pre-wrap; font-size:13px; }}
  h2   {{ color:#a6e3a1; }}
</style>
</head>
<body>
<h1>&#x1F4CB; AlgoCraft — {Libelles.Tr("Algorithme", "Algorithm")}</h1>
<p class=""meta"">{DateExport()}</p>
<div class=""code-block"">
<table>
{sbLines}
</table>
</div>
{(string.IsNullOrEmpty(resultat) ? "" : $@"<h2>{Libelles.Tr("Résultats d'exécution", "Execution results")}</h2><div class=""result-block"">{EscHtml(resultat)}</div>")}
<p class=""meta"" style=""margin-top:32px"">{Libelles.Tr("Généré par <strong>AlgoCraft</strong> — éditeur pédagogique de pseudocode", "Generated by <strong>AlgoCraft</strong> — educational pseudocode editor")}</p>
</body>
</html>";
        }

        // ══════════════════════════════════════════════════════════════════
        // Texte
        // ══════════════════════════════════════════════════════════════════
        public static string GenererTexte(string code, bool anglais)
        {
            var contenu = new StringBuilder();
            contenu.AppendLine("=".PadRight(60, '='));
            contenu.AppendLine(anglais ? "ALGOCRAFT CODE EXPORT" : "EXPORT CODE ALGOCRAFT");
            contenu.AppendLine(anglais ? $"Export Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}" : $"Date d'export : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            contenu.AppendLine("=".PadRight(60, '='));
            contenu.AppendLine();
            contenu.AppendLine(anglais ? "SOURCE CODE:" : "CODE SOURCE :");
            contenu.AppendLine("-".PadRight(60, '-'));
            contenu.AppendLine(code);
            contenu.AppendLine("-".PadRight(60, '-'));
            contenu.AppendLine();
            contenu.AppendLine(anglais ? "FILE INFORMATION:" : "INFORMATIONS FICHIER :");
            int nbLignes = Lignes(code).Length;
            contenu.AppendLine(anglais ? $"Lines: {nbLignes}" : $"Lignes : {nbLignes}");
            contenu.AppendLine(anglais ? $"Characters: {code.Length}" : $"Caractères : {code.Length}");
            contenu.AppendLine(anglais ? "Language: English" : "Langue : Français");
            return contenu.ToString();
        }
    }
}
