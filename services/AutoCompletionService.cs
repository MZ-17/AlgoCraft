using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using BLL;
using Models;

namespace Services
{
    public class AutoCompletionService
    {
        private readonly RichTextBox _rtbCode;
        private readonly ListBox _lstSuggestion;
        private readonly ISuggestionBLL _suggestionBLL;

        public AutoCompletionService(RichTextBox rtbCode, ListBox lstSuggestion)
        {
            _rtbCode = rtbCode;
            _lstSuggestion = lstSuggestion;
            _suggestionBLL = new SuggestionBLL();
            ConfigurerControles();
        }

        private void ConfigurerControles()
        {
            _lstSuggestion.Visible = false;
            _lstSuggestion.DrawMode = DrawMode.OwnerDrawVariable;
            _lstSuggestion.MeasureItem += LstSuggestion_MeasureItem;
            _lstSuggestion.DrawItem += LstSuggestion_DrawItem;
            _lstSuggestion.KeyDown += LstSuggestion_KeyDown;
            _lstSuggestion.DoubleClick += LstSuggestion_DoubleClick;

            _rtbCode.KeyDown += RtbCode_KeyDown;
            _rtbCode.KeyPress += RtbCode_KeyPress;
        }

        public void AfficherSuggestions()
        {
            var motCourant = GetMotCourant();

            if (string.IsNullOrWhiteSpace(motCourant) || motCourant.Length < 1)
            {
                _lstSuggestion.Visible = false;
                return;
            }

            var suggestions = GetSuggestionsCompletes(motCourant, _rtbCode.Text);

            if (suggestions.Any())
            {
                _lstSuggestion.DataSource = suggestions;
                _lstSuggestion.SelectedIndex = 0;

                int nombreItems = Math.Min(suggestions.Count, 8);
                _lstSuggestion.Height = (nombreItems * 55) + 10;
                _lstSuggestion.Width = 450;

                PositionnerListBox();
                _lstSuggestion.Visible = true;
                _lstSuggestion.BringToFront();
            }
            else
            {
                _lstSuggestion.Visible = false;
            }
        }

        private List<Suggestion> GetSuggestionsCompletes(string prefix, string codeComplet)
        {
            var suggestions = new List<Suggestion>();

            // 1. Suggestions de base (mots-clés, fonctions) - AVEC SQUELETTES
            var suggestionsBase = _suggestionBLL.GetSuggestionsFiltrees(prefix);
            suggestions.AddRange(suggestionsBase);

            // 2. Analyser le code pour trouver variables et structures
            var elements = AnalyserCode(codeComplet);

            // Variables (sans squelette)
            foreach (var variable in elements.Variables)
            {
                if (variable.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    suggestions.Add(new Suggestion(
                        variable,
                        "Variable",
                        $"Variable déclarée: {variable}",
                        variable,
                        variable,  // 🔥 Pas de squelette pour les variables
                        false,
                        ""
                    ));
                }
            }

            // Structures (types) - sans squelette
            foreach (var structure in elements.Structures)
            {
                if (structure.Nom.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    suggestions.Add(new Suggestion(
                        structure.Nom,
                        "Type Structure",
                        $"Type de structure: {structure.Nom}",
                        structure.Nom,
                        structure.Nom,  // 🔥 Pas de squelette pour les types
                        false,
                        ""
                    ));
                }
            }

            // Champs de structures - sans squelette
            foreach (var structure in elements.Structures)
            {
                foreach (var champ in structure.Champs)
                {
                    string suggestionChamp = $"{structure.Nom}.{champ}";
                    if (suggestionChamp.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        suggestions.Add(new Suggestion(
                            suggestionChamp,
                            "Champ Structure",
                            $"Champ de {structure.Nom}",
                            suggestionChamp,
                            suggestionChamp,  // 🔥 Pas de squelette pour les champs
                            false,
                            ""
                        ));
                    }
                }
            }

            // Trier par catégorie
            return suggestions.OrderBy(s => GetOrdreCategorie(s.Categorie))
                             .ThenBy(s => s.Mot)
                             .ToList();
        }

