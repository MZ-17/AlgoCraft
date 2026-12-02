using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AlgoCraft.Core.Outils;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace AlgoCraft.Mac
{
    /// <summary>
    /// Version 5.1 — exercices corrigés sur Mac, comme sous Windows : liste des exercices (.agcexo livrés ou ouverts),
    /// énoncé, indices un par un, code de départ, correction du code de l'éditeur (tests visibles et cachés,
    /// exigences), note sur 20 et compte rendu (texte) à rendre au professeur.
    /// </summary>
    public sealed class FenetreExercicesMac : Window
    {
        private readonly bool _anglais;
        private readonly Palette _p;
        private readonly Func<(string code, string chemin)> _codeCourant;
        private readonly Action<string, string> _ouvrirModele;
        private readonly List<(string chemin, Exercice ex)> _exercices = new List<(string, Exercice)>();
        private readonly ListBox _liste = new ListBox();
        private readonly TextBlock _titre = new TextBlock { FontSize = 20, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        private readonly TextBlock _enonce = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 21 };
        private readonly TextBlock _exigences = new TextBlock { TextWrapping = TextWrapping.Wrap, FontStyle = FontStyle.Italic, FontSize = 12.5 };
        private readonly StackPanel _indices = new StackPanel { Spacing = 4 };
        private readonly StackPanel _resultats = new StackPanel { Spacing = 4 };
        private readonly TextBlock _note = new TextBlock { FontSize = 18, FontWeight = FontWeight.SemiBold };
        private readonly Button _btnIndice = new Button(), _btnCorriger = new Button(), _btnModele = new Button(), _btnRapport = new Button(), _btnRendre = new Button();
        private Exercice _courant;
        private int _indicesMontres;
        private ResultatCorrection _derniere;
        private string _derniereCode;
        private static string _nomEleve = "", _classeEleve = "";
        private string T(string fr, string en) => _anglais ? en : fr;

        public FenetreExercicesMac(bool anglais, Palette p, Func<(string, string)> codeCourant, Action<string, string> ouvrirModele)
        {
            _anglais = anglais; _p = p; _codeCourant = codeCourant; _ouvrirModele = ouvrirModele;
            Title = T("AlgoCraft — Exercices", "AlgoCraft — Exercises");
            Width = 1020; Height = 720; MinWidth = 640; MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Palette.B(p.Fond);
            RequestedThemeVariant = p.Sombre ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;

            var gauche = new DockPanel { Width = 270 };
            var ouvrir = new Button { Content = T("Ouvrir un exercice…", "Open an exercise…"), HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(10) };
            ouvrir.Click += async (s, e) => await OuvrirFichier();
            DockPanel.SetDock(ouvrir, Dock.Bottom);
            var titreListe = new TextBlock { Text = T("EXERCICES", "EXERCISES"), FontSize = 11, FontWeight = FontWeight.SemiBold, Margin = new Thickness(14, 12, 0, 6), Foreground = Palette.B(p.TexteSecondaire) };
            DockPanel.SetDock(titreListe, Dock.Top);
            gauche.Children.Add(ouvrir);
            gauche.Children.Add(titreListe);
            gauche.Children.Add(_liste);
            _liste.SelectionChanged += (s, e) => { if (_liste.SelectedIndex >= 0) Afficher(_exercices[_liste.SelectedIndex].ex); };
            var cadreGauche = new Border { Child = gauche, Background = Palette.B(p.FondPanneau), BorderBrush = Palette.B(p.Bordure), BorderThickness = new Thickness(0, 0, 1, 0) };

            _btnModele.Content = T("Ouvrir le code de départ", "Open the starter code");
            _btnIndice.Content = T("Indice", "Hint");
            _btnCorriger.Content = T("Corriger mon code  (F5)", "Check my code  (F5)");
            _btnCorriger.Classes.Add("accent");
            _btnRapport.Content = T("Compte rendu…", "Report…");
            _btnRendre.Content = T("Rendre le travail…", "Hand in…");
            _btnRendre.Click += async (s, e) => await Rendre();
            _btnModele.Click += (s, e) => { if (_courant != null) _ouvrirModele(_courant.Titre, _courant.Modele); };
            _btnIndice.Click += (s, e) => MontrerIndice();
            _btnCorriger.Click += async (s, e) => await Corriger();
            _btnRapport.Click += async (s, e) => await ExporterRapport();
            var boutons = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var b in new[] { _btnModele, _btnIndice, _btnCorriger, _btnRapport, _btnRendre }) { b.Margin = new Thickness(0, 0, 8, 8); boutons.Children.Add(b); }

            _exigences.Foreground = Palette.B(p.TexteSecondaire);
            var droite = new StackPanel { Spacing = 14, Margin = new Thickness(26, 20, 26, 26) };
            droite.Children.Add(_titre);
            droite.Children.Add(_enonce);
            droite.Children.Add(_exigences);
            droite.Children.Add(boutons);
            droite.Children.Add(_indices);
            droite.Children.Add(_note);
            droite.Children.Add(_resultats);

            var grille = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            grille.Children.Add(cadreGauche);
            var defil = new ScrollViewer { Content = droite };
            Grid.SetColumn(defil, 1);
            grille.Children.Add(defil);
            Content = grille;
            KeyDown += async (s, e) => { if (e.Key == Avalonia.Input.Key.F5) await Corriger(); else if (e.Key == Avalonia.Input.Key.Escape) Close(); };

            ChargerLivres();
        }

        private void ChargerLivres()
        {
            try
            {
                string dossier = Path.Combine(AppContext.BaseDirectory, "Exercices");
                if (Directory.Exists(dossier))
                    foreach (var f in Directory.GetFiles(dossier, "*.agcexo").OrderBy(f => f)) Ajouter(f, false);
            }
            catch (Exception) { /* dossier absent : la liste reste vide */ }
            if (_exercices.Count > 0) _liste.SelectedIndex = 0;
            else Afficher(null);
        }

        /// <summary>Ajoute un fichier .agcexo à la liste (et le sélectionne si demandé).</summary>
        public void Ajouter(string chemin, bool selectionner = true)
        {
            try
            {
                int deja = _exercices.FindIndex(x => string.Equals(x.chemin, chemin, StringComparison.Ordinal));
                if (deja < 0)
                {
                    var ex = Exercice.Charger(chemin);
                    _exercices.Add((chemin, ex));
                    _liste.Items.Add(new TextBlock { Text = string.IsNullOrEmpty(ex.Titre) ? Path.GetFileNameWithoutExtension(chemin) : ex.Titre, TextWrapping = TextWrapping.Wrap });
                    deja = _exercices.Count - 1;
                }
                if (selectionner) _liste.SelectedIndex = deja;
            }
            catch (Exception ex) { _ = Dialogues.Demander(this, "AlgoCraft", T("Exercice illisible : ", "Unreadable exercise: ") + ex.Message, "OK"); }
        }

        private async Task OuvrirFichier()
        {
            var fichiers = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = T("Ouvrir un exercice", "Open an exercise"), AllowMultiple = true,
                FileTypeFilter = new[] { new FilePickerFileType(T("Exercices AlgoCraft", "AlgoCraft exercises")) { Patterns = new[] { "*.agcexo" } } }
            });
            foreach (var f in fichiers) { var c = f.TryGetLocalPath(); if (c != null) Ajouter(c); }
        }

        private static string NomExigence(string e, bool en) => e switch
        {
            "Fonction" => en ? "a Function" : "une Fonction",
            "Procedure" => en ? "a Procedure" : "une Procédure",
            "Recursivite" => en ? "recursion" : "la récursivité",
            "ParReference" => en ? "an E/S parameter" : "un paramètre E/S",
            "Pour" => en ? "a For loop" : "une boucle Pour",
            "TantQue" => en ? "a While loop" : "une boucle TantQue",
            "Repeter" => en ? "a Repeat loop" : "une boucle Répéter",
            "Tableau" => en ? "an array" : "un tableau",
            "Liste" => en ? "a list, stack or queue" : "une liste, pile ou file",
            "Structure" => en ? "a Struct" : "une Structure",
            _ => e
        };

        private void Afficher(Exercice ex)
        {
            _courant = ex;
            _indicesMontres = 0;
            _derniere = null;
            _indices.Children.Clear();
            _resultats.Children.Clear();
            _note.Text = "";
            bool present = ex != null;
            foreach (var b in new[] { _btnModele, _btnIndice, _btnCorriger, _btnRapport }) b.IsEnabled = present;
            _btnRapport.IsEnabled = false;
            _btnRendre.IsEnabled = false;
            if (!present)
            {
                _titre.Text = T("Aucun exercice", "No exercise");
                _enonce.Text = T("Ouvrez un fichier .agcexo (par exemple celui de votre professeur).", "Open an .agcexo file (for example your teacher's).");
                _exigences.Text = "";
                return;
            }
            _titre.Text = ex.Titre;
            string exemples = string.Join("\n", ex.Tests.Where(t => !t.Cache).Select(t =>
                $"  {(t.Entrees.Length == 0 ? T("(aucune saisie)", "(no input)") : string.Join(" | ", t.Entrees))}  →  {string.Join(" | ", t.SortieAttendue)}"));
            _enonce.Text = ex.Enonce + (exemples.Length > 0 ? "\n\n" + T("Exemples :", "Examples:") + "\n" + exemples : "")
                + (ex.Problemes.Count > 0 ? "\n\n⚠ " + T("Problèmes dans le fichier de l'exercice :", "Problems in the exercise file:") + "\n" + string.Join("\n", ex.Problemes) : "");
            _exigences.Text = (ex.Exigences.Count > 0 ? T("Exigences : ", "Requirements: ") + string.Join(", ", ex.Exigences.Select(e => NomExigence(e, _anglais))) + "   ·   " : "")
                + T($"{ex.Tests.Count} test(s), dont {ex.Tests.Count(t => t.Cache)} caché(s)", $"{ex.Tests.Count} test(s), {ex.Tests.Count(t => t.Cache)} hidden");
            _btnIndice.Content = T($"Indice (0/{ex.Indices.Count})", $"Hint (0/{ex.Indices.Count})");
            _btnIndice.IsEnabled = ex.Indices.Count > 0;
        }

        private void MontrerIndice()
        {
            if (_courant == null || _indicesMontres >= _courant.Indices.Count) return;
            _indices.Children.Add(new TextBlock
            {
                Text = $"💡 {T("Indice", "Hint")} {_indicesMontres + 1} : {_courant.Indices[_indicesMontres]}",
                TextWrapping = TextWrapping.Wrap, Foreground = Palette.B(_p.Avertissement)
            });
            _indicesMontres++;
            _btnIndice.Content = T($"Indice ({_indicesMontres}/{_courant.Indices.Count})", $"Hint ({_indicesMontres}/{_courant.Indices.Count})");
            _btnIndice.IsEnabled = _indicesMontres < _courant.Indices.Count;
        }

        private async Task Corriger()
        {
            if (_courant == null) return;
            var (code, chemin) = _codeCourant();
            if (string.IsNullOrWhiteSpace(code))
            {
                await Dialogues.Demander(this, "AlgoCraft", T("L'éditeur est vide : écrivez votre solution (ou ouvrez le code de départ).", "The editor is empty: write your solution (or open the starter code)."), "OK");
                return;
            }
            _btnCorriger.IsEnabled = false;
            _note.Text = T("Correction en cours…", "Checking…");
            _resultats.Children.Clear();
            var ex = _courant;
            ResultatCorrection r;
            try { r = await Task.Run(() => Correcteur.Corriger(ex, code, chemin)); }
            catch (Exception e) { _note.Text = T("Erreur : ", "Error: ") + e.Message; _btnCorriger.IsEnabled = true; return; }
            _btnCorriger.IsEnabled = true;
            if (ex != _courant) return;
            _derniere = r;
            _derniereCode = code;
            _btnRapport.IsEnabled = true;
            _btnRendre.IsEnabled = r.Erreurs.Count == 0;

            Control Ligne(string texte, bool ok, string detail = null)
            {
                var sp = new StackPanel { Spacing = 2, Margin = new Thickness(0, 2) };
                sp.Children.Add(new TextBlock { Text = (ok ? "✓  " : "✗  ") + texte, Foreground = Palette.B(ok ? _p.Succes : _p.Erreur), FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
                if (!string.IsNullOrEmpty(detail)) sp.Children.Add(new TextBlock { Text = detail, Foreground = Palette.B(_p.TexteSecondaire), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(22, 0, 0, 0), FontFamily = new FontFamily("Menlo, SF Mono, Consolas, monospace"), FontSize = 12 });
                return sp;
            }

            if (r.Erreurs.Count > 0)
            {
                foreach (var d in r.Erreurs) _resultats.Children.Add(Ligne(T($"Compilation — ligne {d.Ligne}", $"Compilation — line {d.Ligne}"), false, d.Message));
                _note.Text = T("Le code contient des erreurs : corrigez-les d'abord.", "The code has errors: fix them first.");
                _note.Foreground = Palette.B(_p.Erreur);
                return;
            }
            int n = 0;
            foreach (var t in r.Tests)
            {
                n++;
                string nom = t.Test.Cache ? T($"Test caché {n}", $"Hidden test {n}") : T($"Test {n}", $"Test {n}");
                string detail = t.Test.Cache ? null
                    : t.Reussi ? T("Entrées : ", "Inputs: ") + string.Join(" | ", t.Test.Entrees)
                    : (t.Erreur ?? (T("Attendu : ", "Expected: ") + string.Join(" | ", t.Test.SortieAttendue) + "\n" + T("Obtenu : ", "Got: ") + (t.Obtenu ?? "").Replace("\n", " | ")));
                _resultats.Children.Add(Ligne(nom, t.Reussi, detail));
            }
            foreach (var e in r.Exigences)
                _resultats.Children.Add(Ligne(T("Exigence : ", "Requirement: ") + NomExigence(e.Nom, _anglais), e.Respectee, e.Respectee ? null : e.Explication));
            _note.Text = T($"Note : {r.Note:0.#} / 20   ({r.TestsReussis}/{r.Tests.Count} tests réussis)", $"Mark: {r.Note:0.#} / 20   ({r.TestsReussis}/{r.Tests.Count} tests passed)");
            _note.Foreground = Palette.B(r.Note >= 10 ? _p.Succes : _p.Erreur);
        }

        /// <summary>Version 5.1 : copie numérique (.agcrendu) pour le tableau de bord du professeur.</summary>
        private async Task Rendre()
        {
            if (_derniere == null || _courant == null) return;
            var nom = new TextBox { Text = _nomEleve, Watermark = T("Nom et prénom", "Full name") };
            var classe = new TextBox { Text = _classeEleve, Watermark = T("Classe (facultatif)", "Class (optional)") };
            bool ok = false;
            var d = new Window { Title = T("Rendre le travail", "Hand in"), Width = 380, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Palette.B(_p.Fond) };
            var valider = new Button { Content = T("Continuer", "Continue"), HorizontalAlignment = HorizontalAlignment.Right };
            valider.Classes.Add("accent");
            valider.Click += (s, e) => { ok = !string.IsNullOrWhiteSpace(nom.Text); d.Close(); };
            var sp = new StackPanel { Margin = new Thickness(20), Spacing = 10 };
            sp.Children.Add(nom); sp.Children.Add(classe); sp.Children.Add(valider);
            d.Content = sp;
            await d.ShowDialog(this);
            if (!ok) return;
            _nomEleve = nom.Text.Trim(); _classeEleve = (classe.Text ?? "").Trim();
            int i = _liste.SelectedIndex;
            var copie = CopieRendue.Depuis(_derniere, _nomEleve, _classeEleve, _derniereCode, i >= 0 ? _exercices[i].chemin : null, _indicesMontres);
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = T("Enregistrer la copie à rendre", "Save the submission"), SuggestedFileName = copie.NomFichier(),
                FileTypeChoices = new[] { new FilePickerFileType(T("Copie AlgoCraft", "AlgoCraft submission")) { Patterns = new[] { "*.agcrendu" } } }
            });
            if (f == null) return;
            await using var flux = await f.OpenWriteAsync();
            await using var w = new StreamWriter(flux);
            await w.WriteAsync(copie.EnJson());
            await Dialogues.Demander(this, "AlgoCraft", T("Copie enregistrée : envoyez ce fichier .agcrendu à votre professeur.", "Submission saved: send this .agcrendu file to your teacher."), "OK");
        }

        private async Task ExporterRapport()
        {
            if (_derniere == null) return;
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = T("Enregistrer le compte rendu", "Save the report"),
                SuggestedFileName = T("Compte rendu - ", "Report - ") + (_courant?.Titre ?? "exercice") + ".txt",
                FileTypeChoices = new[] { new FilePickerFileType(T("Texte", "Text")) { Patterns = new[] { "*.txt" } } }
            });
            if (f == null) return;
            var (code, _) = _codeCourant();
            var lignes = new List<string> { "AlgoCraft — " + T("compte rendu d'exercice", "exercise report"), DateTime.Now.ToString("g"), "" };
            lignes.AddRange(_derniere.Rapport(_anglais));
            lignes.Add("");
            lignes.Add(T("Code rendu :", "Submitted code:"));
            lignes.Add(code);
            await using var flux = await f.OpenWriteAsync();
            await using var w = new StreamWriter(flux);
            await w.WriteAsync(string.Join(Environment.NewLine, lignes));
        }
    }
}
