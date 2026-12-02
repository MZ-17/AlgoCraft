using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AlgoCraft.Core;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Generation;
using AlgoCraft.Core.Outils;
using AlgoCraft.Core.Semantique;
using AlgoCraft_version_2._0;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;

namespace AlgoCraft.Mac
{
    /// <summary>
    /// Fenêtre principale d'AlgoCraft pour macOS : même disposition que la version Windows (palette à gauche,
    /// éditeur au centre, traduction à droite, console et problèmes en bas), même langage et mêmes messages.
    /// </summary>
    public sealed partial class FenetrePrincipale : Window
    {
        private static readonly FontFamily PoliceIcones = new FontFamily("avares://AlgoCraft/Assets/Fonts#codicon");
        private static readonly FontFamily PoliceCode = new FontFamily("Menlo, SF Mono, Monaco, Cascadia Mono, Consolas, DejaVu Sans Mono, monospace");
        private static readonly string[] Langages = { "Python", "C", "C++", "C#", "Java", "JavaScript" };

        private readonly Reglages _reglages = Reglages.Charger();
        private Palette _p;
        private bool _anglais;

        // Éditeur et panneaux
        private readonly TextEditor _editeur = new TextEditor();
        private readonly TextEditor _traduction = new TextEditor();
        private readonly MarqueursErreurs _marqueurs = new MarqueursErreurs();
        private readonly TextBox _console = new TextBox();
        private readonly TextBox _saisie = new TextBox();
        private readonly Button _btnValiderSaisie = new Button();
        private readonly ListBox _problemes = new ListBox();
        private readonly PanneauDessin _dessin = new PanneauDessin();
        private readonly TabControl _ongletsBas = new TabControl();
        private readonly TabStrip _ongletsLangages = new TabStrip();
        private readonly TextBlock _etat = new TextBlock(), _position = new TextBlock(), _compteurs = new TextBlock(), _etatTraduction = new TextBlock();
        private readonly StackPanel _contenuPalette = new StackPanel { Spacing = 2 };
        private readonly TextBox _recherchePalette = new TextBox();
        private Button _btnExecuter, _btnArreter;
        private Border _barreEtat, _cadreBarre, _cadrePalette, _cadreTraduction, _cadreBas;

        // Fichier
        private string _chemin;
        private bool _modifie, _fermetureConfirmee, _chargement;

        // Analyse et exécution
        private readonly DispatcherTimer _minuterieAnalyse = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        private ResultatAnalyse _analyse;
        private EntreeSortieFenetre _es;
        private CancellationTokenSource _annulation;
        private Thread _filExecution;

        private KeyModifiers Cmd => OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        private string T(string fr, string en) => _anglais ? en : fr;