        // 🔥 CORRECTION : Retourner un type nommé au lieu d'un tuple
        private AnalyseResultat AnalyserCode(string code)
        {
            var variables = new List<string>();
            var structures = new List<StructureCode>();
            var lignes = code.Split('\n');

            bool dansStructure = false;
            StructureCode structureCourante = null;

            foreach (var ligne in lignes)
            {
                var ligneTrim = ligne.Trim();

                if (string.IsNullOrWhiteSpace(ligneTrim) || ligneTrim.StartsWith("//"))
                    continue;

                // Détection STRUCTURE
                if (ligneTrim.StartsWith("Structure ", StringComparison.OrdinalIgnoreCase))
                {
                    dansStructure = true;
                    var match = Regex.Match(ligneTrim, @"Structure\s+(\w+)", RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        structureCourante = new StructureCode { Nom = match.Groups[1].Value, Champs = new List<string>() };
                        structures.Add(structureCourante);
                    }
                    continue;
                }

                // Détection FinStructure
                if (ligneTrim.Equals("FinStructure", StringComparison.OrdinalIgnoreCase))
                {
                    dansStructure = false;
                    structureCourante = null;
                    continue;
                }

                if (dansStructure && structureCourante != null)
                {
                    // Détection champ dans structure
                    var match = Regex.Match(ligneTrim, @"(\w+)\s*:\s*\w+");
                    if (match.Success)
                    {
                        structureCourante.Champs.Add(match.Groups[1].Value);
                    }
                }
                else
                {
                    // Détection variable : type
                    var matchVariable = Regex.Match(ligneTrim, @"^\s*(\w+)\s*:\s*\w+\s*$");
                    if (matchVariable.Success)
                    {
                        variables.Add(matchVariable.Groups[1].Value);
                    }
                }
            }

            return new AnalyseResultat
            {
                Variables = variables.Distinct().ToList(),
                Structures = structures
            };
        }

        private int GetOrdreCategorie(string categorie)
        {
            switch (categorie)
            {
                case "Variable": return 0;
                case "Champ Structure": return 1;
                case "Type Structure": return 2;
                default: return 3;
            }
        }

        private void PositionnerListBox()
        {
            try
            {
                var positionCurseur = _rtbCode.GetPositionFromCharIndex(_rtbCode.SelectionStart);
                if (positionCurseur.Y + _lstSuggestion.Height > _rtbCode.Height)
                {
                    positionCurseur.Y -= _lstSuggestion.Height + 20;
                }
                else
                {
                    positionCurseur.Y += 20;
                }

                _lstSuggestion.Location = positionCurseur;
                _lstSuggestion.BorderStyle = BorderStyle.FixedSingle;
                _lstSuggestion.BackColor = Color.White;
                _lstSuggestion.BringToFront();
            }
            catch
            {
                // Position par défaut si erreur
                _lstSuggestion.Location = new Point(100, 100);
            }
        }

        // 🔥 CORRECTION : Classes pour les résultats d'analyse
        private class StructureCode
        {
            public string Nom { get; set; }
            public List<string> Champs { get; set; }
        }

        private class AnalyseResultat
        {
            public List<string> Variables { get; set; }
            public List<StructureCode> Structures { get; set; }
        }

        private string GetMotCourant()
        {
            var position = _rtbCode.SelectionStart;
            var texte = _rtbCode.Text.Substring(0, position);

            var derniersSeparateurs = new[] { ' ', '\t', '\n', '\r', '(', ')', '<', '-', ':', '.' };
            var debutMot = texte.LastIndexOfAny(derniersSeparateurs);

            if (debutMot == -1)
                return texte;
            else
                return texte.Substring(debutMot + 1);
        }

        private int GetPositionDebutMotCourant()
        {
            var position = _rtbCode.SelectionStart;
            var texte = _rtbCode.Text.Substring(0, position);

            var derniersSeparateurs = new[] { ' ', '\t', '\n', '\r', '(', ')', '<', '-', ':', '.' };
            var debutMot = texte.LastIndexOfAny(derniersSeparateurs);

            return debutMot == -1 ? 0 : debutMot + 1;
        }

