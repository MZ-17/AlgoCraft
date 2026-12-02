using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Syntaxe;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Rendering;

namespace AlgoCraft.Mac
{
    /// <summary>
    /// Version 5.1 — exécution pas à pas sur Mac, avec les mêmes onglets pédagogiques que sous Windows :
    /// Variables (inspecteur), Mémoire (un cadre par appel, « copie » / « → original »), Tableaux (case lue en bleu,
    /// écrite en orange), Appels (arbre de la récursivité). Retour en arrière (⇧F10) par rejeu : l'algorithme est
    /// relancé avec les mêmes saisies et le même hasard, et s'arrête une instruction plus tôt.
    /// </summary>
    public sealed class FenetrePasAPasMac : Window
    {
        // ── État partagé avec le fil d'exécution ─────────────────────────
        private sealed class Instantane
        {
            public int Etape, Ligne;
            public IReadOnlyList<CadreObserve> Pile;
            public string Appels;
            public List<AccesTableau> Acces;
        }

        private readonly Programme _programme;
        private readonly string _code, _dossier;
        private readonly bool _anglais;
        private readonly Palette _p;
        private readonly int _graine = Rejeu.NouvelleGraine();
        private readonly List<string> _saisies = new List<string>();
        private readonly string _retourImpossible;

        private Thread _fil;
        private CancellationTokenSource _annulation;
        private SemaphoreSlim _continuer;
        private volatile int _cible;          // étape où s'arrêter (int.MaxValue : jusqu'au bout)
        private int _etape;                   // compteur d'instructions du fil courant
        private int _generation;              // invalide les messages d'une exécution abandonnée
        private List<AccesTableau> _accesDepuisPause = new List<AccesTableau>();
        private SemaphoreSlim _reponseSaisie;
        private string _saisie;
        private bool _enPause, _termine;
        private Instantane _dernier;
        private EntreeSortieRejeu _esCourant;

        // ── Interface ────────────────────────────────────────────────────
        private readonly TextEditor _vueCode = new TextEditor { IsReadOnly = true, ShowLineNumbers = true };
        private readonly LigneCourante _surlignage = new LigneCourante();
        private readonly StackPanel _variables = new StackPanel { Spacing = 2 }, _memoire = new StackPanel { Spacing = 10 }, _tableaux = new StackPanel { Spacing = 14 };
        private readonly TextBlock _appels = new TextBlock { FontFamily = new FontFamily("Menlo, SF Mono, Consolas, monospace"), FontSize = 13 };
        private readonly TextBox _console = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Menlo, SF Mono, Consolas, monospace") };
        private readonly TextBox _saisieBox = new TextBox { IsEnabled = false };
        private readonly TextBlock _etat = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
        private readonly Button _btnPrecedent = new Button(), _btnSuivant = new Button(), _btnContinuer = new Button(), _btnArreter = new Button();
        private string T(string fr, string en) => _anglais ? en : fr;