        public FenetrePrincipale(string fichier)
        {
            _anglais = _reglages.Anglais;
            Libelles.Anglais = _anglais;
            Diagnostic.Anglais = _anglais;
            _p = _reglages.Sombre ? Palette.Sombre_ : Palette.Claire;

            Width = 1320; Height = 820; MinWidth = 760; MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            try { Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://AlgoCraft/Assets/AlgoCraft.ico"))); } catch (Exception) { /* icône facultative */ }

            ConfigurerEditeurs();
            ConstruireInterface();
            // Abonnements faits une seule fois (l'interface est reconstruite quand on change de thème ou de langue)
            _recherchePalette.TextChanged += (s, e) => RemplirPalette();
            _ongletsLangages.SelectionChanged += (s, e) =>
            {
                if (_ongletsLangages.SelectedIndex < 0) return;
                _reglages.LangageTraduction = Langages[_ongletsLangages.SelectedIndex];
                Traduire();
            };
            AppliquerCouleurs();

            _minuterieAnalyse.Tick += (s, e) => { _minuterieAnalyse.Stop(); Analyser(); };
            Closing += SurFermeture;

            if (fichier != null) _ = OuvrirChemin(fichier);
            else ChargerTexte(ExemplesIntegres.Demarrage, null);
        }

        // ═════════════════════════════════════════════════════════════════════
        // Construction
        // ═════════════════════════════════════════════════════════════════════

        private void ConfigurerEditeurs()
        {
            _editeur.FontFamily = PoliceCode;
            _editeur.FontSize = _reglages.TaillePolice;
            _editeur.ShowLineNumbers = true;
            _editeur.WordWrap = false;
            _editeur.Options.ConvertTabsToSpaces = true;
            _editeur.Options.IndentationSize = 4;
            _editeur.Options.HighlightCurrentLine = true;
            _editeur.Options.EnableHyperlinks = false;
            _editeur.Padding = new Thickness(6, 4, 0, 0);
            _editeur.TextArea.TextView.BackgroundRenderers.Add(_marqueurs);
            _editeur.TextChanged += (s, e) =>
            {
                if (_chargement) return;
                if (!_modifie) { _modifie = true; MettreAJourTitre(); }
                _minuterieAnalyse.Stop();
                _minuterieAnalyse.Start();
            };
            _editeur.TextArea.Caret.PositionChanged += (s, e) =>
                _position.Text = T($"Ln {_editeur.TextArea.Caret.Line}, Col {_editeur.TextArea.Caret.Column}", $"Ln {_editeur.TextArea.Caret.Line}, Col {_editeur.TextArea.Caret.Column}");

            _traduction.FontFamily = PoliceCode;
            _traduction.FontSize = Math.Max(10, _reglages.TaillePolice - 1);
            _traduction.IsReadOnly = true;
            _traduction.ShowLineNumbers = true;
            _traduction.Padding = new Thickness(6, 4, 0, 0);

            _console.IsReadOnly = true;
            _console.AcceptsReturn = true;
            _console.TextWrapping = TextWrapping.Wrap;
            _console.FontFamily = PoliceCode;
            _console.FontSize = 13;
            _console.BorderThickness = new Thickness(0);
            _saisie.FontFamily = PoliceCode;
            _saisie.IsEnabled = false;
            _saisie.AddHandler(KeyDownEvent, (s, e) =>
            {
                if (e.Key == Key.Enter) { ValiderSaisie(); e.Handled = true; }
            }, RoutingStrategies.Tunnel);
            _btnValiderSaisie.IsEnabled = false;
            _btnValiderSaisie.Click += (s, e) => ValiderSaisie();

            _problemes.DoubleTapped += (s, e) => AllerAuProbleme();
            _problemes.KeyDown += (s, e) => { if (e.Key == Key.Enter) AllerAuProbleme(); };
        }

        /// <summary>Retire un contrôle réutilisé de son ancien parent (reconstruction après un changement de thème ou de langue).</summary>
        private static void Detacher(Control c)
        {
            switch (c?.Parent)
            {
                case Panel p: p.Children.Remove(c); break;
                case ContentControl cc: cc.Content = null; break;
                case Decorator d: d.Child = null; break;
            }
        }

        private void ConstruireInterface()
        {
            Content = null;
            foreach (var c in new Control[] { _editeur, _traduction, _console, _saisie, _btnValiderSaisie, _problemes, _dessin, _ongletsBas,
                                              _ongletsLangages, _etat, _position, _compteurs, _etatTraduction, _contenuPalette, _recherchePalette })
                Detacher(c);
            foreach (var item in _ongletsBas.Items.OfType<TabItem>()) item.Content = null;
            Title = "AlgoCraft";
            var racine = new DockPanel();

            var menu = ConstruireMenu();
            DockPanel.SetDock(menu, Dock.Top);
            racine.Children.Add(menu);

            var barre = ConstruireBarreOutils();
            DockPanel.SetDock(barre, Dock.Top);
            racine.Children.Add(barre);

            _barreEtat = ConstruireBarreEtat();
            DockPanel.SetDock(_barreEtat, Dock.Bottom);
            racine.Children.Add(_barreEtat);

            // Centre : palette | éditeur + panneau bas | traduction
            var grille = new Grid { ColumnDefinitions = new ColumnDefinitions("270,Auto,*,Auto,380") };
            var palette = ConstruirePalette();
            Grid.SetColumn(palette, 0);
            grille.Children.Add(palette);
            var sep1 = new GridSplitter { Width = 4, ResizeDirection = GridResizeDirection.Columns, Background = Brushes.Transparent };
            Grid.SetColumn(sep1, 1);
            grille.Children.Add(sep1);

            var centre = new Grid { RowDefinitions = new RowDefinitions("*,Auto,230") };
            var cadreEditeur = new Border { Child = _editeur, BorderThickness = new Thickness(0) };
            Grid.SetRow(cadreEditeur, 0);
            centre.Children.Add(cadreEditeur);
            var sep2 = new GridSplitter { Height = 4, ResizeDirection = GridResizeDirection.Rows, Background = Brushes.Transparent };
            Grid.SetRow(sep2, 1);
            centre.Children.Add(sep2);
            var bas = ConstruirePanneauBas();
            Grid.SetRow(bas, 2);
            centre.Children.Add(bas);
            Grid.SetColumn(centre, 2);
            grille.Children.Add(centre);

            var sep3 = new GridSplitter { Width = 4, ResizeDirection = GridResizeDirection.Columns, Background = Brushes.Transparent };
            Grid.SetColumn(sep3, 3);
            grille.Children.Add(sep3);
            var traduction = ConstruirePanneauTraduction();
            Grid.SetColumn(traduction, 4);
            grille.Children.Add(traduction);

            racine.Children.Add(grille);
            Content = racine;

            KeyBindings.Clear();
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.F5), Command = new Commande(Executer) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.R, Cmd), Command = new Commande(Executer) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.F5, KeyModifiers.Shift), Command = new Commande(Arreter) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.N, Cmd), Command = new Commande(() => _ = Nouveau()) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.O, Cmd), Command = new Commande(() => _ = Ouvrir()) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.S, Cmd), Command = new Commande(() => _ = Enregistrer(false)) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.S, Cmd | KeyModifiers.Shift), Command = new Commande(() => _ = Enregistrer(true)) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.F, Cmd | KeyModifiers.Shift), Command = new Commande(Formater) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.OemPlus, Cmd), Command = new Commande(() => Zoomer(1)) });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.OemMinus, Cmd), Command = new Commande(() => Zoomer(-1)) });
        }

        private MenuItem Element(string texte, Action action, KeyGesture raccourci = null)
        {
            var m = new MenuItem { Header = texte, InputGesture = raccourci };
            m.Click += (s, e) => action();
            return m;
        }

        private Menu ConstruireMenu()
        {
            var menu = new Menu();
            var fichier = new MenuItem { Header = T("_Fichier", "_File") };
            fichier.Items.Add(Element(T("Nouveau", "New"), () => _ = Nouveau(), new KeyGesture(Key.N, Cmd)));
            var modeles = new MenuItem { Header = T("Nouveau à partir d'un modèle", "New from a template") };
            foreach (var m in ModelesProjet.Tous)
            {
                var modele = m;
                modeles.Items.Add(Element(m.Titre(_anglais), () => _ = NouveauDepuisModele(modele)));
            }
            fichier.Items.Add(modeles);
            fichier.Items.Add(Element(T("Ouvrir…", "Open…"), () => _ = Ouvrir(), new KeyGesture(Key.O, Cmd)));
            var recents = new MenuItem { Header = T("Fichiers récents", "Recent files") };
            foreach (var r in _reglages.Recents.Where(File.Exists))
            {
                string chemin = r;
                recents.Items.Add(Element(chemin, () => _ = OuvrirAvecConfirmation(chemin)));
            }
            recents.IsEnabled = recents.Items.Count > 0;
            fichier.Items.Add(recents);
            var exemples = new MenuItem { Header = T("Exemples", "Examples") };
            foreach (var kv in ExemplesIntegres.Obtenir(_anglais))
            {
                var code = kv.Value;
                exemples.Items.Add(Element(kv.Key, () => _ = ChargerAvecConfirmation(code)));
            }
            fichier.Items.Add(exemples);
            fichier.Items.Add(new Separator());
            fichier.Items.Add(Element(T("Enregistrer", "Save"), () => _ = Enregistrer(false), new KeyGesture(Key.S, Cmd)));
            fichier.Items.Add(Element(T("Enregistrer sous…", "Save as…"), () => _ = Enregistrer(true), new KeyGesture(Key.S, Cmd | KeyModifiers.Shift)));
            fichier.Items.Add(Element(T("Exporter la traduction…", "Export the translation…"), () => _ = ExporterTraduction()));
            fichier.Items.Add(new Separator());
            fichier.Items.Add(Element(T("Quitter", "Quit"), Close, new KeyGesture(Key.Q, Cmd)));
            menu.Items.Add(fichier);

            var edition = new MenuItem { Header = T("_Édition", "_Edit") };
            edition.Items.Add(Element(T("Annuler", "Undo"), () => _editeur.Undo(), new KeyGesture(Key.Z, Cmd)));
            edition.Items.Add(Element(T("Rétablir", "Redo"), () => _editeur.Redo(), new KeyGesture(Key.Z, Cmd | KeyModifiers.Shift)));
            edition.Items.Add(new Separator());
            edition.Items.Add(Element(T("Couper", "Cut"), () => _editeur.Cut(), new KeyGesture(Key.X, Cmd)));
            edition.Items.Add(Element(T("Copier", "Copy"), () => _editeur.Copy(), new KeyGesture(Key.C, Cmd)));
            edition.Items.Add(Element(T("Coller", "Paste"), () => _editeur.Paste(), new KeyGesture(Key.V, Cmd)));
            edition.Items.Add(Element(T("Tout sélectionner", "Select all"), () => _editeur.SelectAll(), new KeyGesture(Key.A, Cmd)));
            edition.Items.Add(new Separator());
            edition.Items.Add(Element(T("Mettre en forme le code", "Format the code"), Formater, new KeyGesture(Key.F, Cmd | KeyModifiers.Shift)));
            edition.Items.Add(Element(T("Commenter / décommenter", "Comment / uncomment"), BasculerCommentaire, new KeyGesture(Key.K, Cmd)));
            menu.Items.Add(edition);

            var execution = new MenuItem { Header = T("E_xécution", "_Run") };
            execution.Items.Add(Element(T("Exécuter", "Run"), Executer, new KeyGesture(Key.F5)));
            execution.Items.Add(Element(T("Arrêter", "Stop"), Arreter, new KeyGesture(Key.F5, KeyModifiers.Shift)));
            execution.Items.Add(Element(T("Exécution pas à pas", "Step-by-step execution"), PasAPas, new KeyGesture(Key.F10)));
            execution.Items.Add(Element(T("Vérifier", "Check"), () => { Analyser(); _ongletsBas.SelectedIndex = 1; }));
            execution.Items.Add(new Separator());
            execution.Items.Add(Element(T("Algorigramme", "Flowchart"), AfficherAlgorigramme, new KeyGesture(Key.L, Cmd | KeyModifiers.Shift)));
            execution.Items.Add(Element(T("Exercices…", "Exercises…"), OuvrirExercices, new KeyGesture(Key.E, Cmd | KeyModifiers.Shift)));
            menu.Items.Add(execution);

            var affichage = new MenuItem { Header = T("_Affichage", "_View") };
            affichage.Items.Add(Element(_reglages.Sombre ? T("Thème clair", "Light theme") : T("Thème sombre", "Dark theme"), BasculerTheme));
            affichage.Items.Add(Element(T("Agrandir le texte", "Larger text"), () => Zoomer(1), new KeyGesture(Key.OemPlus, Cmd)));
            affichage.Items.Add(Element(T("Réduire le texte", "Smaller text"), () => Zoomer(-1), new KeyGesture(Key.OemMinus, Cmd)));
            affichage.Items.Add(new Separator());
            affichage.Items.Add(Element(_anglais ? "Français" : "English", BasculerLangue));
            menu.Items.Add(affichage);

            var aide = new MenuItem { Header = T("Ai_de", "_Help") };
            aide.Items.Add(Element(T("Manuel d'utilisation", "User manual"), OuvrirManuel, new KeyGesture(Key.F1)));
            aide.Items.Add(Element(T("Site web d'AlgoCraft", "AlgoCraft website"), () => OuvrirLien(SiteWeb + (_anglais ? "?lang=en" : ""))));
            aide.Items.Add(Element(T("Signaler un problème…", "Report a problem…"), () => OuvrirLien("https://github.com/Zut17/AlgoCraft/issues/new")));
            aide.Items.Add(new Separator());
            aide.Items.Add(Element(T("Modes de passage des paramètres", "Parameter passing modes"), () => _ = AfficherAideParametres()));
            aide.Items.Add(Element(T("À propos d'AlgoCraft", "About AlgoCraft"), () => _ = Dialogues.Demander(this, "AlgoCraft",
                T("AlgoCraft 5 — éditeur pédagogique de pseudo-code.\n\nIcônes : Codicons (Microsoft, CC BY 4.0).", "AlgoCraft 5 — educational pseudo-code editor.\n\nIcons: Codicons (Microsoft, CC BY 4.0)."), "OK")));
            menu.Items.Add(aide);
            return menu;
        }

        private Control Icone(string code, IBrush couleur = null, double taille = 16) =>
            new TextBlock { Text = code, FontFamily = PoliceIcones, FontSize = taille, Foreground = couleur, VerticalAlignment = VerticalAlignment.Center };

        private Button BoutonBarre(string icone, string texte, string bulle, Action action, bool accent = false)
        {
            var contenu = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            contenu.Children.Add(Icone(icone, accent ? Brushes.White : null));
            if (!string.IsNullOrEmpty(texte)) contenu.Children.Add(new TextBlock { Text = texte, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button { Content = contenu, Padding = new Thickness(10, 5), Margin = new Thickness(0, 0, 4, 0) };
            if (accent) b.Classes.Add("accent");
            else b.Background = Brushes.Transparent;
            ToolTip.SetTip(b, bulle);
            b.Click += (s, e) => action();
            return b;
        }

        private Control ConstruireBarreOutils()
        {
            // WrapPanel : sur une fenêtre étroite, les boutons passent à la ligne au lieu de disparaître
            var barre = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 4) };
            barre.Children.Add(BoutonBarre("", null, T("Nouveau", "New"), () => _ = Nouveau()));
            barre.Children.Add(BoutonBarre("", null, T("Ouvrir", "Open"), () => _ = Ouvrir()));
            barre.Children.Add(BoutonBarre("", null, T("Enregistrer", "Save"), () => _ = Enregistrer(false)));
            barre.Children.Add(BoutonBarre("", null, T("Annuler", "Undo"), () => _editeur.Undo()));
            barre.Children.Add(BoutonBarre("", null, T("Rétablir", "Redo"), () => _editeur.Redo()));
            _btnExecuter = BoutonBarre("", T("Exécuter", "Run"), T("Exécuter (F5)", "Run (F5)"), Executer, accent: true);
            barre.Children.Add(_btnExecuter);
            _btnArreter = BoutonBarre("", T("Arrêter", "Stop"), T("Arrêter (Maj+F5)", "Stop (Shift+F5)"), Arreter);
            _btnArreter.IsEnabled = false;
            barre.Children.Add(_btnArreter);
            barre.Children.Add(BoutonBarre("", T("Pas à pas", "Step"), T("Exécution pas à pas (F10)", "Step-by-step execution (F10)"), PasAPas));
            barre.Children.Add(BoutonBarre("", null, T("Algorigramme", "Flowchart"), AfficherAlgorigramme));
            barre.Children.Add(BoutonBarre("", null, T("Exercices corrigés", "Auto-graded exercises"), OuvrirExercices));
            barre.Children.Add(BoutonBarre("", T("Vérifier", "Check"), T("Analyser l'algorithme", "Check the algorithm"), () => { Analyser(); _ongletsBas.SelectedIndex = 1; }));
            barre.Children.Add(BoutonBarre("", null, T("Mettre en forme", "Format"), Formater));
            barre.Children.Add(BoutonBarre("", null, T("Thème clair / sombre", "Light / dark theme"), BasculerTheme));
            barre.Children.Add(BoutonBarre("", _anglais ? "FR" : "EN", T("Langue", "Language"), BasculerLangue));
            _cadreBarre = new Border { Child = barre, BorderThickness = new Thickness(0, 0, 0, 1) };
            return _cadreBarre;
        }

        private Border ConstruireBarreEtat()
        {
            var ligne = new DockPanel { Margin = new Thickness(10, 3) };
            DockPanel.SetDock(_position, Dock.Right);
            _position.Margin = new Thickness(16, 0, 0, 0);
            ligne.Children.Add(_position);
            DockPanel.SetDock(_compteurs, Dock.Right);
            ligne.Children.Add(_compteurs);
            ligne.Children.Add(_etat);
            _etat.Text = T("Prêt", "Ready");
            foreach (var t in new[] { _etat, _position, _compteurs }) { t.FontSize = 12; t.Foreground = Brushes.White; t.VerticalAlignment = VerticalAlignment.Center; }
            return new Border { Child = ligne };
        }

        // ── Palette d'insertion ──────────────────────────────────────────

        private sealed class ElementPalette
        {
            public string Texte, Modele, Aide, Icone;
        }

        private sealed class CategoriePalette
        {
            public string Titre, Icone;
            public Func<Palette, Color> Couleur;
            public List<ElementPalette> Elements = new List<ElementPalette>();
        }

        private List<CategoriePalette> CategoriesPalette()
        {
            var liste = new List<CategoriePalette>();
            ElementPalette E(string texte, string modele, string aide) => new ElementPalette { Texte = texte, Modele = modele, Aide = aide };

            var instr = new CategoriePalette { Titre = T("Instructions", "Instructions"), Icone = "", Couleur = p => p.Fonction };
            instr.Elements.Add(E(T("Ecrire", "Print"), T("Ecrire(\"${1:texte}\")\n", "Print(\"${1:text}\")\n"), T("Affiche un texte ou une valeur.", "Displays a text or a value.")));
            instr.Elements.Add(E(T("Lire", "Read"), T("Lire(${1:variable})\n", "Read(${1:variable})\n"), T("Range une saisie au clavier dans une variable.", "Stores keyboard input in a variable.")));
            instr.Elements.Add(E(T("Affectation ←", "Assignment ←"), "${1:variable} <- ${2:valeur}\n", T("Range une valeur dans une variable.", "Stores a value in a variable.")));
            instr.Elements.Add(E(T("Si … Alors", "If … Then"), T("Si ${1:condition} Alors\n\t|\nFinSi\n", "If ${1:condition} Then\n\t|\nEndIf\n"), T("Bloc exécuté si la condition est vraie.", "Block run when the condition is true.")));
            instr.Elements.Add(E(T("Si … Sinon", "If … Else"), T("Si ${1:condition} Alors\n\t|\nSinon\n\t\nFinSi\n", "If ${1:condition} Then\n\t|\nElse\n\t\nEndIf\n"), T("Deux cas : vrai ou faux.", "Two cases: true or false.")));
            instr.Elements.Add(E(T("Si … SinonSi", "If … ElseIf"), T("Si ${1:c1} Alors\n\t|\nSinonSi ${2:c2} Alors\n\t\nSinon\n\t\nFinSi\n", "If ${1:c1} Then\n\t|\nElseIf ${2:c2} Then\n\t\nElse\n\t\nEndIf\n"), T("Plusieurs cas testés dans l'ordre.", "Several cases tested in order.")));
            instr.Elements.Add(E(T("Retourne", "Return"), T("Retourne ${1:resultat}\n", "Return ${1:result}\n"), T("Renvoie le résultat d'une fonction.", "Returns the result of a function.")));
            liste.Add(instr);

            var boucles = new CategoriePalette { Titre = T("Boucles", "Loops"), Icone = "", Couleur = p => p.Controle };
            boucles.Elements.Add(E(T("Pour", "For"), T("Pour ${1:i} de ${2:1} à ${3:10} Faire\n\t|\nFinPour\n", "For ${1:i} from ${2:1} to ${3:10} Do\n\t|\nEndFor\n"), T("Nombre de tours connu.", "Known number of rounds.")));
            boucles.Elements.Add(E(T("Pour … pas", "For … step"), T("Pour ${1:i} de ${2:10} à ${3:1} pas ${4:-1} Faire\n\t|\nFinPour\n", "For ${1:i} from ${2:10} to ${3:1} step ${4:-1} Do\n\t|\nEndFor\n"), T("Compteur qui avance de plusieurs unités.", "Counter moving by several units.")));
            boucles.Elements.Add(E(T("Pour Chaque", "For Each"), T("Pour Chaque ${1:element} Dans ${2:tableau} Faire\n\t|\nFinPour\n", "For Each ${1:item} In ${2:array} Do\n\t|\nEndFor\n"), T("Parcourt chaque case d'un tableau.", "Goes through each cell of an array.")));
            boucles.Elements.Add(E(T("TantQue", "While"), T("TantQue ${1:condition} Faire\n\t|\nFinTantQue\n", "While ${1:condition} Do\n\t|\nEndWhile\n"), T("Répète tant que la condition est vraie.", "Repeats while the condition is true.")));
            boucles.Elements.Add(E(T("Répéter … Jusqu'à", "Repeat … Until"), T("Repeter\n\t|\nJusqu'à ${1:condition}\n", "Repeat\n\t|\nUntil ${1:condition}\n"), T("Au moins un tour.", "At least one round.")));
            boucles.Elements.Add(E(T("Répéter n Fois", "Repeat n Times"), T("Repeter ${1:5} Fois\n\t|\nFinRepeter\n", "Repeat ${1:5} Times\n\t|\nEndRepeat\n"), T("Nombre de répétitions fixé.", "Fixed number of repetitions.")));
            liste.Add(boucles);

            var routines = new CategoriePalette { Titre = T("Fonctions et procédures", "Functions and procedures"), Icone = "", Couleur = p => p.Structure };
            routines.Elements.Add(E(T("Fonction", "Function"), T("// Les paramètres sont des copies (passage par valeur)\nFonction ${1:Nom}(${2:x} : entier) : entier\n\t|\n\tRetourne ${3:x}\nFinFonction\n", "// Parameters are copies (passed by value)\nFunction ${1:Name}(${2:x} : integer) : integer\n\t|\n\tReturn ${3:x}\nEndFunction\n"), T("Calcule et renvoie un résultat.", "Computes and returns a result.")));
            routines.Elements.Add(E(T("Procédure", "Procedure"), T("Procedure ${1:Nom}(${2:x} : entier)\n\t|\nFinProcedure\n", "Procedure ${1:Name}(${2:x} : integer)\n\t|\nEndProcedure\n"), T("Regroupe des instructions ; paramètres passés par valeur.", "Groups instructions; parameters passed by value.")));
            routines.Elements.Add(E(T("Procédure (E/S)", "Procedure (E/S)"), T("// E/S : passage par référence, l'appelant est modifié\nProcedure ${1:Doubler}(E/S ${2:x} : entier)\n\tx <- x * 2|\nFinProcedure\n", "// E/S: passed by reference, the caller is changed\nProcedure ${1:Double}(E/S ${2:x} : integer)\n\tx <- x * 2|\nEndProcedure\n"), T("Modifie la variable de l'appelant.", "Changes the caller's variable.")));
            routines.Elements.Add(E(T("Modes E / S / E/S", "Modes E / S / E/S"), T("// E : valeur (copie)   S : sortie (référence)   E/S : entrée/sortie (référence)\nProcedure ${1:Calculer}(E ${2:a} : entier, S ${3:double} : entier, E/S ${4:compteur} : entier)\n\tdouble <- a * 2\n\tcompteur <- compteur + 1|\nFinProcedure\n", "// E: value (copy)   S: output (reference)   E/S: in/out (reference)\nProcedure ${1:Compute}(E ${2:a} : integer, S ${3:twice} : integer, E/S ${4:counter} : integer)\n\ttwice <- a * 2\n\tcounter <- counter + 1|\nEndProcedure\n"), T("Les trois modes de passage.", "The three passing modes.")));
            routines.Elements.Add(E(T("Tableau", "Array"), T("${1:t} : tableau[${2:10}] de ${3:entier}\n", "${1:t} : array[${2:10}] of ${3:integer}\n"), T("Cases numérotées à partir de 0.", "Cells numbered from 0.")));
            routines.Elements.Add(E(T("Structure", "Struct"), T("Structure ${1:Point}\n\t${2:x} : reel\n\t|\nFinStructure\n", "Struct ${1:Point}\n\t${2:x} : real\n\t|\nEndStruct\n"), T("Type composé de champs.", "Type made of fields.")));
            liste.Add(routines);

            var titres = new (string cle, string fr, string en, string icone, Func<Palette, Color> couleur)[]
            {
                ("Nombres", "Fonctions mathématiques", "Math functions", "", p => p.Nombre),
                ("Hasard", "Hasard", "Random", "", p => p.Logique),
                ("Textes", "Textes", "Text", "", p => p.Chaine),
                ("Conversions", "Conversions", "Conversions", "", p => p.Type),
                ("Statistiques", "Statistiques (tableaux)", "Statistics (arrays)", "", p => p.Accent),
                ("Probabilités", "Probabilités", "Probability", "", p => p.Avertissement),
                ("Dessin", "Dessin (repère)", "Drawing (graph)", "", p => p.Succes),
                ("Listes", "Listes, piles et files", "Lists, stacks and queues", "\uEB17", p => p.Structure),   // version 5
                ("Fichiers", "Fichiers texte", "Text files", "\uEA7B", p => p.Fonction),                     // version 5
            };
            foreach (var (cle, fr, en, icone, couleur) in titres)
            {
                var cat = new CategoriePalette { Titre = T(fr, en), Icone = icone, Couleur = couleur };
                foreach (var f in FonctionsIntegrees.Toutes.Where(f => FonctionsIntegrees.CategorieDe(f) == cle))
                {
                    string desc = _anglais ? f.DescriptionEn : f.Description;
                    string sig = desc;
                    int dp = sig.IndexOf(" : ", StringComparison.Ordinal);
                    if (dp > 0) sig = sig.Substring(0, dp);
                    int par = sig.IndexOf('(');
                    string nom = par > 0 ? sig.Substring(0, par) : f.Nom;
                    string args = par > 0 ? sig.Substring(par + 1).TrimEnd(')') : "";
                    var parametres = args.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0 && x != "…").ToList();
                    string modele = $"{nom}({(parametres.Count == 0 ? "|" : string.Join(", ", parametres.Select((x, k) => $"${{{k + 1}:{Regex.Replace(x, @"\s+", "_")}}}")))})" + (f.EstProcedure ? "\n" : "");
                    cat.Elements.Add(new ElementPalette { Texte = nom, Modele = modele, Aide = desc });
                }
                if (cat.Elements.Count > 0) liste.Add(cat);
            }
            return liste;
        }

        private Control ConstruirePalette()
        {
            _recherchePalette.Watermark = T("Rechercher (racine, boucle…)", "Search (sqrt, loop…)");
            _recherchePalette.Margin = new Thickness(10, 8, 10, 6);
            RemplirPalette();
            var titre = new TextBlock { Text = T("INSERTION RAPIDE", "QUICK INSERT"), FontSize = 11, FontWeight = FontWeight.SemiBold, Margin = new Thickness(12, 10, 0, 0) };
            var panneau = new DockPanel();
            DockPanel.SetDock(titre, Dock.Top);
            panneau.Children.Add(titre);
            DockPanel.SetDock(_recherchePalette, Dock.Top);
            panneau.Children.Add(_recherchePalette);
            panneau.Children.Add(new ScrollViewer { Content = _contenuPalette, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
            _cadrePalette = new Border { Child = panneau, BorderThickness = new Thickness(0, 0, 1, 0) };
            return _cadrePalette;
        }

        private void RemplirPalette()
        {
            _contenuPalette.Children.Clear();
            string filtre = Simplifier(_recherchePalette.Text ?? "");
            foreach (var cat in CategoriesPalette())
            {
                var elements = cat.Elements.Where(e => filtre.Length == 0 || Simplifier(e.Texte).Contains(filtre) || Simplifier(e.Aide).Contains(filtre)).ToList();
                if (elements.Count == 0) continue;
                var couleur = Palette.B(cat.Couleur(_p));
                var liste = new StackPanel { Spacing = 1, Margin = new Thickness(0, 2, 0, 6) };
                foreach (var el in elements)
                {
                    var element = el;
                    var ligne = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                    var pastille = new Border
                    {
                        Width = 22, Height = 22, CornerRadius = new CornerRadius(5),
                        Background = new SolidColorBrush(cat.Couleur(_p), _p.Sombre ? 0.22 : 0.13),
                        Child = new TextBlock { Text = cat.Icone, FontFamily = PoliceIcones, FontSize = 14, Foreground = couleur, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    };
                    ligne.Children.Add(pastille);
                    ligne.Children.Add(new TextBlock { Text = el.Texte, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                    var b = new Button
                    {
                        Content = ligne, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Stretch,
                        HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 3, 6, 3), Margin = new Thickness(4, 0)
                    };
                    ToolTip.SetTip(b, el.Aide + "\n\n" + Apercu(el.Modele));
                    b.Click += (s, e) => Inserer(element.Modele);
                    liste.Children.Add(b);
                }
                var entete = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                entete.Children.Add(new TextBlock { Text = cat.Icone, FontFamily = PoliceIcones, FontSize = 14, Foreground = couleur, VerticalAlignment = VerticalAlignment.Center });
                entete.Children.Add(new TextBlock { Text = cat.Titre.ToUpperInvariant() + $"  ({elements.Count})", FontSize = 11, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
                _contenuPalette.Children.Add(new Expander
                {
                    Header = entete, Content = liste, IsExpanded = filtre.Length > 0 || cat.Elements.Count <= 10,
                    HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(6, 0)
                });
            }
        }

        private static string Simplifier(string s)
        {
            var d = (s ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (char c in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        private static string Apercu(string modele) =>
            Regex.Replace(modele, @"\$\{\d+:([^}]*)\}", "$1").Replace("|", "").Replace("\t", "    ").TrimEnd();

        // ── Panneaux bas et traduction ───────────────────────────────────

        private Control ConstruirePanneauBas()
        {
            var ligneSaisie = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            _btnValiderSaisie.Content = T("Valider", "Enter");
            _btnValiderSaisie.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(_btnValiderSaisie, Dock.Right);
            ligneSaisie.Children.Add(_btnValiderSaisie);
            _saisie.Watermark = T("Saisie (active quand l'algorithme exécute Lire)", "Input (enabled when the algorithm runs Read)");
            ligneSaisie.Children.Add(_saisie);
            var console = new DockPanel { Margin = new Thickness(8) };
            DockPanel.SetDock(ligneSaisie, Dock.Bottom);
            console.Children.Add(ligneSaisie);
            console.Children.Add(_console);

            _ongletsBas.Items.Clear();
            _ongletsBas.Items.Add(new TabItem { Header = T("Console", "Console"), Content = console, FontSize = 13 });
            _ongletsBas.Items.Add(new TabItem { Header = T("Problèmes", "Problems"), Content = _problemes, FontSize = 13 });
            _ongletsBas.Items.Add(new TabItem { Header = T("Graphique", "Graph"), Content = _dessin, FontSize = 13 });
            _ongletsBas.Padding = new Thickness(0);
            _cadreBas = new Border { Child = _ongletsBas, BorderThickness = new Thickness(0, 1, 0, 0) };
            return _cadreBas;
        }

        private Control ConstruirePanneauTraduction()
        {
            var titre = new DockPanel { Margin = new Thickness(12, 8, 8, 4) };
            var copier = new Button { Content = Icone(""), Background = Brushes.Transparent, Padding = new Thickness(6, 3) };
            ToolTip.SetTip(copier, T("Copier la traduction", "Copy the translation"));
            copier.Click += async (s, e) => { if (Clipboard != null) await Clipboard.SetTextAsync(_traduction.Text ?? ""); _etat.Text = T("Traduction copiée", "Translation copied"); };
            DockPanel.SetDock(copier, Dock.Right);
            titre.Children.Add(copier);
            titre.Children.Add(new TextBlock { Text = T("TRADUCTION", "TRANSLATION"), FontSize = 11, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });

            _ongletsLangages.Items.Clear();
            foreach (var l in Langages) _ongletsLangages.Items.Add(new TabStripItem { Content = l, FontSize = 13, Padding = new Thickness(10, 4) });
            int index = Array.IndexOf(Langages, _reglages.LangageTraduction);
            _ongletsLangages.SelectedIndex = index < 0 ? 0 : index;
            _ongletsLangages.Margin = new Thickness(6, 0, 6, 4);

            _etatTraduction.Margin = new Thickness(12, 4);
            _etatTraduction.FontSize = 12;

            var panneau = new DockPanel();
            DockPanel.SetDock(titre, Dock.Top);
            panneau.Children.Add(titre);
            DockPanel.SetDock(_ongletsLangages, Dock.Top);
            panneau.Children.Add(_ongletsLangages);
            DockPanel.SetDock(_etatTraduction, Dock.Bottom);
            panneau.Children.Add(_etatTraduction);
            panneau.Children.Add(_traduction);
            _cadreTraduction = new Border { Child = panneau, BorderThickness = new Thickness(1, 0, 0, 0) };
            return _cadreTraduction;
        }

        // ═════════════════════════════════════════════════════════════════════
        // Couleurs (thème clair / sombre, façon VS Code)
        // ═════════════════════════════════════════════════════════════════════

        private void AppliquerCouleurs()
        {
            if (Application.Current != null) Application.Current.RequestedThemeVariant = _p.Sombre ? ThemeVariant.Dark : ThemeVariant.Light;
            Background = Palette.B(_p.Fond);
            _editeur.Background = Palette.B(_p.EditeurFond);
            _editeur.Foreground = Palette.B(_p.EditeurTexte);
            _editeur.LineNumbersForeground = Palette.B(_p.NumerosLignes);
            _editeur.TextArea.SelectionBrush = new SolidColorBrush(_p.Selection, 0.8);
            _editeur.TextArea.TextView.CurrentLineBackground = Palette.B(_p.LigneCourante);
            _editeur.TextArea.TextView.CurrentLineBorder = new Pen(Palette.B(_p.LigneCourante), 1);
            _editeur.SyntaxHighlighting = Coloration.Definition(_p);
            _traduction.Background = Palette.B(_p.EditeurFond);
            _traduction.Foreground = Palette.B(_p.EditeurTexte);
            _traduction.LineNumbersForeground = Palette.B(_p.NumerosLignes);
            _marqueurs.CouleurErreur = _p.Erreur;
            _marqueurs.CouleurAvertissement = _p.Avertissement;
            _console.Background = Palette.B(_p.EditeurFond);
            _console.Foreground = Palette.B(_p.EditeurTexte);
            _dessin.Couleurs = _p;
            _dessin.InvalidateVisual();
            _barreEtat.Background = Palette.B(_execution ? Color.Parse("#CC6633") : _p.Accent);

            foreach (var b in new[] { _cadrePalette, _cadreTraduction, _cadreBas })
                if (b != null) { b.Background = Palette.B(_p.FondPanneau); b.BorderBrush = Palette.B(_p.Bordure); }
            if (_cadreBarre != null) { _cadreBarre.Background = Palette.B(_p.FondBarre); _cadreBarre.BorderBrush = Palette.B(_p.Bordure); }
            _etatTraduction.Foreground = Palette.B(_p.TexteSecondaire);
            RemplirPalette();
            MettreAJourProblemes();
            Traduire();
        }

        private bool _execution;

        private void BasculerTheme()
        {
            _reglages.Sombre = !_reglages.Sombre;
            _reglages.Enregistrer();
            _p = _reglages.Sombre ? Palette.Sombre_ : Palette.Claire;
            ConstruireInterface();   // libellés du menu (« Thème clair » / « Thème sombre »)
            AppliquerCouleurs();
        }

        private void BasculerLangue()
        {
            _anglais = !_anglais;
            _reglages.Anglais = _anglais;
            _reglages.Enregistrer();
            Libelles.Anglais = _anglais;
            Diagnostic.Anglais = _anglais;
            ConstruireInterface();
            AppliquerCouleurs();
            MettreAJourTitre();
            Analyser();
        }

        private void Zoomer(int sens)
        {
            _reglages.TaillePolice = Math.Max(9, Math.Min(32, _reglages.TaillePolice + sens));
            _editeur.FontSize = _reglages.TaillePolice;
            _traduction.FontSize = Math.Max(9, _reglages.TaillePolice - 1);
            _reglages.Enregistrer();
        }

        // ═════════════════════════════════════════════════════════════════════
        // Analyse en direct, problèmes, traduction
        // ═════════════════════════════════════════════════════════════════════

        private void Analyser()
        {
            try { _analyse = Compilateur.Analyser(_editeur.Text ?? "", _chemin); }
            catch (Exception ex) { _analyse = null; _etat.Text = ex.Message; }
            MettreAJourProblemes();
            Traduire();
        }

        private void MettreAJourProblemes()
        {
            _problemes.Items.Clear();
            _marqueurs.Marques.Clear();
            if (_analyse == null) { _compteurs.Text = ""; return; }
            int erreurs = 0, avertissements = 0;
            var doc = _editeur.Document;
            foreach (var d in _analyse.Diagnostics)
            {
                bool erreur = d.Gravite == Gravite.Erreur;
                if (erreur) erreurs++; else avertissements++;
                var ligne = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(4, 2), Tag = d };
                ligne.Children.Add(Icone(erreur ? "" : "", Palette.B(erreur ? _p.Erreur : _p.Avertissement), 14));
                var texte = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
                texte.Text = (d.Position.EstConnue ? T($"Ligne {d.Ligne} : ", $"Line {d.Ligne}: ") : "") + d.Message + (string.IsNullOrEmpty(d.Conseil) ? "" : "  — " + d.Conseil);
                ligne.Children.Add(texte);
                _problemes.Items.Add(ligne);

                if (doc != null && d.Position.EstConnue && d.Ligne <= doc.LineCount)
                {
                    var l = doc.GetLineByNumber(d.Ligne);
                    int debut = l.Offset + Math.Max(0, Math.Min(l.Length, d.Colonne - 1));
                    int fin = debut;
                    while (fin < l.EndOffset && (char.IsLetterOrDigit(doc.GetCharAt(fin)) || doc.GetCharAt(fin) == '_')) fin++;
                    if (fin == debut) fin = Math.Min(l.EndOffset, debut + 1);
                    if (fin == debut && l.Length > 0) { debut = l.Offset; fin = l.EndOffset; }
                    _marqueurs.Marques.Add(new MarqueursErreurs.Marque { Debut = debut, Longueur = Math.Max(1, fin - debut), EstErreur = erreur });
                }
            }
            if (_analyse.Diagnostics.Count == 0)
                _problemes.Items.Add(new TextBlock { Text = T("Aucun problème détecté.", "No problems detected."), Margin = new Thickness(8, 6), Foreground = Palette.B(_p.TexteSecondaire) });
            _compteurs.Text = T($"{erreurs} erreur(s)   {avertissements} avertissement(s)", $"{erreurs} error(s)   {avertissements} warning(s)");
            _editeur.TextArea.TextView.InvalidateLayer(_marqueurs.Layer);
        }

        private void AllerAuProbleme()
        {
            if (!(_problemes.SelectedItem is Control c) || !(c.Tag is Diagnostic d) || !d.Position.EstConnue) return;
            AllerA(d.Ligne, d.Colonne);
        }

        private void AllerA(int ligne, int colonne)
        {
            var doc = _editeur.Document;
            if (doc == null || ligne < 1 || ligne > doc.LineCount) return;
            var l = doc.GetLineByNumber(ligne);
            _editeur.CaretOffset = l.Offset + Math.Max(0, Math.Min(l.Length, colonne - 1));
            _editeur.ScrollToLine(ligne);
            _editeur.Focus();
        }

        private void Traduire()
        {
            if (_ongletsLangages.SelectedIndex < 0) return;
            string langage = Langages[_ongletsLangages.SelectedIndex];
            try
            {
                var r = Traducteur.Traduire(_editeur.Text ?? "", langage, _chemin);
                if (r.Reussi)
                {
                    _traduction.Text = r.Code;
                    string ext = r.Extension.StartsWith(".") ? r.Extension : "." + r.Extension;
                    _traduction.SyntaxHighlighting = HighlightingManager.Instance.GetDefinitionByExtension(ext);
                    _etatTraduction.Text = "✓ " + T("Traduction à jour", "Translation up to date");
                }
                else
                {
                    _etatTraduction.Text = T("Corrigez les erreurs pour mettre la traduction à jour.", "Fix the errors to update the translation.");
                }
            }
            catch (Exception ex) { _etatTraduction.Text = ex.Message; }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Exécution
        // ═════════════════════════════════════════════════════════════════════

        private void Executer()
        {
            if (_execution) return;
            Analyser();
            _console.Text = "";
            _dessin.Effacer();
            if (_analyse == null || !_analyse.Reussi)
            {
                _ongletsBas.SelectedIndex = 1;
                _etat.Text = T("L'algorithme contient des erreurs : voir Problèmes.", "The algorithm has errors: see Problems.");
                return;
            }
            _ongletsBas.SelectedIndex = 0;
            _es = new EntreeSortieFenetre(this);
            _annulation = new CancellationTokenSource();
            var moteur = new MoteurExecution(_analyse.Programme, _es)
            {
                Annulation = _annulation.Token,
                AfficherSaisies = true,
                Anglais = _anglais,
                // Version 5 : « Importer » et les fichiers texte travaillent dans le dossier de l'algorithme
                DossierFichiers = _chemin == null ? null : Path.GetDirectoryName(Path.GetFullPath(_chemin))
            };
            DefinirExecution(true);
            var debut = DateTime.Now;
            // Pile de 64 Mo : l'interpréteur est récursif (algorithmes récursifs profonds)
            _filExecution = new Thread(() =>
            {
                string fin;
                bool erreur = false;
                try
                {
                    moteur.Executer();
                    fin = T($"Exécution terminée ({(DateTime.Now - debut).TotalSeconds:0.00} s).", $"Run finished ({(DateTime.Now - debut).TotalSeconds:0.00} s).");
                }
                catch (OperationCanceledException) { fin = T("Exécution arrêtée.", "Run stopped."); }
                catch (ErreurAlgo ex)
                {
                    erreur = true;
                    var d = ex.Diagnostic;
                    fin = (d.Position.EstConnue ? T($"Erreur ligne {d.Ligne} : ", $"Error line {d.Ligne}: ") : T("Erreur : ", "Error: ")) + d.Message + (string.IsNullOrEmpty(d.Conseil) ? "" : "\n" + d.Conseil);
                    int ligne = d.Ligne, colonne = d.Colonne;
                    Dispatcher.UIThread.Post(() => AllerA(ligne, colonne));
                }
                catch (Exception ex) { erreur = true; fin = T("Erreur inattendue : ", "Unexpected error: ") + ex.Message; }
                string message = fin;
                Dispatcher.UIThread.Post(() =>
                {
                    AjouterSortie((string.IsNullOrEmpty(_console.Text) || _console.Text.EndsWith("\n") ? "" : "\n") + (erreur ? "✗ " : "— ") + message + "\n");
                    _etat.Text = message.Split('\n')[0];
                    DefinirExecution(false);
                });
            }, 64 * 1024 * 1024) { IsBackground = true, Name = "Exécution de l'algorithme" };
            _filExecution.Start();
        }

        private void Arreter()
        {
            if (!_execution) return;
            _annulation?.Cancel();
            _es?.Arreter();
        }

        private void DefinirExecution(bool enCours)
        {
            _execution = enCours;
            _btnExecuter.IsEnabled = !enCours;
            _btnArreter.IsEnabled = enCours;
            if (!enCours) { _saisie.IsEnabled = false; _btnValiderSaisie.IsEnabled = false; }
            _etat.Text = enCours ? T("Exécution en cours…", "Running…") : _etat.Text;
            _barreEtat.Background = Palette.B(enCours ? Color.Parse("#CC6633") : _p.Accent);
        }

        /// <summary>Appelé sur le fil de l'interface : texte écrit par l'algorithme.</summary>
        public void AjouterSortie(string texte)
        {
            _console.Text += texte;
            _console.CaretIndex = _console.Text?.Length ?? 0;
        }

        /// <summary>L'algorithme exécute Lire : la zone de saisie s'active.</summary>
        public void DemanderSaisie(DemandeLecture d)
        {
            if (!string.IsNullOrEmpty(d.Refus)) AjouterSortie("⚠ " + d.Refus + "\n");
            _saisie.Watermark = T($"Valeur pour « {d.Cible} » ({d.Type}) puis Entrée", $"Value for \"{d.Cible}\" ({d.Type}) then Enter");
            _saisie.IsEnabled = true;
            _btnValiderSaisie.IsEnabled = true;
            _ongletsBas.SelectedIndex = 0;
            _saisie.Focus();
        }

        public void DemanderPause()
        {
            AjouterSortie(T("Pause : appuyez sur Entrée (ou Valider) pour continuer…\n", "Pause: press Enter (or the button) to continue…\n"));
            _saisie.Watermark = T("Entrée pour continuer", "Enter to continue");
            _saisie.IsEnabled = true;
            _btnValiderSaisie.IsEnabled = true;
            _saisie.Focus();
        }

        public void Dessiner(Trace trace)
        {
            _dessin.Ajouter(trace);
            if (trace.Genre != Trace.Forme.Effacer && _ongletsBas.SelectedIndex != 2) _ongletsBas.SelectedIndex = 2;
        }

        private void ValiderSaisie()
        {
            if (!_saisie.IsEnabled || _es == null) return;
            string texte = _saisie.Text ?? "";
            _saisie.Text = "";
            _saisie.IsEnabled = false;
            _btnValiderSaisie.IsEnabled = false;
            _es.Repondre(texte);
        }

        // ═════════════════════════════════════════════════════════════════════
        // Édition
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>Insère un modèle de la palette : champs ${n:nom} remplacés par leur nom, curseur sur « | », indentation conservée.</summary>
        private void Inserer(string modele)
        {
            if (string.IsNullOrEmpty(modele)) return;
            var doc = _editeur.Document;
            int offset = _editeur.CaretOffset;
            var ligne = doc.GetLineByOffset(offset);
            string debutLigne = doc.GetText(ligne.Offset, offset - ligne.Offset);
            string indentation = new string(debutLigne.TakeWhile(char.IsWhiteSpace).ToArray());
            string texte = Regex.Replace(modele, @"\$\{\d+:([^}]*)\}", "$1").Replace("\t", "    ").Replace("\r\n", "\n");
            // Insertion en début de ligne si la ligne courante contient déjà du texte
            if (modele.EndsWith("\n") && debutLigne.Trim().Length > 0) { texte = "\n" + indentation + texte; }
            texte = texte.Replace("\n", "\n" + indentation);
            if (texte.EndsWith("\n" + indentation)) texte = texte.Substring(0, texte.Length - indentation.Length);
            int curseur = texte.IndexOf('|');
            texte = texte.Replace("|", "");
            doc.Insert(offset, texte);
            _editeur.CaretOffset = offset + (curseur >= 0 ? curseur : texte.Length);
            _editeur.Focus();
        }

        private void Formater()
        {
            try
            {
                string resultat = Formateur.Formater(_editeur.Text ?? "");
                if (resultat != null && resultat != _editeur.Text)
                {
                    int caret = _editeur.CaretOffset;
                    _editeur.Document.Text = resultat;
                    _editeur.CaretOffset = Math.Min(caret, resultat.Length);
                }
            }
            catch (Exception ex) { _etat.Text = ex.Message; }
        }

        private void BasculerCommentaire()
        {
            var doc = _editeur.Document;
            int debut = doc.GetLineByOffset(_editeur.SelectionStart).LineNumber;
            int fin = doc.GetLineByOffset(_editeur.SelectionStart + _editeur.SelectionLength).LineNumber;
            var lignes = Enumerable.Range(debut, fin - debut + 1).Select(doc.GetLineByNumber).ToList();
            bool commenter = lignes.Any(l => !doc.GetText(l).TrimStart().StartsWith("//") && doc.GetText(l).Trim().Length > 0);
            doc.BeginUpdate();
            try
            {
                foreach (var l in Enumerable.Reverse(lignes))
                {
                    string t = doc.GetText(l);
                    int retrait = t.Length - t.TrimStart().Length;
                    if (commenter) { if (t.Trim().Length > 0) doc.Insert(l.Offset + retrait, "// "); }
                    else if (t.TrimStart().StartsWith("//"))
                    {
                        int longueur = t.TrimStart().StartsWith("// ") ? 3 : 2;
                        doc.Remove(l.Offset + retrait, longueur);
                    }
                }
            }
            finally { doc.EndUpdate(); }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Fichiers
        // ═════════════════════════════════════════════════════════════════════

        private static readonly FilePickerFileType TypeAgc = new FilePickerFileType("AlgoCraft (*.agc)") { Patterns = new[] { "*.agc" } };
        private static readonly FilePickerFileType TypeTexte = new FilePickerFileType("Texte (*.txt)") { Patterns = new[] { "*.txt" } };

        private void ChargerTexte(string texte, string chemin)
        {
            _chargement = true;
            _editeur.Document.Text = (texte ?? "").Replace("\r\n", "\n");
            _chargement = false;
            _chemin = chemin;
            _modifie = false;
            _editeur.CaretOffset = 0;
            _editeur.ScrollToLine(1);
            MettreAJourTitre();
            Analyser();
        }

        private void MettreAJourTitre()
        {
            string nom = _chemin == null ? T("Sans titre.agc", "Untitled.agc") : Path.GetFileName(_chemin);
            Title = (_modifie ? "● " : "") + nom + " — AlgoCraft";
        }

        /// <summary>Faux si l'utilisateur annule (modifications non enregistrées).</summary>
        private async Task<bool> ConfirmerAbandon()
        {
            if (!_modifie) return true;
            int choix = await Dialogues.Demander(this, "AlgoCraft",
                T("Le fichier a été modifié. Enregistrer les modifications ?", "The file has changed. Save the changes?"),
                T("Enregistrer", "Save"), T("Ne pas enregistrer", "Don't save"), T("Annuler", "Cancel"));
            if (choix == 0) return await Enregistrer(false);
            return choix == 1;
        }

        private async Task Nouveau()
        {
            if (!await ConfirmerAbandon()) return;
            ChargerTexte(T("Algorithme MonAlgorithme\n\nVariables\n    x : entier\n\nDebut\n    \nFin\n", "Algorithm MyAlgorithm\n\nVariables\n    x : integer\n\nBegin\n    \nEnd\n"), null);
            AllerA(7, 5);
        }

        private async Task NouveauDepuisModele(ModelesProjet.Modele modele)
        {
            if (!await ConfirmerAbandon()) return;
            var fichiers = modele.Fichiers(new ModelesProjet.Parametres { Nom = T("MonProjet", "MyProject"), Anglais = _anglais, NbExercices = 3, Auteur = Environment.UserName });
            ChargerTexte(fichiers.FirstOrDefault(f => f.nom.EndsWith(".agc", StringComparison.OrdinalIgnoreCase)).code ?? fichiers[0].code, null);
        }

        private async Task ChargerAvecConfirmation(string code)
        {
            if (!await ConfirmerAbandon()) return;
            ChargerTexte(code, null);
        }

        private async Task OuvrirAvecConfirmation(string chemin)
        {
            if (!await ConfirmerAbandon()) return;
            await OuvrirChemin(chemin);
        }

        private async Task Ouvrir()
        {
            if (!await ConfirmerAbandon()) return;
            var fichiers = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = T("Ouvrir un algorithme", "Open an algorithm"),
                AllowMultiple = false,
                FileTypeFilter = new[] { TypeAgc, TypeTexte, FilePickerFileTypes.All }
            });
            if (fichiers == null || fichiers.Count == 0) return;
            string chemin = fichiers[0].TryGetLocalPath();
            if (chemin != null) { await OuvrirChemin(chemin); return; }
            await using var flux = await fichiers[0].OpenReadAsync();
            using var lecteur = new StreamReader(flux, Encoding.UTF8);
            ChargerTexte(await lecteur.ReadToEndAsync(), null);
        }

        private async Task OuvrirChemin(string chemin)
        {
            try
            {
                string texte = await File.ReadAllTextAsync(chemin, Encoding.UTF8);
                ChargerTexte(texte, chemin);
                _reglages.AjouterRecent(chemin);
                _reglages.Enregistrer();
            }
            catch (Exception ex)
            {
                await Dialogues.Demander(this, "AlgoCraft", T("Impossible d'ouvrir le fichier : ", "Cannot open the file: ") + ex.Message, "OK");
            }
        }

        /// <summary>Vrai si le fichier a été enregistré.</summary>
        private async Task<bool> Enregistrer(bool sous)
        {
            string chemin = _chemin;
            if (sous || chemin == null)
            {
                var fichier = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = T("Enregistrer l'algorithme", "Save the algorithm"),
                    SuggestedFileName = _chemin != null ? Path.GetFileName(_chemin) : T("MonAlgorithme.agc", "MyAlgorithm.agc"),
                    DefaultExtension = "agc",
                    FileTypeChoices = new[] { TypeAgc },
                    ShowOverwritePrompt = true
                });
                if (fichier == null) return false;
                chemin = fichier.TryGetLocalPath();
                if (chemin == null)
                {
                    await using var flux = await fichier.OpenWriteAsync();
                    using var ecrivain = new StreamWriter(flux, new UTF8Encoding(false));
                    await ecrivain.WriteAsync(_editeur.Text ?? "");
                    _modifie = false;
                    MettreAJourTitre();
                    return true;
                }
            }
            try
            {
                await File.WriteAllTextAsync(chemin, _editeur.Text ?? "", new UTF8Encoding(false));
                _chemin = chemin;
                _modifie = false;
                _reglages.AjouterRecent(chemin);
                _reglages.Enregistrer();
                MettreAJourTitre();
                _etat.Text = T("Enregistré : ", "Saved: ") + Path.GetFileName(chemin);
                return true;
            }
            catch (Exception ex)
            {
                await Dialogues.Demander(this, "AlgoCraft", T("Impossible d'enregistrer : ", "Cannot save: ") + ex.Message, "OK");
                return false;
            }
        }

        private async Task ExporterTraduction()
        {
            string langage = Langages[Math.Max(0, _ongletsLangages.SelectedIndex)];
            var r = Traducteur.Traduire(_editeur.Text ?? "", langage, _chemin);
            if (!r.Reussi)
            {
                await Dialogues.Demander(this, "AlgoCraft", T("Corrigez d'abord les erreurs de l'algorithme.", "Fix the algorithm's errors first."), "OK");
                return;
            }
            string ext = r.Extension.TrimStart('.');
            var fichier = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = T("Exporter la traduction", "Export the translation"),
                SuggestedFileName = (langage == "Java" ? "Main" : Path.GetFileNameWithoutExtension(_chemin ?? "programme")) + "." + ext,
                DefaultExtension = ext
            });
            if (fichier == null) return;
            await using var flux = await fichier.OpenWriteAsync();
            using var ecrivain = new StreamWriter(flux, new UTF8Encoding(false));
            await ecrivain.WriteAsync(r.Code);
        }

        private async Task AfficherAideParametres()
        {
            await Dialogues.Demander(this, T("Modes de passage des paramètres", "Parameter passing modes"), T(
                "E (ou rien) : passage PAR VALEUR. La routine reçoit une copie : l'appelant n'est jamais modifié, même pour un tableau ou une structure.\n\n" +
                "S : paramètre de SORTIE, passé par référence. La routine y range un résultat.\n\n" +
                "E/S (ou var, ref) : ENTRÉE/SORTIE, passé par référence. La routine lit et modifie directement la variable de l'appelant.\n\n" +
                "Exemple : Procedure Echanger(E/S a : entier, E/S b : entier)\n\n" +
                "Si une procédure modifie un paramètre passé par valeur, AlgoCraft affiche un avertissement et propose d'ajouter E/S.",
                "E (or nothing): passed BY VALUE. The routine gets a copy: the caller is never changed, even for an array or a structure.\n\n" +
                "S: OUTPUT parameter, passed by reference. The routine stores a result in it.\n\n" +
                "E/S (or var, ref): IN/OUT, passed by reference. The routine reads and changes the caller's variable directly.\n\n" +
                "Example: Procedure Swap(E/S a : integer, E/S b : integer)\n\n" +
                "If a procedure changes a parameter passed by value, AlgoCraft shows a warning and offers to add E/S."), "OK");
        }

        private async void SurFermeture(object sender, WindowClosingEventArgs e)
        {
            if (_fermetureConfirmee) { Arreter(); return; }
            if (!_modifie) { Arreter(); _reglages.Enregistrer(); return; }
            e.Cancel = true;
            if (await ConfirmerAbandon())
            {
                _fermetureConfirmee = true;
                Arreter();
                _reglages.Enregistrer();
                Close();
            }
        }
    }
}