        public void InsererSuggestion()
        {
            if (_lstSuggestion.Visible && _lstSuggestion.SelectedItem != null)
            {
                var suggestion = _lstSuggestion.SelectedItem as Suggestion;
                if (suggestion != null)
                {
                    var motCourant = GetMotCourant();
                    var positionDebut = GetPositionDebutMotCourant();

                    _rtbCode.Select(positionDebut, motCourant.Length);

                    // 🔥 CORRECTION : Utiliser le squelette de code si disponible
                    string insertion;
                    if (!string.IsNullOrEmpty(suggestion.SqueletteCode))
                    {
                        insertion = FormaterSquelette(suggestion);
                    }
                    else
                    {
                        // Insertion simple du mot
                        insertion = suggestion.Mot;
                    }

                    // Si l'insertion correspond à une instruction simple, ajouter automatiquement un point-virgule
                    if (DoitAjouterPointVirgule(suggestion, insertion))
                    {
                        // Ajouter ; si pas déjà présent
                        if (!insertion.TrimEnd().EndsWith(";"))
                            insertion = insertion + ";";
                        // Ajouter un espace après le point-virgule pour confort de saisie
                        insertion = insertion + " ";
                    }

                    _rtbCode.SelectedText = insertion;

                    // Positionner le curseur au bon endroit
                    PositionnerCurseurApresInsertion(suggestion, positionDebut + insertion.Length);

                    _lstSuggestion.Visible = false;
                    _rtbCode.Focus();
                }
            }
        }

        private bool DoitAjouterPointVirgule(Suggestion suggestion, string insertion)
        {
            if (suggestion == null) return false;

            // Ajouter point-virgule pour les instructions simples (entrées/sorties, opérateur affectation, affectation directe)
            var cat = (suggestion.Categorie ?? string.Empty).ToLowerInvariant();
            if (cat == "es" || cat == "opérateur" || cat == "type" ) return true;

            // Cas particuliers par mot
            var mot = (suggestion.Mot ?? string.Empty).ToLowerInvariant();
            if (mot == "ecrire" || mot == "lire" || mot == "<-" || mot == "retourne")
                return true;

            // Si la syntaxe ou le squelette ressemble à une instruction mono-ligne (contient "({" ou ne contient pas "\n"), on peut ajouter ;
            if (!string.IsNullOrEmpty(insertion) && !insertion.Contains("\n"))
                return true;

            return false;
        }

        // 🔥 AJOUTER CES MÉTHODES POUR LA GESTION DES SQUELETTES
        private string FormaterSquelette(Suggestion suggestion)
        {
            if (string.IsNullOrEmpty(suggestion.SqueletteCode))
                return suggestion.Mot + " ";

            var squelette = suggestion.SqueletteCode;

            // Remplacer les \n par de vrais sauts de ligne
            squelette = squelette.Replace("\\n", Environment.NewLine);

            // Remplacer les placeholders {0}, {1}, etc.
            if (!string.IsNullOrEmpty(suggestion.Parametres))
            {
                var parametres = suggestion.Parametres.Split(',');
                for (int i = 0; i < parametres.Length; i++)
                {
                    var valeurParDefaut = GetValeurParDefaut(parametres[i].Trim(), suggestion.Mot);
                    squelette = squelette.Replace("{" + i + "}", valeurParDefaut);
                }
            }

            return squelette;
        }

        private string GetValeurParDefaut(string parametre, string mot)
        {
            switch (parametre.ToLower())
            {
                case "nom":
                    return "Nom" + mot;
                case "variable":
                    return "maVariable";
                case "condition":
                    return "condition";
                case "message":
                    return "\"message\"";
                case "x":
                case "y":
                case "valeur":
                    return "0";
                case "début":
                    return "1";
                case "fin":
                    return "10";
                case "type_retour":
                    return "entier";
                case "paramètres":
                    return "param : entier";
                default:
                    return parametre;
            }
        }

        private void PositionnerCurseurApresInsertion(Suggestion suggestion, int nouvellePosition)
        {
            var texteInsere = _rtbCode.Text;

            // Pour les fonctions simples, placer le curseur entre les parenthèses
            if (suggestion.EstFonction && suggestion.Mot != "Si" && suggestion.Mot != "Pour" && suggestion.Mot != "Tant")
            {
                var indexParenthese = texteInsere.IndexOf('(', nouvellePosition - 20);
                if (indexParenthese != -1)
                {
                    _rtbCode.SelectionStart = indexParenthese + 1;
                    _rtbCode.SelectionLength = 0;
                    return;
                }
            }

            if (suggestion.Mot == "Si" || suggestion.Mot == "Tant" || suggestion.Mot == "Pour")
            {
                // Pour les structures, placer le curseur sur le premier placeholder
                var ligne = GetLigneActuelle();
                var indexCondition = ligne.IndexOf(' ') + 1;
                _rtbCode.SelectionStart = _rtbCode.SelectionStart - ligne.Length + indexCondition;
            }
            else if (suggestion.SqueletteCode.Contains("\\n"))
            {
                // Pour les structures multi-lignes, placer le curseur à la première position éditable
                var indexPremiereLigneVide = texteInsere.IndexOf("\n    \n", nouvellePosition - 30);
                if (indexPremiereLigneVide != -1)
                {
                    _rtbCode.SelectionStart = indexPremiereLigneVide + 5; // Après "\n    "
                }
            }
        }