        public FenetrePasAPasMac(Programme programme, string code, string chemin, bool anglais, Palette p)
        {
            _programme = programme; _code = code; _anglais = anglais; _p = p;
            _dossier = chemin == null ? null : Path.GetDirectoryName(Path.GetFullPath(chemin));
            _retourImpossible = Rejeu.Impossible(programme, anglais);
            Title = T("AlgoCraft — Exécution pas à pas", "AlgoCraft — Step-by-step execution");
            Width = 1240; Height = 800; MinWidth = 760; MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Palette.B(p.Fond);
            RequestedThemeVariant = p.Sombre ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
            Construire();
            Opened += (s, e) => Demarrer(1);
            Closing += (s, e) => Abandonner();
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.F10 && e.KeyModifiers.HasFlag(KeyModifiers.Shift)) { Precedent(); e.Handled = true; }
                else if (e.Key == Key.F10) { Suivant(); e.Handled = true; }
                else if (e.Key == Key.F5) { Continuer(); e.Handled = true; }
                else if (e.Key == Key.Escape) Close();
            };
        }

        // ══════════════════════════════════════════════════════════════════
        // Construction de la fenêtre
        // ══════════════════════════════════════════════════════════════════

        private void Construire()
        {
            _vueCode.Text = _code;
            _vueCode.FontFamily = new FontFamily("Menlo, SF Mono, Monaco, Cascadia Mono, Consolas, monospace");
            _vueCode.FontSize = 14;
            _vueCode.Background = Palette.B(_p.EditeurFond);
            _vueCode.Foreground = Palette.B(_p.EditeurTexte);
            _vueCode.LineNumbersForeground = Palette.B(_p.NumerosLignes);
            _vueCode.SyntaxHighlighting = Coloration.Definition(_p);
            _surlignage.Couleur = Color.FromArgb(70, _p.Accent.R, _p.Accent.G, _p.Accent.B);
            _vueCode.TextArea.TextView.BackgroundRenderers.Add(_surlignage);

            Button B(Button b, string texte, string bulle, Action a, bool accent = false)
            {
                b.Content = texte; ToolTip.SetTip(b, bulle); b.Click += (s, e) => a();
                if (accent) b.Classes.Add("accent");
                return b;
            }
            var barre = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(12, 8) };
            barre.Children.Add(B(_btnPrecedent, T("◀ Précédent", "◀ Back"), T("Étape précédente (⇧F10)", "Previous step (⇧F10)"), Precedent));
            barre.Children.Add(B(_btnSuivant, T("Suivant ▶", "Next ▶"), T("Ligne suivante (F10)", "Next line (F10)"), Suivant, true));
            barre.Children.Add(B(_btnContinuer, T("Continuer ⏭", "Continue ⏭"), T("Jusqu'à la fin (F5)", "To the end (F5)"), Continuer));
            barre.Children.Add(B(_btnArreter, T("Arrêter ■", "Stop ■"), T("Arrêter l'exécution", "Stop the run"), () => { Abandonner(); FinExecution(T("Exécution arrêtée.", "Run stopped.")); }));
            barre.Children.Add(_etat);
            if (_retourImpossible != null) ToolTip.SetTip(_btnPrecedent, _retourImpossible);
            var cadreBarre = new Border { Child = barre, Background = Palette.B(_p.FondBarre), BorderBrush = Palette.B(_p.Bordure), BorderThickness = new Thickness(0, 0, 0, 1) };

            ScrollViewer Defil(Control c) => new ScrollViewer { Content = new Border { Child = c, Padding = new Thickness(14) } };
            var onglets = new TabControl { Background = Palette.B(_p.FondPanneau) };
            onglets.Items.Add(new TabItem { Header = T("Variables", "Variables"), Content = Defil(_variables) });
            onglets.Items.Add(new TabItem { Header = T("Mémoire", "Memory"), Content = Defil(_memoire) });
            onglets.Items.Add(new TabItem { Header = T("Tableaux", "Arrays"), Content = Defil(_tableaux) });
            onglets.Items.Add(new TabItem { Header = T("Appels", "Calls"), Content = Defil(_appels) });

            _console.Background = Palette.B(_p.EditeurFond);
            _console.Foreground = Palette.B(_p.EditeurTexte);
            _saisieBox.Watermark = T("Saisie (quand l'algorithme la demande) puis Entrée", "Input (when the algorithm asks) then Enter");
            _saisieBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) { ValiderSaisie(); e.Handled = true; } };
            var bas = new DockPanel();
            DockPanel.SetDock(_saisieBox, Dock.Bottom);
            bas.Children.Add(_saisieBox);
            bas.Children.Add(_console);

            var grille = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,4,2*"), RowDefinitions = new RowDefinitions("Auto,*,4,180") };
            Grid.SetColumnSpan(cadreBarre, 3);
            grille.Children.Add(cadreBarre);
            Grid.SetRow(_vueCode, 1); grille.Children.Add(_vueCode);
            var sep = new GridSplitter { Background = Palette.B(_p.Bordure) }; Grid.SetRow(sep, 1); Grid.SetColumn(sep, 1); grille.Children.Add(sep);
            Grid.SetRow(onglets, 1); Grid.SetColumn(onglets, 2); grille.Children.Add(onglets);
            var sepH = new GridSplitter { Background = Palette.B(_p.Bordure), ResizeDirection = GridResizeDirection.Rows }; Grid.SetRow(sepH, 2); Grid.SetColumnSpan(sepH, 3); grille.Children.Add(sepH);
            Grid.SetRow(bas, 3); Grid.SetColumnSpan(bas, 3); grille.Children.Add(bas);
            Content = grille;
            MajBoutons();
        }

        /// <summary>Surligne la ligne en cours dans la vue du code.</summary>
        private sealed class LigneCourante : IBackgroundRenderer
        {
            public int Ligne;
            public Color Couleur;
            public KnownLayer Layer => KnownLayer.Background;
            public void Draw(TextView textView, DrawingContext dc)
            {
                if (Ligne <= 0 || textView.Document == null || Ligne > textView.Document.LineCount) return;
                var l = textView.Document.GetLineByNumber(Ligne);
                foreach (var r in BackgroundGeometryBuilder.GetRectsForSegment(textView, l, true))
                    dc.FillRectangle(new SolidColorBrush(Couleur), new Rect(0, r.Top, textView.Bounds.Width, r.Height));
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // Exécution sur un fil séparé, arrêtée avant chaque instruction
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Lance (ou relance) l'algorithme et s'arrête à l'étape <paramref name="cible"/>.</summary>
        private void Demarrer(int cible)
        {
            Abandonner();
            int generation = ++_generation;
            _cible = Math.Max(1, cible);
            _etape = 0;
            _termine = false;
            _accesDepuisPause = new List<AccesTableau>();
            _console.Text = "";
            _annulation = new CancellationTokenSource();
            _continuer = new SemaphoreSlim(0);
            var continuer = _continuer;
            var annulation = _annulation;
            var es = new EntreeSortieRejeu(new EntreeSortiePasAPas(this, generation), new List<string>(_saisies));
            _esCourant = es;
            var moteur = new MoteurExecution(_programme, es)
            {
                Annulation = annulation.Token,
                AfficherSaisies = true,
                Anglais = _anglais,
                ObserverAppels = true,
                Hasard = new Random(_graine),
                DossierFichiers = _dossier,
            };
            moteur.SurAccesTableau = a => { lock (_accesDepuisPause) _accesDepuisPause.Add(a); };
            moteur.AvantInstruction = instr =>
            {
                if (instr is Bloc) return;
                _etape++;
                if (_etape < _cible) return;
                List<AccesTableau> acces;
                lock (_accesDepuisPause) { acces = _accesDepuisPause.ToList(); _accesDepuisPause.Clear(); }
                var inst = new Instantane
                {
                    Etape = _etape, Ligne = instr.Position.Ligne, Pile = moteur.PileAppels(),
                    Appels = moteur.ArbreAppels?.EnTexte() ?? "", Acces = acces
                };
                Dispatcher.UIThread.Post(() => { if (generation == _generation) Afficher(inst); });
                continuer.Wait();
                annulation.Token.ThrowIfCancellationRequested();
            };
            _fil = new Thread(() =>
            {
                string fin;
                try
                {
                    moteur.Executer();
                    fin = T("Exécution terminée.", "Run finished.");
                }
                catch (OperationCanceledException) { return; }
                catch (ErreurAlgo ex) { fin = T($"Erreur ligne {ex.Diagnostic.Ligne} : ", $"Error line {ex.Diagnostic.Ligne}: ") + ex.Diagnostic.Message; }
                catch (Exception ex) { fin = T("Erreur inattendue : ", "Unexpected error: ") + ex.Message; }
                var saisies = es.Saisies.ToList();
                Dispatcher.UIThread.Post(() =>
                {
                    if (generation != _generation) return;
                    _saisies.Clear(); _saisies.AddRange(saisies);
                    FinExecution(fin);
                });
            }, 64 * 1024 * 1024) { IsBackground = true, Name = "Pas à pas" };
            _enPause = false;
            _etat.Text = T("Exécution…", "Running…");
            MajBoutons();
            _fil.Start();
        }

        /// <summary>Arrête proprement l'exécution en cours (fil bloqué sur une pause ou une saisie).</summary>
        private void Abandonner()
        {
            if (_fil == null) return;
            _generation++;
            _annulation?.Cancel();
            _continuer?.Release();
            _reponseSaisie?.Release();
            _fil = null;
        }

        private void Suivant()
        {
            if (!_enPause || _termine) return;
            _cible = _etape + 1;
            Reprendre();
        }

        private void Continuer()
        {
            if (!_enPause || _termine) return;
            _cible = int.MaxValue;
            Reprendre();
        }

        private void Reprendre()
        {
            _enPause = false;
            _etat.Text = T("Exécution…", "Running…");
            MajBoutons();
            _continuer.Release();
        }

        /// <summary>Retour en arrière : relance avec les mêmes saisies et le même hasard, une étape plus tôt.</summary>
        private void Precedent()
        {
            if (_retourImpossible != null || _dernier == null || _dernier.Etape <= 1) return;
            int cible = _dernier.Etape - 1;
            // Les saisies déjà faites pendant cette exécution seront rejouées dans le même ordre
            if (_esCourant != null) { _saisies.Clear(); _saisies.AddRange(_esCourant.Saisies); }
            Demarrer(cible);
        }

        private void FinExecution(string message)
        {
            _termine = true;
            _enPause = false;
            _surlignage.Ligne = 0;
            _vueCode.TextArea.TextView.InvalidateLayer(KnownLayer.Background);
            _console.Text += (string.IsNullOrEmpty(_console.Text) || _console.Text.EndsWith("\n") ? "" : "\n") + "— " + message + "\n";
            _etat.Text = message;
            _saisieBox.IsEnabled = false;
            MajBoutons();
        }

        private void MajBoutons()
        {
            _btnSuivant.IsEnabled = _enPause && !_termine;
            _btnContinuer.IsEnabled = _enPause && !_termine;
            _btnPrecedent.IsEnabled = _retourImpossible == null && _dernier != null && _dernier.Etape > 1;
            _btnArreter.IsEnabled = _fil != null && !_termine;
        }

        // ══════════════════════════════════════════════════════════════════
        // Affichage d'un arrêt
        // ══════════════════════════════════════════════════════════════════

        private void Afficher(Instantane inst)
        {
            _dernier = inst;
            _enPause = true;
            _surlignage.Ligne = inst.Ligne;
            _vueCode.TextArea.TextView.InvalidateLayer(KnownLayer.Background);
            if (inst.Ligne > 0 && inst.Ligne <= _vueCode.Document.LineCount) _vueCode.ScrollToLine(inst.Ligne);
            _etat.Text = T($"Étape {inst.Etape} · ligne {inst.Ligne}", $"Step {inst.Etape} · line {inst.Ligne}");
            AfficherVariables(inst);
            AfficherMemoire(inst);
            AfficherTableaux(inst);
            _appels.Text = string.IsNullOrWhiteSpace(inst.Appels) ? T("Aucun appel de fonction ou de procédure pour l'instant.", "No function or procedure call yet.") : inst.Appels;
            _appels.Foreground = Palette.B(_p.Texte);
            MajBoutons();
        }

        private TextBlock Texte(string t, IBrush couleur = null, double taille = 13, FontWeight poids = FontWeight.Normal) =>
            new TextBlock { Text = t, Foreground = couleur ?? Palette.B(_p.Texte), FontSize = taille, FontWeight = poids, TextWrapping = TextWrapping.Wrap };

        private string Mode(VariableObservee v) => v.Mode switch
        {
            ModeVariable.ParValeur => T("copie", "copy"),
            ModeVariable.ParReference => "→ " + v.Cible,
            ModeVariable.Globale => T("globale", "global"),
            _ => T("locale", "local")
        };

        private void AfficherVariables(Instantane inst)
        {
            _variables.Children.Clear();
            var cadre = inst.Pile?.LastOrDefault();
            if (cadre == null) return;
            _variables.Children.Add(Texte(cadre.Routine ?? T("Programme principal", "Main program"), Palette.B(_p.Accent), 14, FontWeight.SemiBold));
            foreach (var v in cadre.Variables)
            {
                var ligne = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 3) };
                var nom = Texte($"{v.Nom} : {v.Type}", Palette.B(_p.TexteSecondaire));
                nom.MinWidth = 150;
                var val = Texte(v.Valeur ?? "", Palette.B(_p.Texte), 13, FontWeight.SemiBold);
                val.FontFamily = new FontFamily("Menlo, SF Mono, Consolas, monospace");
                Grid.SetColumn(val, 1);
                ligne.Children.Add(nom); ligne.Children.Add(val);
                _variables.Children.Add(ligne);
            }
        }

        private void AfficherMemoire(Instantane inst)
        {
            _memoire.Children.Clear();
            if (inst.Pile == null) return;
            _memoire.Children.Add(Texte(T("Pile d'appels (le plus récent en bas)", "Call stack (most recent at the bottom)"), Palette.B(_p.TexteSecondaire), 12));
            foreach (var c in inst.Pile)
            {
                var sp = new StackPanel { Spacing = 3 };
                sp.Children.Add(Texte((c.Routine ?? T("Programme principal", "Main program")) + (c.LigneAppel > 0 ? T($"   (appelé ligne {c.LigneAppel})", $"   (called at line {c.LigneAppel})") : ""),
                    Palette.B(_p.Accent), 13.5, FontWeight.SemiBold));
                foreach (var v in c.Variables)
                {
                    var ligne = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
                    ligne.Children.Add(Texte(v.Nom + " = " + v.Valeur, Palette.B(_p.Texte)));
                    var badge = new Border
                    {
                        Background = Palette.B(v.Mode == ModeVariable.ParReference ? _p.Accent : _p.FondSurvol),
                        CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 1),
                        Child = Texte(Mode(v), Palette.B(v.Mode == ModeVariable.ParReference ? _p.Fond : _p.TexteSecondaire), 11.5)
                    };
                    ligne.Children.Add(badge);
                    sp.Children.Add(ligne);
                }
                _memoire.Children.Add(new Border
                {
                    Child = sp, Padding = new Thickness(12, 10), CornerRadius = new CornerRadius(8),
                    BorderBrush = Palette.B(_p.Bordure), BorderThickness = new Thickness(1), Background = Palette.B(_p.Fond)
                });
            }
        }

        private void AfficherTableaux(Instantane inst)
        {
            _tableaux.Children.Clear();
            var cadre = inst.Pile?.LastOrDefault();
            var tableaux = (inst.Pile ?? Array.Empty<CadreObserve>()).SelectMany(c => c.Variables).Where(v => v.Brute is TableauValeur)
                .GroupBy(v => v.Brute).Select(g => g.Last()).ToList();
            if (tableaux.Count == 0) { _tableaux.Children.Add(Texte(T("Aucun tableau pour l'instant.", "No array yet."), Palette.B(_p.TexteSecondaire))); return; }
            var lus = inst.Acces.Where(a => !a.Ecriture).ToList();
            var ecrits = inst.Acces.Where(a => a.Ecriture).ToList();
            var bleu = Color.Parse("#3B82F6");
            var orange = Color.Parse("#E07B22");
            _tableaux.Children.Add(Texte(T("Bleu : case lue · orange : case écrite (depuis l'étape précédente)", "Blue: cell read · orange: cell written (since the previous step)"), Palette.B(_p.TexteSecondaire), 12));
            foreach (var v in tableaux)
            {
                var t = (TableauValeur)v.Brute;
                var sp = new StackPanel { Spacing = 6 };
                sp.Children.Add(Texte($"{v.Nom}  ({string.Join(" × ", t.Tailles)})", Palette.B(_p.Texte), 13, FontWeight.SemiBold));
                int colonnes = t.Tailles.Length >= 2 ? t.Tailles[t.Tailles.Length - 1] : Math.Max(1, t.Cases.Length);
                var grille = new WrapPanel { Orientation = Orientation.Horizontal, MaxWidth = Math.Max(200, colonnes * 62 + 4) };
                for (int i = 0; i < t.Cases.Length && i < 400; i++)
                {
                    bool lu = lus.Any(a => a.Tableau == t && a.Rang == i), ecrit = ecrits.Any(a => a.Tableau == t && a.Rang == i);
                    var fond = ecrit ? Color.FromArgb(70, orange.R, orange.G, orange.B) : lu ? Color.FromArgb(70, bleu.R, bleu.G, bleu.B) : _p.Fond;
                    var bord = ecrit ? orange : lu ? bleu : _p.Bordure;
                    var caseUi = new StackPanel { Width = 58 };
                    caseUi.Children.Add(new Border
                    {
                        Height = 34, Background = Palette.B(fond), BorderBrush = Palette.B(bord), BorderThickness = new Thickness(ecrit || lu ? 2 : 1), CornerRadius = new CornerRadius(4),
                        Child = new TextBlock { Text = Valeurs.Formater(t.Cases[i], _anglais), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Palette.B(_p.Texte), FontFamily = new FontFamily("Menlo, SF Mono, Consolas, monospace"), FontSize = 12.5 }
                    });
                    string indice = t.Tailles.Length >= 2 ? $"{i / colonnes},{i % colonnes}" : i.ToString();
                    caseUi.Children.Add(new TextBlock { Text = indice, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Palette.B(_p.TexteSecondaire) });
                    caseUi.Margin = new Thickness(0, 0, 4, 4);
                    grille.Children.Add(caseUi);
                }
                sp.Children.Add(grille);
                _tableaux.Children.Add(sp);
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // Entrées / sorties de l'algorithme (console de la fenêtre)
        // ══════════════════════════════════════════════════════════════════

        private void Ecrire(string texte, int generation)
        {
            if (generation != _generation) return;
            _console.Text += texte;
            _console.CaretIndex = _console.Text.Length;
        }

        private string Lire(DemandeLecture d, int generation)
        {
            var reponse = new SemaphoreSlim(0);
            _reponseSaisie = reponse;
            Dispatcher.UIThread.Post(() =>
            {
                if (generation != _generation) return;
                if (!string.IsNullOrEmpty(d.Refus)) Ecrire("⚠ " + d.Refus + "\n", generation);
                _saisieBox.Watermark = T($"Valeur pour « {d.Cible} » ({d.Type}) puis Entrée", $"Value for \"{d.Cible}\" ({d.Type}) then Enter");
                _saisieBox.IsEnabled = true;
                _etat.Text = T("Saisie attendue…", "Waiting for input…");
                _saisieBox.Focus();
            });
            reponse.Wait();
            return generation == _generation ? _saisie : null;
        }

        private void ValiderSaisie()
        {
            if (!_saisieBox.IsEnabled) return;
            _saisie = _saisieBox.Text ?? "";
            _saisieBox.Text = "";
            _saisieBox.IsEnabled = false;
            _reponseSaisie?.Release();
        }

        /// <summary>Pont entre l'interpréteur (fil d'exécution) et la console de la fenêtre.</summary>
        private sealed class EntreeSortiePasAPas : IEntreeSortie
        {
            private readonly FenetrePasAPasMac _f;
            private readonly int _generation;
            public EntreeSortiePasAPas(FenetrePasAPasMac f, int generation) { _f = f; _generation = generation; }
            public void Ecrire(string texte) => Dispatcher.UIThread.Post(() => _f.Ecrire(texte, _generation));
            public string Lire(DemandeLecture demande) => _f.Lire(demande, _generation);
            public void Pause() { }
            public void Dessiner(Trace trace) { }
        }
    }
}
