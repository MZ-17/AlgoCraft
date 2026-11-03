using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Génère et affiche un algorigramme ISO en SVG à partir du pseudo-code AlgoCraft.
    /// Formes : ovale (début/fin), losange (décision), rectangle (traitement),
    /// parallélogramme (entrée/sortie). Flèches avec pointe de flèche.
    /// </summary>
    public class FormAlgorigramme : Form
    {
        private WebBrowser _browser;
        private Panel      _topBar;
        private Button     _btnSauvegarder;
        private Button     _btnZoomIn;
        private Button     _btnZoomOut;
        private Label      _lblZoom;

        private string   _svgContent = "";
        private int      _zoom = 100; // pourcentage

        // Dimensions de base (en pixels SVG)
        private const int CX      = 320;   // centre horizontal
        private const int BOX_W   = 240;   // largeur des boîtes
        private const int BOX_H   = 48;    // hauteur des boîtes
        private const int ARROW   = 24;    // espace flèche inter-boîtes
        private const int SPACING = 14;    // espace supplémentaire
        private const int STEP    = BOX_H + ARROW + SPACING; // pas vertical total

        public FormAlgorigramme(string code, float initialScale = 1.0f)
        {
            this.Text          = "Algorigramme — AlgoCraft";
            this.Size          = new Size(820, 680);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor     = Color.FromArgb(30, 35, 50);

            _topBar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(22, 27, 40) };

            _btnZoomOut = CreerBouton("−", 8);
            _lblZoom    = new Label { Text = "100 %", Width = 56, Left = 52, Top = 10,
                                     ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter };
            _btnZoomIn  = CreerBouton("+", 112);
            _btnSauvegarder = CreerBouton("💾 SVG", 190, 90);

            _btnZoomOut.Click     += (s, e) => AppliquerZoom(-10);
            _btnZoomIn.Click      += (s, e) => AppliquerZoom(+10);
            _btnSauvegarder.Click += BtnSauvegarder_Click;

            _topBar.Controls.Add(_btnZoomOut);
            _topBar.Controls.Add(_lblZoom);
            _topBar.Controls.Add(_btnZoomIn);
            _topBar.Controls.Add(_btnSauvegarder);

            _browser = new WebBrowser
            {
                Dock          = DockStyle.Fill,
                ScrollBarsEnabled = true,
                IsWebBrowserContextMenuEnabled = false
            };

            this.Controls.Add(_browser);
            this.Controls.Add(_topBar);

            _zoom = Math.Max(30, Math.Min(300, (int)(initialScale * 100)));
            GenererEtAfficher(code);
        }

        // ── Génération ────────────────────────────────────────────────────────
        private void GenererEtAfficher(string code)
        {
            _svgContent = GenererSVG(code);
            AfficherSvg();
        }

        private void AfficherSvg()
        {
            // Injecter le SVG dans une page HTML avec zoom CSS
            double scale = _zoom / 100.0;
            string html =
                "<!DOCTYPE html><html><head><meta charset='utf-8'/>" +
                "<style>body{margin:0;background:#1e2332;display:flex;justify-content:center;}" +
                $"#wrap{{transform-origin:top center;transform:scale({scale.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)});}}</style>" +
                "</head><body><div id='wrap'>" + _svgContent + "</div></body></html>";

            _browser.DocumentText = html;
            _lblZoom.Text = _zoom + " %";
        }

        private void AppliquerZoom(int delta)
        {
            _zoom = Math.Max(30, Math.Min(300, _zoom + delta));
            AfficherSvg();
        }

        // ── SVG ───────────────────────────────────────────────────────────────
        private string GenererSVG(string code)
        {
            var noeuds = AnalyserCode(code);
            if (noeuds.Count == 0)
                return "<svg xmlns='http://www.w3.org/2000/svg' width='640' height='80'>" +
                       "<text x='20' y='40' fill='#aaa' font-size='14'>Aucun contenu à afficher.</text></svg>";

            var sb  = new StringBuilder();
            int y   = 30;
            int totalH = noeuds.Count * STEP + 80;
            int totalW = CX * 2 + 40;

            sb.AppendLine($"<svg xmlns='http://www.w3.org/2000/svg' width='{totalW}' height='{totalH}' " +
                          "font-family='Segoe UI,Arial,sans-serif' font-size='12'>");

            // Définition de la pointe de flèche
            sb.AppendLine("<defs>");
            sb.AppendLine("  <marker id='arr' markerWidth='8' markerHeight='8' refX='6' refY='3' orient='auto'>");
            sb.AppendLine("    <path d='M0,0 L0,6 L8,3 z' fill='#6ee7ff'/>");
            sb.AppendLine("  </marker>");
            sb.AppendLine("</defs>");

            // Fond
            sb.AppendLine($"<rect width='{totalW}' height='{totalH}' fill='#1a2030'/>");

            int prevBottomY = -1;

            for (int i = 0; i < noeuds.Count; i++)
            {
                var n = noeuds[i];
                int topY = y;
                int midY = y + BOX_H / 2;

                // Flèche du nœud précédent vers celui-ci
                if (prevBottomY >= 0)
                    DessineFleche(sb, CX, prevBottomY, CX, topY);

                switch (n.Type)
                {
                    case TypeNoeud.DebutFin:
                        DessineOvale(sb, CX, topY, BOX_W, BOX_H, n.Texte,
                            n.Texte == "DÉBUT" ? "#22c55e" : "#ef4444", "#fff");
                        break;

                    case TypeNoeud.Traitement:
                        DessineRectangle(sb, CX, topY, BOX_W, BOX_H, n.Texte, "#3b82f6", "#fff");
                        break;

                    case TypeNoeud.EntreeSortie:
                        DessineParallelogramme(sb, CX, topY, BOX_W, BOX_H, n.Texte, "#f59e0b", "#fff");
                        break;

                    case TypeNoeud.Decision:
                        DessineLosange(sb, CX, topY, BOX_W + 40, BOX_H + 20, n.Texte, "#8b5cf6", "#fff");
                        // Labels OUI / NON
                        sb.AppendLine($"<text x='{CX + 14}' y='{topY + (BOX_H+20)/2 + 6}' fill='#22c55e' font-size='11'>OUI ↓</text>");
                        sb.AppendLine($"<text x='{CX + (BOX_W+40)/2 + 4}' y='{topY + (BOX_H+20)/2 + 4}' fill='#ef4444' font-size='11'>NON →</text>");
                        y += 20; // diamant plus haut
                        break;

                    case TypeNoeud.FinBloc:
                        // petit losange de jonction
                        DessineRectangleFin(sb, CX, topY, 60, 18, n.Texte);
                        break;

                    case TypeNoeud.BouclePour:
                    case TypeNoeud.BoucleTantQue:
                        DessineRectangle(sb, CX, topY, BOX_W, BOX_H, n.Texte, "#0ea5e9", "#fff");
                        break;

                    case TypeNoeud.Sinon:
                        DessineRectangle(sb, CX, topY, 100, 30, "SINON", "#6b7280", "#fff");
                        break;
                }

                prevBottomY = y + BOX_H;
                if (n.Type == TypeNoeud.Decision) prevBottomY += 20;
                y += STEP;
                if (n.Type == TypeNoeud.Decision) y += 6;
            }

            sb.AppendLine("</svg>");
            return sb.ToString();
        }

        // ── Formes SVG ────────────────────────────────────────────────────────
        private void DessineOvale(StringBuilder sb, int cx, int y, int w, int h, string txt, string fill, string txtColor)
        {
            int rx = w / 2, ry = h / 2;
            sb.AppendLine($"<ellipse cx='{cx}' cy='{y + ry}' rx='{rx}' ry='{ry}' fill='{fill}' stroke='#fff' stroke-width='1.5'/>");
            sb.AppendLine(TextSVG(cx, y + ry + 1, txt, txtColor, "bold"));
        }

        private void DessineRectangle(StringBuilder sb, int cx, int y, int w, int h, string txt, string fill, string txtColor)
        {
            int x = cx - w / 2;
            sb.AppendLine($"<rect x='{x}' y='{y}' width='{w}' height='{h}' rx='4' fill='{fill}' stroke='#fff' stroke-width='1'/>");
            sb.AppendLine(TextSVGWrap(cx, y + h / 2 + 1, txt, txtColor, w - 16));
        }

        private void DessineParallelogramme(StringBuilder sb, int cx, int y, int w, int h, string txt, string fill, string txtColor)
        {
            int x = cx - w / 2;
            int skew = 14;
            string pts = $"{x+skew},{y} {x+w},{y} {x+w-skew},{y+h} {x},{y+h}";
            sb.AppendLine($"<polygon points='{pts}' fill='{fill}' stroke='#fff' stroke-width='1'/>");
            sb.AppendLine(TextSVGWrap(cx, y + h / 2 + 1, txt, txtColor, w - 20));
        }

        private void DessineLosange(StringBuilder sb, int cx, int y, int w, int h, string txt, string fill, string txtColor)
        {
            int x = cx - w / 2;
            string pts = $"{cx},{y} {x+w},{y+h/2} {cx},{y+h} {x},{y+h/2}";
            sb.AppendLine($"<polygon points='{pts}' fill='{fill}' stroke='#fff' stroke-width='1.5'/>");
            sb.AppendLine(TextSVGWrap(cx, y + h / 2 + 1, txt, txtColor, w - 40));
        }

        private void DessineRectangleFin(StringBuilder sb, int cx, int y, int w, int h, string txt)
        {
            int x = cx - w / 2;
            sb.AppendLine($"<rect x='{x}' y='{y}' width='{w}' height='{h}' rx='2' fill='#374151' stroke='#9ca3af' stroke-width='1' stroke-dasharray='3,2'/>");
            sb.AppendLine($"<text x='{cx}' y='{y + h/2 + 4}' text-anchor='middle' fill='#9ca3af' font-size='10'>{EscapeXml(txt)}</text>");
        }

        private void DessineFleche(StringBuilder sb, int x1, int y1, int x2, int y2)
        {
            sb.AppendLine($"<line x1='{x1}' y1='{y1}' x2='{x2}' y2='{y2 - 4}' " +
                          "stroke='#6ee7ff' stroke-width='1.5' marker-end='url(#arr)'/>");
        }

        private string TextSVG(int cx, int midY, string txt, string color, string weight = "normal")
            => $"<text x='{cx}' y='{midY + 4}' text-anchor='middle' fill='{color}' font-weight='{weight}'>{EscapeXml(Tronquer(txt, 30))}</text>";

        private string TextSVGWrap(int cx, int midY, string txt, string color, int maxWidth)
        {
            // Limiter à 2 lignes si long
            string safe = EscapeXml(Tronquer(txt, 44));
            if (txt.Length <= 26)
                return $"<text x='{cx}' y='{midY + 4}' text-anchor='middle' fill='{color}'>{safe}</text>";

            string l1 = EscapeXml(Tronquer(txt, 26));
            string l2 = EscapeXml(txt.Length > 26 ? Tronquer(txt.Substring(26), 22) : "");
            return $"<text x='{cx}' y='{midY - 4}' text-anchor='middle' fill='{color}'>{l1}</text>" +
                   $"<text x='{cx}' y='{midY + 10}' text-anchor='middle' fill='{color}' font-size='10'>{l2}</text>";
        }

        private static string EscapeXml(string s)
            => s.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;");

        private static string Tronquer(string s, int max)
            => s.Length <= max ? s : s.Substring(0, max - 1) + "…";

        // ── Analyse ───────────────────────────────────────────────────────────
        private enum TypeNoeud { DebutFin, Traitement, EntreeSortie, Decision, Sinon, FinBloc, BouclePour, BoucleTantQue }

        private class Noeud { public TypeNoeud Type; public string Texte; }

        private List<Noeud> AnalyserCode(string code)
        {
            var result = new List<Noeud>();
            var lines = Regex.Split(code, @"\r?\n");
            bool debutVu = false;

            foreach (var raw in lines)
            {
                string l = raw.Trim();
                if (string.IsNullOrEmpty(l) || l.StartsWith("//")) continue;

                // Ignorer variables, déclarations de type, mots de structure
                if (Regex.IsMatch(l, @"^(Variables|DebutFonction|DebutProcedure|FinFonction|FinProcedure)\b", RegexOptions.IgnoreCase)) continue;
                if (Regex.IsMatch(l, @"^\w+\s*:\s*(entier|reel|chaine|booleen|caractere|tableau)\b", RegexOptions.IgnoreCase)) continue;
                if (Regex.IsMatch(l, @"^Fonction\s+", RegexOptions.IgnoreCase)) continue;
                if (Regex.IsMatch(l, @"^Procedure\s+", RegexOptions.IgnoreCase)) continue;

                // DEBUT / FIN
                if (Regex.IsMatch(l, @"^Algorithme\b", RegexOptions.IgnoreCase)) continue;
                if (Regex.IsMatch(l, @"^Debut$", RegexOptions.IgnoreCase))
                {
                    if (!debutVu) { result.Add(new Noeud { Type = TypeNoeud.DebutFin, Texte = "DÉBUT" }); debutVu = true; }
                    continue;
                }
                if (Regex.IsMatch(l, @"^Fin$", RegexOptions.IgnoreCase))
                {
                    result.Add(new Noeud { Type = TypeNoeud.DebutFin, Texte = "FIN" });
                    break;
                }

                // SI
                if (Regex.IsMatch(l, @"^Si\b.+Alors\s*$", RegexOptions.IgnoreCase))
                {
                    string cond = Regex.Replace(l, @"^Si\s+|Alors\s*$", "", RegexOptions.IgnoreCase).Trim();
                    result.Add(new Noeud { Type = TypeNoeud.Decision, Texte = cond });
                    continue;
                }
                if (Regex.IsMatch(l, @"^Sinon$", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.Sinon, Texte = "SINON" }); continue; }
                if (Regex.IsMatch(l, @"^FinSi$", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.FinBloc, Texte = "FIN SI" }); continue; }

                // POUR
                if (Regex.IsMatch(l, @"^Pour\b.+Faire\s*$", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.BouclePour, Texte = l }); continue; }
                if (Regex.IsMatch(l, @"^FinPour$", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.FinBloc, Texte = "↩ FIN POUR" }); continue; }

                // TANT QUE
                if (Regex.IsMatch(l, @"^Tant\s*que\b", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.BoucleTantQue, Texte = l }); continue; }
                if (Regex.IsMatch(l, @"^FinTantQue$", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.FinBloc, Texte = "↩ FIN TQ" }); continue; }

                // RÉPÉTER
                if (Regex.IsMatch(l, @"^Repeter$", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.BoucleTantQue, Texte = "RÉPÉTER" }); continue; }
                if (Regex.IsMatch(l, @"^Jusqu", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.FinBloc, Texte = "↩ " + l }); continue; }

                // ECRIRE / LIRE → E/S
                if (Regex.IsMatch(l, @"^(Ecrire|Lire)\s*\(", RegexOptions.IgnoreCase))
                { result.Add(new Noeud { Type = TypeNoeud.EntreeSortie, Texte = l }); continue; }

                // AFFECTATION ou APPEL
                if (Regex.IsMatch(l, @"<-|^\w+\s*\("))
                { result.Add(new Noeud { Type = TypeNoeud.Traitement, Texte = l }); continue; }
            }

            if (!debutVu && result.Count > 0)
                result.Insert(0, new Noeud { Type = TypeNoeud.DebutFin, Texte = "DÉBUT" });

            return result;
        }

        // ── Sauvegarde SVG ────────────────────────────────────────────────────
        private void BtnSauvegarder_Click(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog { Filter = "SVG (*.svg)|*.svg", DefaultExt = "svg", FileName = "algorigramme" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(dlg.FileName, _svgContent, Encoding.UTF8);
                    MessageBox.Show("Algorigramme exporté : " + dlg.FileName, "Export SVG",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        // ── Helpers UI ────────────────────────────────────────────────────────
        private static Button CreerBouton(string txt, int left, int width = 36)
        {
            return new Button
            {
                Text = txt, Left = left, Top = 7,
                Width = width, Height = 30,
                BackColor = Color.FromArgb(55, 65, 95),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f)
            };
        }
    }
}
