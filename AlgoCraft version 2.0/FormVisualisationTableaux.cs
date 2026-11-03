using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Visualiseur pas-à-pas des tableaux pour AlgoCraft.
    /// Supporte les déclarations inline et la section Variables,
    /// les boucles Pour/FinPour, les affectations scalaires et tableaux.
    /// </summary>
    public class FormVisualisationTableaux : Form
    {
        // ── Contrôles ─────────────────────────────────────────────────────────
        private RichTextBox      _rtbConsole;
        private FlowLayoutPanel  _pnlArrays;
        private Button           _btnNext, _btnPrev, _btnReset, _btnRunAll, _btnStop;
        private Label            _lblEtape;

        // ── Couleurs (thème AlgoCraft) ────────────────────────────────────────
        private static readonly Color FOND       = Color.FromArgb(24, 26, 36);
        private static readonly Color FOND_CLAIR = Color.FromArgb(35, 40, 54);
        private static readonly Color ACCENT     = Color.FromArgb(0, 200, 170);
        private static readonly Color OR         = Color.FromArgb(255, 210, 60);
        private static readonly Color TEXTE      = Color.FromArgb(220, 230, 245);
        private static readonly Color ROUGE      = Color.FromArgb(220, 60, 60);

        // ── État d'exécution ──────────────────────────────────────────────────
        private List<string>                _steps   = new List<string>();
        private int                         _step    = -1;
        private Dictionary<string, int>     _scalars = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, int[]>   _arrays  = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
        // taille déclarée pour la remise à zéro
        private Dictionary<string, int>     _arrayDeclaredSize = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // ── Timer pour RunAll ─────────────────────────────────────────────────
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();

        // ── Regex de structure (même ensemble que l'Interpreteur) ─────────────
        private static readonly Regex _rxStruct = new Regex(
            @"^(Variables|Algorithme|Debut|Fin\b|FinSi|FinPour|FinTantQue|FinStructure|" +
            @"DebutFonction|FinFonction|DebutProcedure|FinProcedure|Sinon|Alors|Faire|" +
            @"Structure\s+\w+|Fonction\s+|Procedure\s+)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // ── Déclarations : "nom : tableau[n] de type"  ou  "nom : type" ───────
        private static readonly Regex _rxDeclTab = new Regex(
            @"^(\w+)\s*:\s*tableau\s*\[\s*(\d+)\s*\]\s*(?:de|d')\s+\w+",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex _rxDeclVar = new Regex(
            @"^(\w+)\s*:\s*(entier|réel|reel|booléen|booleen|caractère|caractere|chaîne|chaine|string|int|float|bool|double|real)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // ─────────────────────────────────────────────────────────────────────
        public FormVisualisationTableaux(string code)
        {
            BuildUI();
            PrepareSteps(code);
            MettreAJourAffichage();
            _lblEtape.Text = "Prêt — cliquez sur Suivant ou Exécuter tout";
        }

        // ── Construction de l'interface ───────────────────────────────────────
        private void BuildUI()
        {
            this.Text          = "AlgoCraft — Visualisation des Tableaux";
            this.Size          = new Size(960, 680);
            this.MinimumSize   = new Size(700, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor     = FOND;
            this.ForeColor     = TEXTE;
            this.Font          = new Font("Segoe UI", 9f);

            // ── Barre de boutons ──────────────────────────────────────────
            var barre = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = FOND_CLAIR, Padding = new Padding(6) };

            _btnPrev   = Bouton("◀ Précédent",  Color.FromArgb(60, 80, 120),  Color.White);
            _btnNext   = Bouton("▶ Suivant",     ACCENT,                       Color.Black);
            _btnRunAll = Bouton("▶▶ Tout exécuter", Color.DodgerBlue,          Color.White);
            _btnStop   = Bouton("⬛ Stop",         ROUGE,                       Color.White);
            _btnReset  = Bouton("↺ Réinitialiser", Color.FromArgb(80, 80, 80), Color.White);
            _btnStop.Enabled = false;

            _lblEtape = new Label
            {
                AutoSize = true, ForeColor = OR,
                Font = new Font("Segoe UI Semibold", 9.5f),
                Text = "", Dock = DockStyle.None,
                Left = 530, Top = 14
            };

            int bx = 6;
            foreach (var b in new[] { _btnPrev, _btnNext, _btnRunAll, _btnStop, _btnReset })
            { b.Left = bx; b.Top = 8; bx += b.Width + 6; barre.Controls.Add(b); }
            barre.Controls.Add(_lblEtape);

            _btnPrev.Click   += (s, e) => StepBack();
            _btnNext.Click   += (s, e) => StepForward();
            _btnRunAll.Click += (s, e) => LancerRunAll();
            _btnStop.Click   += (s, e) => ArreterRunAll();
            _btnReset.Click  += (s, e) => Reset();

            // ── Zone des tableaux ─────────────────────────────────────────
            _pnlArrays = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = false, Height = 200,
                FlowDirection = FlowDirection.LeftToRight, WrapContents = true,
                Padding = new Padding(8), BackColor = FOND_CLAIR,
                AutoScroll = true
            };

            // ── Console de sortie ─────────────────────────────────────────
            _rtbConsole = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true,
                BackColor = Color.FromArgb(15, 17, 25),
                ForeColor = Color.FromArgb(0, 230, 150),
                Font = new Font("Consolas", 10f), BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            var labelConsole = new Label
            {
                Text = "Journal d'exécution", Dock = DockStyle.Top, Height = 22,
                BackColor = Color.FromArgb(30, 35, 50), ForeColor = Color.FromArgb(140, 170, 210),
                Font = new Font("Segoe UI Semibold", 8.5f),
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0)
            };
            var labelArrays = new Label
            {
                Text = "État des tableaux", Dock = DockStyle.Top, Height = 22,
                BackColor = Color.FromArgb(30, 35, 50), ForeColor = Color.FromArgb(140, 170, 210),
                Font = new Font("Segoe UI Semibold", 8.5f),
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0)
            };

            // Ordre d'ajout : Fill en dernier
            this.Controls.Add(_rtbConsole);
            this.Controls.Add(labelConsole);
            this.Controls.Add(_pnlArrays);
            this.Controls.Add(labelArrays);
            this.Controls.Add(barre);

            // ── Timer ─────────────────────────────────────────────────────
            _timer.Interval = 150;
            _timer.Tick += (s, e) =>
            {
                if (_step + 1 < _steps.Count)
                {
                    StepForward();
                }
                else
                {
                    ArreterRunAll();
                }
            };
        }

        private Button Bouton(string texte, Color fond, Color fore)
        {
            var b = new Button
            {
                Text = texte, Width = 120, Height = 34,
                BackColor = fond, ForeColor = fore,
                FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5f)
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        // ── Parsing du code ───────────────────────────────────────────────────
        private void PrepareSteps(string code)
        {
            var lines = Regex.Split(code ?? "", @"\r?\n")
                             .Select(l => l.Trim())
                             .Where(l => l.Length > 0 && !l.StartsWith("//"))
                             .ToList();

            // 1. Extraire les déclarations (tableau et scalaire)
            foreach (var l in lines)
            {
                var mTab = _rxDeclTab.Match(l);
                if (mTab.Success)
                {
                    string nom  = mTab.Groups[1].Value;
                    int    size = int.Parse(mTab.Groups[2].Value);
                    // tableaux 1-basés : on stocke size+1 éléments, indice 0 ignoré
                    _arrays[nom]             = new int[size + 1];
                    _arrayDeclaredSize[nom]  = size;
                    continue;
                }
                var mVar = _rxDeclVar.Match(l);
                if (mVar.Success && !l.Contains("<-"))
                    _scalars[mVar.Groups[1].Value] = 0;
            }

            // 2. Extraire les lignes exécutables (corps)
            var corps = new List<string>();
            foreach (var l in lines)
            {
                // ignorer mots-clés structurels et déclarations pures
                if (_rxStruct.IsMatch(l))          continue;
                if (_rxDeclTab.IsMatch(l))          continue;
                if (_rxDeclVar.IsMatch(l) && !l.Contains("<-")) continue;
                corps.Add(l);
            }

            // 3. Développer les boucles Pour
            _steps = new List<string>();
            ExpanderLignes(corps, _steps);
        }

        private void ExpanderLignes(List<string> lignes, List<string> sortie)
        {
            var rxPour = new Regex(
                @"^Pour\s+(\w+)\s+allant\s+de\s+(.+?)\s+[àa]\s+(.+?)\s+Faire$",
                RegexOptions.IgnoreCase);

            for (int i = 0; i < lignes.Count; i++)
            {
                var mPour = rxPour.Match(lignes[i]);
                if (mPour.Success)
                {
                    string var  = mPour.Groups[1].Value;
                    int    from = EvalInt(mPour.Groups[2].Value.Trim());
                    int    to   = EvalInt(mPour.Groups[3].Value.Trim());

                    // Trouver FinPour correspondant
                    int depth = 1, j = i + 1;
                    var corps = new List<string>();
                    while (j < lignes.Count && depth > 0)
                    {
                        if (Regex.IsMatch(lignes[j], @"^Pour\b", RegexOptions.IgnoreCase)) depth++;
                        if (Regex.IsMatch(lignes[j], @"^FinPour$", RegexOptions.IgnoreCase)) { depth--; if (depth == 0) break; }
                        if (depth > 0) corps.Add(lignes[j]);
                        j++;
                    }

                    if (!_scalars.ContainsKey(var)) _scalars[var] = 0;
                    for (int v = from; v <= to; v++)
                    {
                        _scalars[var] = v;
                        ExpanderLignes(corps, sortie);
                    }

                    i = j;
                    continue;
                }

                // Ignorer TantQue, Si, etc. (pas encore supportés — on les ignore)
                if (Regex.IsMatch(lignes[i], @"^(TantQue|Si\b|SinonSi|Sinon|FinSi|FinTantQue|Alors|Faire)\b", RegexOptions.IgnoreCase))
                    continue;

                sortie.Add(lignes[i]);
            }
        }

        // ── Évaluation d'expressions entières simples ────────────────────────
        private int EvalInt(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return 0;

            // Remplacer les accès tableau : nom[idx]
            expr = Regex.Replace(expr, @"(\w+)\s*\[([^\]]+)\]", m =>
            {
                string nom = m.Groups[1].Value;
                int    idx = EvalInt(m.Groups[2].Value);
                if (_arrays.ContainsKey(nom) && idx >= 0 && idx < _arrays[nom].Length)
                    return _arrays[nom][idx].ToString();
                return "0";
            });

            // Remplacer les variables scalaires (mots entiers seulement)
            foreach (var kv in _scalars)
                expr = Regex.Replace(expr, $@"\b{Regex.Escape(kv.Key)}\b", kv.Value.ToString(), RegexOptions.IgnoreCase);

            try
            {
                var obj = new System.Data.DataTable().Compute(expr, "");
                return Convert.ToInt32(obj);
            }
            catch
            {
                int.TryParse(expr.Trim(), out int v);
                return v;
            }
        }

        // ── Application d'une instruction ─────────────────────────────────────
        private void AppliquerInstruction(string instr)
        {
            // Affectation tableau : nom[idx] <- expr
            var mArrAff = Regex.Match(instr, @"^(\w+)\s*\[([^\]]+)\]\s*<-\s*(.+)$");
            if (mArrAff.Success)
            {
                string nom = mArrAff.Groups[1].Value;
                int    idx = EvalInt(mArrAff.Groups[2].Value);
                int    val = EvalInt(mArrAff.Groups[3].Value);
                if (_arrays.ContainsKey(nom) && idx >= 0 && idx < _arrays[nom].Length)
                {
                    _arrays[nom][idx] = val;
                    Log($"{nom}[{idx}] ← {val}", ACCENT);
                }
                return;
            }

            // Affectation scalaire : nom <- expr
            var mAff = Regex.Match(instr, @"^(\w+)\s*<-\s*(.+)$");
            if (mAff.Success)
            {
                string nom = mAff.Groups[1].Value;
                int    val = EvalInt(mAff.Groups[2].Value);
                _scalars[nom] = val;
                Log($"{nom} ← {val}", TEXTE);
                return;
            }

            // Ecrire(...)
            var mEcr = Regex.Match(instr, @"^Ecrire\s*\((.+)\)$", RegexOptions.IgnoreCase);
            if (mEcr.Success)
            {
                var parties = Regex.Matches(mEcr.Groups[1].Value, "\"[^\"]*\"|[^,]+")
                                   .Cast<Match>().Select(m => m.Value.Trim());
                string sortie = string.Join("", parties.Select(p =>
                    p.StartsWith("\"") ? p.Trim('"') : EvalInt(p).ToString()));
                Log("→ " + sortie, OR);
                return;
            }

            // Lire(...) — simulé par InputBox sur le thread UI
            var mLire = Regex.Match(instr, @"^Lire\s*\((\w+)\)$", RegexOptions.IgnoreCase);
            if (mLire.Success)
            {
                string nom = mLire.Groups[1].Value;
                string saisie = Microsoft.VisualBasic.Interaction.InputBox(
                    $"Entrez la valeur de {nom} :", "Lire", "0");
                if (!int.TryParse(saisie, out int val)) val = 0;
                _scalars[nom] = val;
                Log($"Lire {nom} → {val}", Color.FromArgb(180, 220, 180));
                return;
            }
        }

        private void Log(string message, Color couleur)
        {
            _rtbConsole.SelectionColor = couleur;
            _rtbConsole.AppendText(message + "\n");
            _rtbConsole.ScrollToCaret();
        }

        // ── Navigation ────────────────────────────────────────────────────────
        private void StepForward()
        {
            if (_step + 1 >= _steps.Count) return;
            _step++;
            AppliquerInstruction(_steps[_step]);
            MettreAJourAffichage();
            _lblEtape.Text = $"Étape {_step + 1} / {_steps.Count}";
        }

        private void StepBack()
        {
            if (_step <= 0) { Reset(); return; }
            int cible = _step - 1;
            // Réinitialiser et rejouer jusqu'à la cible
            ReinitialiserEtat();
            _rtbConsole.Clear();
            for (int i = 0; i <= cible; i++)
            {
                AppliquerInstruction(_steps[i]);
                _step = i;
            }
            MettreAJourAffichage();
            _lblEtape.Text = $"Étape {_step + 1} / {_steps.Count}";
        }

        private void Reset()
        {
            ArreterRunAll();
            ReinitialiserEtat();
            _rtbConsole.Clear();
            MettreAJourAffichage();
            _lblEtape.Text = _steps.Count == 0
                ? "Aucune étape détectée — vérifiez votre algorithme"
                : "Réinitialisé — prêt";
        }

        private void ReinitialiserEtat()
        {
            _step = -1;
            foreach (var k in _arrays.Keys.ToList())
                _arrays[k] = new int[_arrayDeclaredSize[k] + 1];
            foreach (var k in _scalars.Keys.ToList())
                _scalars[k] = 0;
        }

        private void LancerRunAll()
        {
            if (_step + 1 >= _steps.Count) Reset();

            _btnRunAll.Enabled = false;
            _btnStop.Enabled   = true;
            _btnNext.Enabled   = false;
            _btnPrev.Enabled   = false;
            _timer.Start();
        }

        private void ArreterRunAll()
        {
            _timer.Stop();

            _btnRunAll.Enabled = true;
            _btnStop.Enabled   = false;
            _btnNext.Enabled   = true;
            _btnPrev.Enabled   = true;
        }

        // ── Affichage des tableaux ─────────────────────────────────────────────
        private void MettreAJourAffichage()
        {
            _pnlArrays.Controls.Clear();

            if (_arrays.Count == 0)
            {
                var lbl = new Label
                {
                    Text = "Aucun tableau déclaré dans l'algorithme.",
                    ForeColor = Color.FromArgb(160, 160, 160),
                    AutoSize = true, Margin = new Padding(10)
                };
                _pnlArrays.Controls.Add(lbl);
                return;
            }

            foreach (var kv in _arrays)
            {
                int size = _arrayDeclaredSize[kv.Key];
                // Carte du tableau
                var carte = new Panel
                {
                    BorderStyle = BorderStyle.None,
                    BackColor   = Color.FromArgb(28, 33, 50),
                    Margin      = new Padding(6),
                    Padding     = new Padding(6),
                    AutoSize    = false,
                    Width       = Math.Max(140, size * 44 + 20),
                    Height      = 140
                };

                var lblNom = new Label
                {
                    Text      = kv.Key,
                    ForeColor = ACCENT,
                    Font      = new Font("Consolas", 10f, FontStyle.Bold),
                    Dock      = DockStyle.Top,
                    Height    = 22,
                    TextAlign = ContentAlignment.MiddleLeft
                };

                // Ligne d'index (1 à size)
                var pnlIndices = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.LeftToRight,
                    AutoSize = true, Dock = DockStyle.Top, Height = 22
                };
                // Ligne de valeurs
                var pnlValeurs = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.LeftToRight,
                    AutoSize = true, Dock = DockStyle.Top, Height = 36
                };

                for (int i = 1; i <= size; i++)
                {
                    int val = (i < kv.Value.Length) ? kv.Value[i] : 0;

                    var lblIdx = new Label
                    {
                        Text = i.ToString(), Width = 40, Height = 20,
                        TextAlign = ContentAlignment.MiddleCenter,
                        ForeColor = Color.FromArgb(130, 150, 180),
                        Font = new Font("Consolas", 8.5f),
                        Margin = new Padding(1)
                    };
                    var lblVal = new Label
                    {
                        Text = val.ToString(), Width = 40, Height = 32,
                        TextAlign = ContentAlignment.MiddleCenter,
                        BackColor = (val != 0) ? Color.FromArgb(0, 60, 50) : Color.FromArgb(40, 45, 60),
                        ForeColor = (val != 0) ? ACCENT : Color.FromArgb(100, 120, 150),
                        Font = new Font("Consolas", 10f, FontStyle.Bold),
                        BorderStyle = BorderStyle.FixedSingle,
                        Margin = new Padding(1)
                    };

                    pnlIndices.Controls.Add(lblIdx);
                    pnlValeurs.Controls.Add(lblVal);
                }

                carte.Controls.Add(pnlValeurs);
                carte.Controls.Add(pnlIndices);
                carte.Controls.Add(lblNom);
                _pnlArrays.Controls.Add(carte);
            }
        }
    }
}
