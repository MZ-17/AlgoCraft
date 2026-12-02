using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Diagnostics;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Commandes d'édition inspirées de Visual Studio Code (version 4.12), avec les mêmes raccourcis :
    ///  • Alt+↑ / Alt+↓ : déplacer la ligne (ou les lignes sélectionnées) ;
    ///  • Maj+Alt+↑ / Maj+Alt+↓ : copier la ligne au-dessus / au-dessous ;
    ///  • Ctrl+Alt+↑ / Ctrl+Alt+↓ : ajouter un curseur au-dessus / au-dessous (multi-curseur, Échap pour en sortir) ;
    ///  • Ctrl+Maj+L : sélectionner toutes les occurrences du mot ; Ctrl+Alt+D : ajouter l'occurrence suivante ;
    ///  • Ctrl+L : sélectionner la ligne ; F8 / Maj+F8 : problème suivant / précédent ;
    ///  • Ctrl+Maj+[ / Ctrl+Maj+] : replier / déplier le bloc ; Alt+Z : retour automatique à la ligne ;
    ///  • Ctrl+Maj+\ : aller à la parenthèse correspondante.
    /// Toutes ces commandes sont aussi dans la palette de commandes (Ctrl+Maj+P).
    /// </summary>
    public partial class EditeurCode
    {
        /// <summary>Commande de l'éditeur pour la palette de commandes.</summary>
        public sealed class CommandeEditeur
        {
            public string Fr, En, Raccourci;
            public Action Action;
            public string Titre => Libelles.Anglais ? En : Fr;
        }

        /// <summary>Raccourcis « VS Code » ; vrai si la touche a été traitée.</summary>
        private bool TraiterToucheVSCode(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Alt | Keys.Up: DeplacerLignes(-1); return true;
                case Keys.Alt | Keys.Down: DeplacerLignes(+1); return true;
                case Keys.Shift | Keys.Alt | Keys.Up: CopierLignes(-1); return true;
                case Keys.Shift | Keys.Alt | Keys.Down: CopierLignes(+1); return true;
                case Keys.Control | Keys.Alt | Keys.Up: AjouterCurseur(-1); return true;
                case Keys.Control | Keys.Alt | Keys.Down: AjouterCurseur(+1); return true;
                case Keys.Control | Keys.Shift | Keys.L: SelectionnerToutesOccurrences(); return true;
                case Keys.Control | Keys.Alt | Keys.D: AjouterOccurrenceSuivante(); return true;
                case Keys.Control | Keys.L: SelectionnerLigne(); return true;
                case Keys.F8: AllerAuProbleme(+1); return true;
                case Keys.Shift | Keys.F8: AllerAuProbleme(-1); return true;
                case Keys.Control | Keys.Shift | Keys.OemOpenBrackets: ReplierBloc(true); return true;
                case Keys.Control | Keys.Shift | Keys.OemCloseBrackets: ReplierBloc(false); return true;
                case Keys.Alt | Keys.Z: BasculerRetourALaLigne(); return true;
                case Keys.Control | Keys.Shift | Keys.OemBackslash:
                case Keys.Control | Keys.Shift | Keys.Oem5: AllerParentheseCorrespondante(); return true;
                case Keys.Escape when Selections.Count > 1:
                    SetEmptySelection(CurrentPosition); return true;
            }
            return false;
        }

        /// <summary>Liste des commandes d'édition (palette de commandes).</summary>
        public IReadOnlyList<CommandeEditeur> CommandesEditeur() => new List<CommandeEditeur>
        {
            new CommandeEditeur { Fr = "Déplacer la ligne vers le haut", En = "Move line up", Raccourci = "Alt+↑", Action = () => DeplacerLignes(-1) },
            new CommandeEditeur { Fr = "Déplacer la ligne vers le bas", En = "Move line down", Raccourci = "Alt+↓", Action = () => DeplacerLignes(+1) },
            new CommandeEditeur { Fr = "Copier la ligne au-dessus", En = "Copy line up", Raccourci = "Maj+Alt+↑", Action = () => CopierLignes(-1) },
            new CommandeEditeur { Fr = "Copier la ligne au-dessous", En = "Copy line down", Raccourci = "Maj+Alt+↓", Action = () => CopierLignes(+1) },
            new CommandeEditeur { Fr = "Dupliquer la ligne", En = "Duplicate line", Raccourci = "Ctrl+D", Action = DupliquerLigne },
            new CommandeEditeur { Fr = "Supprimer la ligne", En = "Delete line", Raccourci = "Ctrl+Maj+K", Action = SupprimerLigne },
            new CommandeEditeur { Fr = "Ajouter un curseur au-dessus", En = "Add cursor above", Raccourci = "Ctrl+Alt+↑", Action = () => AjouterCurseur(-1) },
            new CommandeEditeur { Fr = "Ajouter un curseur au-dessous", En = "Add cursor below", Raccourci = "Ctrl+Alt+↓", Action = () => AjouterCurseur(+1) },
            new CommandeEditeur { Fr = "Sélectionner toutes les occurrences", En = "Select all occurrences", Raccourci = "Ctrl+Maj+L", Action = SelectionnerToutesOccurrences },
            new CommandeEditeur { Fr = "Ajouter l'occurrence suivante à la sélection", En = "Add next occurrence to selection", Raccourci = "Ctrl+Alt+D", Action = AjouterOccurrenceSuivante },
            new CommandeEditeur { Fr = "Sélectionner la ligne", En = "Select line", Raccourci = "Ctrl+L", Action = SelectionnerLigne },
            new CommandeEditeur { Fr = "Commenter / décommenter", En = "Toggle comment", Raccourci = "Ctrl+K", Action = BasculerCommentaire },
            new CommandeEditeur { Fr = "Problème suivant", En = "Next problem", Raccourci = "F8", Action = () => AllerAuProbleme(+1) },
            new CommandeEditeur { Fr = "Problème précédent", En = "Previous problem", Raccourci = "Maj+F8", Action = () => AllerAuProbleme(-1) },
            new CommandeEditeur { Fr = "Replier le bloc", En = "Fold block", Raccourci = "Ctrl+Maj+[", Action = () => ReplierBloc(true) },
            new CommandeEditeur { Fr = "Déplier le bloc", En = "Unfold block", Raccourci = "Ctrl+Maj+]", Action = () => ReplierBloc(false) },
            new CommandeEditeur { Fr = "Tout replier", En = "Fold all", Raccourci = "", Action = () => FoldAll(FoldAction.Contract) },
            new CommandeEditeur { Fr = "Tout déplier", En = "Unfold all", Raccourci = "", Action = () => FoldAll(FoldAction.Expand) },
            new CommandeEditeur { Fr = "Retour automatique à la ligne (activer / désactiver)", En = "Toggle word wrap", Raccourci = "Alt+Z", Action = BasculerRetourALaLigne },
            new CommandeEditeur { Fr = "Afficher les espaces (activer / désactiver)", En = "Toggle render whitespace", Raccourci = "", Action = BasculerEspaces },
            new CommandeEditeur { Fr = "Aller à la parenthèse correspondante", En = "Go to matching bracket", Raccourci = "Ctrl+Maj+\\", Action = AllerParentheseCorrespondante },
            new CommandeEditeur { Fr = "Transformer en majuscules", En = "Transform to uppercase", Raccourci = "", Action = () => TransformerSelection(s => s.ToUpper(CultureInfo.CurrentCulture)) },
            new CommandeEditeur { Fr = "Transformer en minuscules", En = "Transform to lowercase", Raccourci = "", Action = () => TransformerSelection(s => s.ToLower(CultureInfo.CurrentCulture)) },
            new CommandeEditeur { Fr = "Trier les lignes sélectionnées", En = "Sort selected lines", Raccourci = "", Action = TrierLignes },
            new CommandeEditeur { Fr = "Supprimer les espaces en fin de ligne", En = "Trim trailing whitespace", Raccourci = "", Action = SupprimerEspacesFinaux },
            new CommandeEditeur { Fr = "Mettre en forme le code", En = "Format document", Raccourci = "Ctrl+Maj+F", Action = () => Formater() },
            new CommandeEditeur { Fr = "Renommer le symbole", En = "Rename symbol", Raccourci = "F2", Action = DemanderRenommage },
            new CommandeEditeur { Fr = "Aller à la définition", En = "Go to definition", Raccourci = "F12", Action = () => AllerALaDefinition() },
            new CommandeEditeur { Fr = "Afficher les corrections (ampoule)", En = "Quick fix (light bulb)", Raccourci = "Ctrl+.", Action = AfficherCorrectifs },
            new CommandeEditeur { Fr = "Basculer un point d'arrêt", En = "Toggle breakpoint", Raccourci = "F9", Action = () => BasculerPointArret() },
            new CommandeEditeur { Fr = "Zoom avant", En = "Zoom in", Raccourci = "Ctrl+molette", Action = () => ZoomIn() },
            new CommandeEditeur { Fr = "Zoom arrière", En = "Zoom out", Raccourci = "Ctrl+molette", Action = () => ZoomOut() },
            new CommandeEditeur { Fr = "Taille du texte par défaut", En = "Reset zoom", Raccourci = "", Action = () => Zoom = 0 },
        };

        // ── Lignes ───────────────────────────────────────────────────────

        private (int premiere, int derniere) LignesSelectionnees()
        {
            int a = LineFromPosition(SelectionStart), b = LineFromPosition(SelectionEnd);
            // Une sélection qui s'arrête au début d'une ligne n'inclut pas cette ligne
            if (b > a && SelectionEnd == Lines[b].Position) b--;
            return (a, b);
        }

        public void DeplacerLignes(int sens)
        {
            if (ReadOnly) return;
            var (a, b) = LignesSelectionnees();
            if ((sens < 0 && a == 0) || (sens > 0 && b >= Lines.Count - 1)) return;
            ExecuteCmd(sens < 0 ? Command.MoveSelectedLinesUp : Command.MoveSelectedLinesDown);
        }

        public void CopierLignes(int sens)
        {
            if (ReadOnly) return;
            var (a, b) = LignesSelectionnees();
            int debut = Lines[a].Position, fin = Lines[b].EndPosition;
            string bloc = GetTextRange(debut, fin - debut);
            bool finSansRetour = !bloc.EndsWith("\n");
            int selDebut = SelectionStart, selFin = SelectionEnd;
            BeginUndoAction();
            try
            {
                if (sens > 0)
                {
                    // La copie va sous le bloc ; la sélection suit la copie
                    string insertion = finSansRetour ? "\r\n" + bloc : bloc;
                    InsertText(fin, insertion);
                    int decalage = insertion.Length;
                    SetSelection(selFin + decalage, selDebut + decalage);
                }
                else
                {
                    InsertText(debut, finSansRetour ? bloc + "\r\n" : bloc);
                    SetSelection(selFin, selDebut);
                }
            }
            finally { EndUndoAction(); }
            ScrollCaret();
        }

        public void SelectionnerLigne()
        {
            var (a, b) = LignesSelectionnees();
            // Ctrl+L répété : la sélection s'étend à la ligne suivante
            if (SelectionStart != SelectionEnd && SelectionStart == Lines[a].Position && SelectionEnd == Lines[b].EndPosition && b < Lines.Count - 1) b++;
            SetSelection(Lines[b].EndPosition, Lines[a].Position);
        }

        private void TransformerSelection(Func<string, string> f)
        {
            if (ReadOnly || SelectionStart == SelectionEnd) return;
            int a = SelectionStart, b = SelectionEnd;
            ReplaceSelection(f(SelectedText));
            SetSelection(b, a);
        }

        private void TrierLignes()
        {
            if (ReadOnly) return;
            var (a, b) = LignesSelectionnees();
            if (b <= a) return;
            int debut = Lines[a].Position, fin = Lines[b].EndPosition - LongueurFinLigne(b);
            var lignes = GetTextRange(debut, fin - debut).Replace("\r\n", "\n").Split('\n').OrderBy(l => l.Trim(), StringComparer.CurrentCultureIgnoreCase).ToList();
            SetTargetRange(debut, fin);
            ReplaceTarget(string.Join("\r\n", lignes));
        }

        private void SupprimerEspacesFinaux()
        {
            if (ReadOnly) return;
            BeginUndoAction();
            try
            {
                for (int i = Lines.Count - 1; i >= 0; i--)
                {
                    string t = Lines[i].Text.TrimEnd('\r', '\n');
                    int n = t.Length - t.TrimEnd(' ', '\t').Length;
                    if (n == 0) continue;
                    int fin = Lines[i].Position + t.Length;
                    SetTargetRange(fin - n, fin);
                    ReplaceTarget("");
                }
            }
            finally { EndUndoAction(); }
        }

        // ── Multi-curseur ────────────────────────────────────────────────

        public void AjouterCurseur(int sens)
        {
            int pos = Selections[MainSelection].Caret;
            int ligne = LineFromPosition(pos) + sens;
            if (ligne < 0 || ligne >= Lines.Count) return;
            int colonne = GetColumn(pos);
            // Même colonne (les retraits sont faits d'espaces), sans dépasser la fin de la ligne
            int longueur = Lines[ligne].Text.TrimEnd('\r', '\n').Length;
            int nouvelle = Lines[ligne].Position + Math.Min(colonne, longueur);
            AddSelection(nouvelle, nouvelle);
            ScrollRange(nouvelle, nouvelle);
        }

        private void PreparerRechercheOccurrence()
        {
            // Sans sélection : le mot sous le curseur (mot entier, casse respectée)
            if (SelectionStart == SelectionEnd)
            {
                int d = WordStartPosition(CurrentPosition, true), f = WordEndPosition(CurrentPosition, true);
                if (f > d) SetSelection(f, d);
                SearchFlags = SearchFlags.MatchCase | SearchFlags.WholeWord;
            }
            else SearchFlags = SearchFlags.MatchCase;
            TargetWholeDocument();
        }

        public void SelectionnerToutesOccurrences()
        {
            PreparerRechercheOccurrence();
            if (SelectionStart == SelectionEnd) return;
            MultipleSelectAddEach();
            Notification?.Invoke(this, Libelles.Anglais ? $"{Selections.Count} occurrence(s) selected: type to change them all (Esc to stop)."
                                                        : $"{Selections.Count} occurrence(s) sélectionnée(s) : tapez pour les modifier toutes (Échap pour arrêter).");
        }

        public void AjouterOccurrenceSuivante()
        {
            bool vide = SelectionStart == SelectionEnd;
            PreparerRechercheOccurrence();
            if (vide || SelectionStart == SelectionEnd) return;   // premier appel : le mot est sélectionné
            MultipleSelectAddNext();
            ScrollRange(Selections[MainSelection].Anchor, Selections[MainSelection].Caret);
        }

        // ── Navigation ───────────────────────────────────────────────────

        /// <summary>F8 / Maj+F8 : problème suivant ou précédent (erreurs et avertissements), avec son message.</summary>
        public void AllerAuProbleme(int sens)
        {
            var connus = _diagnostics.Where(d => d.Position.EstConnue).OrderBy(d => d.Ligne).ThenBy(d => d.Colonne).ToList();
            if (connus.Count == 0)
            {
                Notification?.Invoke(this, Libelles.Anglais ? "No problem in this file." : "Aucun problème dans ce fichier.");
                return;
            }
            int ligne = CurrentLine + 1, colonne = GetColumn(CurrentPosition) + 1;
            Diagnostic cible = sens > 0
                ? connus.FirstOrDefault(d => d.Ligne > ligne || (d.Ligne == ligne && d.Colonne > colonne)) ?? connus[0]
                : connus.LastOrDefault(d => d.Ligne < ligne || (d.Ligne == ligne && d.Colonne < colonne)) ?? connus[^1];
            AllerA(cible.Ligne, cible.Colonne);
            int rang = connus.IndexOf(cible) + 1;
            Notification?.Invoke(this, $"{rang}/{connus.Count} — " + cible.Message);
        }

        private void ReplierBloc(bool replier)
        {
            int ligne = CurrentLine;
            // Ligne d'en-tête du bloc qui contient le curseur
            int entete = (Lines[ligne].FoldLevelFlags & FoldLevelFlags.Header) != 0 ? ligne : Lines[ligne].FoldParent;
            if (entete < 0) return;
            Lines[entete].FoldLine(replier ? FoldAction.Contract : FoldAction.Expand);
            if (replier) GotoPosition(Lines[entete].Position);
        }

        public void BasculerRetourALaLigne()
        {
            WrapMode = WrapMode == WrapMode.None ? WrapMode.Word : WrapMode.None;
            Notification?.Invoke(this, WrapMode == WrapMode.None
                ? (Libelles.Anglais ? "Word wrap: off" : "Retour automatique à la ligne : désactivé")
                : (Libelles.Anglais ? "Word wrap: on" : "Retour automatique à la ligne : activé"));
        }

        private void BasculerEspaces() =>
            ViewWhitespace = ViewWhitespace == WhitespaceMode.Invisible ? WhitespaceMode.VisibleAlways : WhitespaceMode.Invisible;

        private void AllerParentheseCorrespondante()
        {
            int pos = CurrentPosition;
            int correspondante = BraceMatch(pos);
            if (correspondante < 0 && pos > 0) correspondante = BraceMatch(pos - 1);
            if (correspondante >= 0) GotoPosition(correspondante);
        }
    }
}