        private string GetLigneActuelle()
        {
            var position = _rtbCode.SelectionStart;
            var texte = _rtbCode.Text;

            var debutLigne = texte.LastIndexOf('\n', position - 1) + 1;
            var finLigne = texte.IndexOf('\n', position);
            if (finLigne == -1) finLigne = texte.Length;

            return texte.Substring(debutLigne, finLigne - debutLigne);
        }

        private void RtbCode_KeyDown(object sender, KeyEventArgs e)
        {
            if (_lstSuggestion.Visible)
            {
                switch (e.KeyCode)
                {
                    case Keys.Down:
                        if (_lstSuggestion.SelectedIndex < _lstSuggestion.Items.Count - 1)
                            _lstSuggestion.SelectedIndex++;
                        e.Handled = true;
                        break;
                    case Keys.Up:
                        if (_lstSuggestion.SelectedIndex > 0)
                            _lstSuggestion.SelectedIndex--;
                        e.Handled = true;
                        break;
                    case Keys.Enter:
                    case Keys.Tab:
                        InsererSuggestion();
                        e.Handled = true;
                        break;
                    case Keys.Escape:
                        _lstSuggestion.Visible = false;
                        e.Handled = true;
                        break;
                }
            }
        }

        private void RtbCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!_lstSuggestion.Visible)
            {
                var caracteresDeclencheurs = new[] { '.', ':', ' ', '\t', '(' };
                if (caracteresDeclencheurs.Contains(e.KeyChar))
                {
                    // Petit délai pour laisser le temps à la saisie
                    var timer = new Timer { Interval = 50 };
                    timer.Tick += (s, args) => {
                        AfficherSuggestions();
                        timer.Stop();
                    };
                    timer.Start();
                }
            }
        }

        private void LstSuggestion_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                InsererSuggestion();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _lstSuggestion.Visible = false;
                _rtbCode.Focus();
                e.Handled = true;
            }
        }

        private void LstSuggestion_DoubleClick(object sender, EventArgs e)
        {
            InsererSuggestion();
        }

        private void LstSuggestion_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = 55;
        }

        private void LstSuggestion_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            e.DrawBackground();

            var suggestion = _lstSuggestion.Items[e.Index] as Suggestion;
            if (suggestion == null) return;

            // Fond alterné
            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
            {
                e.Graphics.FillRectangle(new SolidBrush(Color.LightBlue), e.Bounds);
            }
            else
            {
                e.Graphics.FillRectangle(new SolidBrush(e.Index % 2 == 0 ? Color.White : Color.WhiteSmoke), e.Bounds);
            }

            using (var fontGras = new Font(_lstSuggestion.Font, FontStyle.Bold))
            using (var fontNormal = new Font(_lstSuggestion.Font, FontStyle.Regular))
            using (var fontPetit = new Font(_lstSuggestion.Font.FontFamily, 8))
            {
                // Catégorie en haut à droite
                e.Graphics.DrawString(suggestion.Categorie, fontNormal, Brushes.DarkBlue,
                    e.Bounds.X + 300, e.Bounds.Y + 5);

                // Mot principal
                e.Graphics.DrawString(suggestion.Mot, fontGras, Brushes.Black,
                    e.Bounds.X + 10, e.Bounds.Y + 5);

                // Description
                e.Graphics.DrawString(suggestion.Description, fontNormal, Brushes.Gray,
                    e.Bounds.X + 10, e.Bounds.Y + 25);

                // Syntaxe
                e.Graphics.DrawString($"Syntaxe: {suggestion.Syntaxe}", fontPetit, Brushes.DarkGreen,
                    e.Bounds.X + 10, e.Bounds.Y + 40);
            }

            e.DrawFocusRectangle();
        }
    }
}