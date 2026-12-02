using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Outils;
using ScintillaNET;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Outils de l'éditeur ajoutés en version 4 :
    /// - correctifs automatiques des erreurs (Ctrl+. ou clic sur « Corriger » dans Problèmes) ;
    /// - points d'arrêt dans la marge (clic ou F9) ;
    /// - mise en forme du code (Ctrl+Maj+F), renommage d'une variable partout (F2),
    ///   aller à la définition (F12 ou Ctrl+clic).
    /// </summary>
    public partial class EditeurCode
    {
        private const int MARQUEUR_POINT_ARRET = 5;

        /// <summary>Les points d'arrêt ont changé (ajout, retrait, ou lignes déplacées par une modification).</summary>
        public event EventHandler PointsArretChange;
        /// <summary>Message court à afficher dans la barre d'état (« 3 occurrences renommées »…).</summary>
        public event EventHandler<string> Notification;

        private ContextMenuStrip _menuCorrectifs;

        private void ConfigurerOutils()
        {
            Markers[MARQUEUR_POINT_ARRET].Symbol = MarkerSymbol.Circle;
            Margins[MARGE_SYMBOLES].Mask |= 1u << MARQUEUR_POINT_ARRET;
            Margins[MARGE_SYMBOLES].Cursor = MarginCursor.Arrow;
            // Les erreurs passent en petits carrés : le rond plein est réservé aux points d'arrêt (convention des IDE)
            Markers[MARQUEUR_ERREUR].Symbol = MarkerSymbol.SmallRect;
            Markers[MARQUEUR_AVERT].Symbol = MarkerSymbol.SmallRect;

            // Les marques suivent les lignes quand on tape : on prévient quand le nombre de lignes change
            int dernierNombreLignes = 0;
            TextChanged += (s, e) =>
            {
                if (Lines.Count == dernierNombreLignes) return;
                dernierNombreLignes = Lines.Count;
                if (_nbPointsArret > 0) PointsArretChange?.Invoke(this, EventArgs.Empty);
            };
            MouseDown += SurClicSouris;
        }

        private void AppliquerThemeOutils(Theme t)
        {
            var rouge = t.EstSombre ? Color.FromArgb(240, 82, 82) : Color.FromArgb(209, 52, 56);
            Markers[MARQUEUR_POINT_ARRET].SetBackColor(rouge);
            Markers[MARQUEUR_POINT_ARRET].SetForeColor(rouge);
        }

        // ══════════════════════════════════════════════════════════════════
        // Points d'arrêt
        // ══════════════════════════════════════════════════════════════════

        private int _nbPointsArret;

        /// <summary>Lignes portant un point d'arrêt (à partir de 1).</summary>
        public IReadOnlyList<int> PointsArret
        {
            get
            {
                var res = new List<int>();
                if (_nbPointsArret == 0) return res;
                int l = 0;
                while (l < Lines.Count && (l = Lines[l].MarkerNext(1u << MARQUEUR_POINT_ARRET)) >= 0)
                {
                    res.Add(l + 1);
                    l++;
                }
                _nbPointsArret = res.Count;
                return res;
            }
        }

        /// <summary>Ajoute ou retire le point d'arrêt de la ligne (à partir de 0 ; -1 = ligne du curseur).</summary>
        public void BasculerPointArret(int ligne = -1)
        {
            if (ligne < 0) ligne = CurrentLine;
            if (ligne < 0 || ligne >= Lines.Count) return;
            var l = Lines[ligne];
            if ((l.MarkerGet() & (1u << MARQUEUR_POINT_ARRET)) != 0) { l.MarkerDelete(MARQUEUR_POINT_ARRET); _nbPointsArret = Math.Max(0, _nbPointsArret - 1); }
            else
            {
                // Une ligne vide ou un commentaire ne s'exécute jamais : on place le point sur la prochaine instruction
                int cible = ligne;
                while (cible < Lines.Count && EstLigneSansInstruction(Lines[cible].Text)) cible++;
                if (cible >= Lines.Count) cible = ligne;
                if ((Lines[cible].MarkerGet() & (1u << MARQUEUR_POINT_ARRET)) == 0)
                {
                    Lines[cible].MarkerAdd(MARQUEUR_POINT_ARRET);
                    _nbPointsArret++;
                }
            }
            PointsArretChange?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Remplace tous les points d'arrêt (lignes à partir de 1), par exemple en revenant sur un fichier.</summary>
        public void DefinirPointsArret(IEnumerable<int> lignes)
        {
            MarkerDeleteAll(MARQUEUR_POINT_ARRET);
            _nbPointsArret = 0;
            foreach (int l in (lignes ?? Enumerable.Empty<int>()).Distinct())
                if (l >= 1 && l <= Lines.Count) { Lines[l - 1].MarkerAdd(MARQUEUR_POINT_ARRET); _nbPointsArret++; }
            PointsArretChange?.Invoke(this, EventArgs.Empty);
        }

        public void SupprimerPointsArret()
        {
            MarkerDeleteAll(MARQUEUR_POINT_ARRET);
            _nbPointsArret = 0;
            PointsArretChange?.Invoke(this, EventArgs.Empty);
        }

        private static bool EstLigneSansInstruction(string ligne)
        {
            string t = ligne.Trim();
            return t.Length == 0 || t.StartsWith("//") || t.StartsWith("#");
        }

        // ══════════════════════════════════════════════════════════════════
        // Correctifs
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Correctifs proposés pour la ligne (à partir de 0 ; -1 = ligne du curseur).</summary>
        public List<Correctif> CorrectifsDeLaLigne(int ligne = -1)
        {
            if (ligne < 0) ligne = CurrentLine;
            return _diagnostics.Where(d => d.Ligne - 1 == ligne).SelectMany(d => d.Correctifs).ToList();
        }

        private static readonly Regex MotsAnglais = new Regex(@"\b(Begin|EndIf|EndFor|EndWhile|Print|Algorithm|Then|Until|EndFunction|EndProcedure)\b", RegexOptions.IgnoreCase);
        private static readonly Regex MotsFrancais = new Regex(@"\b(Debut|Début|FinSi|FinPour|FinTantQue|Ecrire|Afficher|Algorithme|Alors|Jusqu|FinFonction|FinProcedure)\b", RegexOptions.IgnoreCase);

        /// <summary>Vrai si le code de l'éditeur utilise surtout les mots-clés anglais.</summary>
        private bool CodeEnAnglais()
        {
            string t = TextLength > 50_000 ? GetTextRange(0, 50_000) : Text;
            int en = MotsAnglais.Matches(t).Count, fr = MotsFrancais.Matches(t).Count;
            return en > fr || (en == fr && Libelles.Anglais);
        }

        /// <summary>Applique le correctif (une seule opération annulable) ; faux si le code a changé entre-temps.</summary>
        public bool AppliquerCorrectif(Correctif c)
        {
            if (c == null || ReadOnly) return false;
            if (!c.Calculer(Text, out int debut, out int longueur, out string texte)) return false;
            // Code écrit avec les mots-clés anglais : le texte inséré (FinSi, Retourne, Ecrire…) l'est aussi
            if (CodeEnAnglais() && !string.IsNullOrEmpty(texte)) texte = AlgoCraft.Core.Lexique.TraducteurMotsCles.VersAnglais(texte);
            BeginUndoAction();
            try
            {
                SetTargetRange(debut, debut + longueur);
                ReplaceTarget(texte);
            }
            finally { EndUndoAction(); }
            int fin = debut + texte.Length;
            GotoPosition(Math.Min(fin, TextLength));
            ScrollCaret();
            return true;
        }

        /// <summary>
        /// Ctrl+. (Édition › Corriger) : menu de l'ampoule pour la ligne du curseur, ou pour le problème le plus proche.
        /// Version 4.12 : le menu explique toujours le problème (message et conseil) et propose les corrections
        /// automatiques disponibles ; quand il n'y en a pas, il le dit et donne la marche à suivre, au lieu de
        /// seulement déplacer le curseur.
        /// </summary>
        public void AfficherCorrectifs()
        {
            bool en = Libelles.Anglais;
            int ligne = CurrentLine;
            var diags = _diagnostics.Where(d => d.Ligne - 1 == ligne).OrderBy(d => d.Gravite == Gravite.Erreur ? 0 : 1).ToList();
            if (diags.Count == 0)
            {
                // Rien sur cette ligne : on va au problème suivant (le premier après le curseur, sinon le premier du fichier)
                var suivant = _diagnostics.Where(d => d.Position.EstConnue)
                                          .OrderBy(d => d.Ligne - 1 > ligne ? 0 : 1).ThenBy(d => d.Gravite == Gravite.Erreur ? 0 : 1).ThenBy(d => d.Ligne).FirstOrDefault();
                if (suivant == null)
                {
                    Notification?.Invoke(this, en ? "No problem found: nothing to fix. (F7 checks the algorithm again.)"
                                                  : "Aucun problème détecté : rien à corriger. (F7 relance la vérification.)");
                    return;
                }
                AllerA(suivant.Ligne, suivant.Colonne);
                ligne = suivant.Ligne - 1;
                diags = _diagnostics.Where(d => d.Ligne - 1 == ligne).OrderBy(d => d.Gravite == Gravite.Erreur ? 0 : 1).ToList();
            }

            _menuCorrectifs?.Dispose();
            _menuCorrectifs = new ContextMenuStrip { ShowImageMargin = true, MaximumSize = new Size(640, 0) };
            var gras = new Font(Font.FontFamily, 9f, FontStyle.Bold);
            var italique = new Font(Font.FontFamily, 9f, FontStyle.Italic);
            var vus = new HashSet<string>();
            int nbCorrectifs = 0;
            foreach (var d in diags.Take(4))
            {
                if (_menuCorrectifs.Items.Count > 0) _menuCorrectifs.Items.Add(new ToolStripSeparator());
                bool erreur = d.Gravite == Gravite.Erreur;
                // 1. Le problème
                var titre = new ToolStripMenuItem(Couper((erreur ? (en ? "Error: " : "Erreur : ") : (en ? "Warning: " : "Avertissement : ")) + d.Message, 90),
                    Icones.Image(erreur ? Icones.Erreur : Icones.Avertissement, erreur ? _theme.Erreur : _theme.Avertissement, 16))
                { Font = gras, ToolTipText = en ? "Click to copy the message" : "Cliquer pour copier le message" };
                var dd = d;
                titre.Click += (s, e) =>
                {
                    try { Clipboard.SetText(dd.ToString()); Notification?.Invoke(this, en ? "Message copied." : "Message copié."); } catch { }
                };
                _menuCorrectifs.Items.Add(titre);
                // 2. Le conseil
                if (!string.IsNullOrWhiteSpace(d.Conseil))
                    _menuCorrectifs.Items.Add(new ToolStripMenuItem(Couper((en ? "Tip: " : "Conseil : ") + d.Conseil, 90), Icones.Image(Icones.Info, _theme.Info, 16))
                    { Font = italique, Enabled = true });
                // 3. Les corrections automatiques
                int avant = nbCorrectifs;
                foreach (var c in d.Correctifs)
                {
                    if (!vus.Add(c.Titre)) continue;
                    var item = new ToolStripMenuItem((en ? "Fix: " : "Corriger : ") + c.Titre, Icones.Image(Icones.Ampoule, _theme.Avertissement, 16));
                    var cc = c;
                    item.Click += (s, e) =>
                    {
                        if (!AppliquerCorrectif(cc))
                            Notification?.Invoke(this, en ? "The code has changed: run the check again (F7)." : "Le code a changé : relancez la vérification (F7).");
                    };
                    _menuCorrectifs.Items.Add(item);
                    nbCorrectifs++;
                }
                if (nbCorrectifs == avant)
                    _menuCorrectifs.Items.Add(new ToolStripMenuItem(en ? "No automatic fix for this problem: follow the tip above." : "Pas de correction automatique pour ce problème : suivez le conseil ci-dessus.")
                    { Enabled = false });
            }
            // 4. Navigation
            int autres = _diagnostics.Count(d => d.Position.EstConnue && d.Ligne - 1 != ligne);
            if (autres > 0)
            {
                _menuCorrectifs.Items.Add(new ToolStripSeparator());
                var suivantItem = new ToolStripMenuItem(en ? $"Go to the next problem ({autres} more)" : $"Aller au problème suivant ({autres} autre(s))", Icones.Image(Icones.Suivant, _theme.Texte, 16));
                int l0 = ligne;
                suivantItem.Click += (s, e) =>
                {
                    var p = _diagnostics.Where(d => d.Position.EstConnue && d.Ligne - 1 != l0)
                                        .OrderBy(d => d.Ligne - 1 > l0 ? 0 : 1).ThenBy(d => d.Ligne).FirstOrDefault();
                    if (p != null) { AllerA(p.Ligne, p.Colonne); BeginInvoke(new Action(AfficherCorrectifs)); }
                };
                _menuCorrectifs.Items.Add(suivantItem);
            }
            ThemeManager.Appliquer(_menuCorrectifs, _theme);   // après l'ajout des éléments : ils prennent aussi les couleurs du thème
            int pos = CurrentPosition;
            var pt = new Point(PointXFromPosition(pos), PointYFromPosition(pos) + Lines[LineFromPosition(pos)].Height);
            _menuCorrectifs.Show(this, pt);
            // La première correction est présélectionnée : Entrée l'applique directement
            var premiere = _menuCorrectifs.Items.OfType<ToolStripMenuItem>().FirstOrDefault(x => x.Text.StartsWith(en ? "Fix: " : "Corriger : "));
            (premiere ?? _menuCorrectifs.Items.OfType<ToolStripMenuItem>().FirstOrDefault())?.Select();
        }

        /// <summary>Coupe un texte long en plusieurs lignes pour le menu.</summary>
        private static string Couper(string texte, int largeur)
        {
            if (string.IsNullOrEmpty(texte) || texte.Length <= largeur) return texte?.Replace("&", "&&");
            var sb = new StringBuilder();
            int n = 0;
            foreach (var mot in texte.Split(' '))
            {
                if (n > 0 && n + mot.Length + 1 > largeur) { sb.Append('\n'); n = 0; }
                else if (n > 0) { sb.Append(' '); n++; }
                sb.Append(mot);
                n += mot.Length;
            }
            return sb.ToString().Replace("&", "&&");
        }

        // ══════════════════════════════════════════════════════════════════
        // Mise en forme
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Met en forme tout le code (Ctrl+Maj+F) ; le curseur reste sur la même ligne. Faux si rien n'a changé.</summary>
        /// <param name="silencieux">Version 5 : mise en forme à l'enregistrement, sans message « déjà bien mis en forme ».</param>
        public bool Formater(bool silencieux = false)
        {
            if (ReadOnly) return false;
            string avant = Text;
            string apres = Formateur.Formater(avant, new Formateur.Options { Indentation = IndentWidth });
            if (apres == avant)
            {
                if (!silencieux) Notification?.Invoke(this, Libelles.Anglais ? "The code is already formatted." : "Le code est déjà bien mis en forme.");
                return false;
            }
            int ligne = CurrentLine, premiere = FirstVisibleLine;
            int colonne = CurrentPosition - Lines[ligne].IndentPosition;
            var points = PointsArret;
            var lignesAvant = avant.Replace("\r\n", "\n").Split('\n');
            var lignesApres = apres.Replace("\r\n", "\n").Split('\n');
            BeginUndoAction();
            try
            {
                if (lignesAvant.Length == lignesApres.Length)
                {
                    // Même nombre de lignes : seules les lignes changées sont remplacées (points d'arrêt et repères conservés)
                    for (int l = lignesAvant.Length - 1; l >= 0; l--)
                    {
                        if (lignesAvant[l] == lignesApres[l]) continue;
                        int debut = Lines[l].Position;
                        int fin = Lines[l].EndPosition - LongueurFinLigne(l);
                        SetTargetRange(debut, fin);
                        ReplaceTarget(lignesApres[l]);
                    }
                }
                else
                {
                    TargetWholeDocument();
                    ReplaceTarget(apres);
                    // Lignes vides retirées : la k-ième ligne non vide reste la k-ième ligne non vide
                    var correspondance = CorrespondanceLignes(lignesAvant, lignesApres);
                    DefinirPointsArret(points.Select(p => correspondance.TryGetValue(p - 1, out int n) ? n + 1 : -1).Where(p => p > 0));
                    ligne = correspondance.TryGetValue(ligne, out int nl) ? nl : ligne;
                }
            }
            finally { EndUndoAction(); }
            ligne = Math.Min(ligne, Lines.Count - 1);
            GotoPosition(Math.Min(Lines[ligne].IndentPosition + Math.Max(0, colonne), Lines[ligne].EndPosition));
            FirstVisibleLine = premiere;
            Notification?.Invoke(this, Libelles.Anglais ? "Code formatted (Ctrl+Z to undo)." : "Code mis en forme (Ctrl+Z pour annuler).");
            return true;
        }

        /// <summary>Ligne d'origine → ligne mise en forme, en suivant l'ordre des lignes non vides (le formateur n'en ajoute ni n'en fusionne).</summary>
        private static Dictionary<int, int> CorrespondanceLignes(string[] avant, string[] apres)
        {
            var res = new Dictionary<int, int>();
            int j = 0;
            for (int i = 0; i < avant.Length; i++)
            {
                if (avant[i].Trim().Length == 0) continue;
                while (j < apres.Length && apres[j].Trim().Length == 0) j++;
                if (j >= apres.Length) break;
                res[i] = j++;
            }
            return res;
        }

        // ══════════════════════════════════════════════════════════════════
        // Renommer / aller à la définition
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Nom sous le curseur (ou à la position donnée), avec sa position ; null si ce n'est pas un nom.</summary>
        public string NomAuCurseur(int position = -1)
        {
            if (position < 0) position = CurrentPosition;
            int ligne = LineFromPosition(position);
            int colonne = position - Lines[ligne].Position + 1;
            return Navigation.NomA(Text, ligne + 1, colonne, out _);
        }

        /// <summary>F12 / Ctrl+clic : place le curseur sur la définition du nom (variable, constante, paramètre, fonction…).</summary>
        public bool AllerALaDefinition(int position = -1)
        {
            if (position < 0) position = CurrentPosition;
            string nom = NomAuCurseur(position);
            if (nom == null) return false;
            var d = Navigation.TrouverDefinition(Text, nom, LineFromPosition(position) + 1);
            if (d == null)
            {
                Notification?.Invoke(this, Navigation.EstMotCle(nom)
                    ? (Libelles.Anglais ? $"« {nom} » is a keyword." : $"« {nom} » est un mot-clé du langage.")
                    : (Libelles.Anglais ? $"No definition found for « {nom} »." : $"Aucune définition trouvée pour « {nom} »."));
                return false;
            }
            AllerA(d.Emplacement.Ligne, d.Emplacement.Colonne);
            int debut = Lines[d.Emplacement.Ligne - 1].Position + d.Emplacement.Colonne - 1;
            SetSelection(debut + d.Emplacement.Longueur, debut);
            Notification?.Invoke(this, DecrireDefinition(d));
            return true;
        }

        /// <summary>
        /// Version 5 — Maj+F12 « Rechercher toutes les références » (comme VS Code) : toutes les occurrences du nom
        /// sous le curseur sont surlignées, et une liste « ligne N : … » permet d'y aller. Respecte la portée :
        /// une variable locale n'est cherchée que dans sa fonction.
        /// </summary>
        public int AfficherReferences(int position = -1)
        {
            if (position < 0) position = CurrentPosition;
            string nom = NomAuCurseur(position);
            if (nom == null || Navigation.EstMotCle(nom))
            {
                Notification?.Invoke(this, Libelles.Anglais ? "Place the cursor on a variable, a function or a constant." : "Placez le curseur sur une variable, une fonction ou une constante.");
                return 0;
            }
            var occ = Navigation.Occurrences(Text, nom, LineFromPosition(position) + 1);
            IndicatorCurrent = IndicateurRecherche;
            IndicatorClearRange(0, TextLength);
            foreach (var o in occ)
                if (o.Ligne - 1 < Lines.Count) IndicatorFillRange(Lines[o.Ligne - 1].Position + o.Colonne - 1, o.Longueur);

            var menu = new ContextMenuStrip { ShowImageMargin = false };
            ThemeManager.Appliquer(menu);
            menu.Items.Add(new ToolStripLabel((Libelles.Anglais ? $"{occ.Count} reference(s) to « {nom} »" : $"{occ.Count} référence(s) à « {nom} »")) { Font = new Font(Font, FontStyle.Bold) });
            menu.Items.Add(new ToolStripSeparator());
            foreach (var o in occ.Take(40))
            {
                var e = o;
                string texte = e.Ligne - 1 < Lines.Count ? Lines[e.Ligne - 1].Text.Trim() : "";
                if (texte.Length > 70) texte = texte.Substring(0, 69) + "…";
                menu.Items.Add($"{(Libelles.Anglais ? "line" : "ligne")} {e.Ligne,4} :  {texte}", null, (s, a) =>
                {
                    AllerA(e.Ligne, e.Colonne);
                    int debut = Lines[e.Ligne - 1].Position + e.Colonne - 1;
                    SetSelection(debut + e.Longueur, debut);
                    Focus();
                });
            }
            if (occ.Count > 40) menu.Items.Add(new ToolStripLabel(Libelles.Anglais ? $"… and {occ.Count - 40} more" : $"… et {occ.Count - 40} autre(s)"));
            menu.Closed += (s, a) => BeginInvoke((Action)(() => { IndicatorCurrent = IndicateurRecherche; IndicatorClearRange(0, TextLength); }));
            menu.Show(this, new Point(PointXFromPosition(position), PointYFromPosition(position) + Lines[LineFromPosition(position)].Height));
            return occ.Count;
        }

        private static string DecrireDefinition(Navigation.Definition d)
        {
            bool en = Libelles.Anglais;
            string quoi = d.Genre switch
            {
                Navigation.GenreDefinition.Variable => en ? "variable" : "variable",
                Navigation.GenreDefinition.Constante => en ? "constant" : "constante",
                Navigation.GenreDefinition.Parametre => en ? $"parameter of {d.Routine}" : $"paramètre de {d.Routine}",
                Navigation.GenreDefinition.VariableLocale => en ? $"local variable of {d.Routine}" : $"variable locale de {d.Routine}",
                Navigation.GenreDefinition.Fonction => en ? "function" : "fonction",
                Navigation.GenreDefinition.Procedure => en ? "procedure" : "procédure",
                _ => "structure"
            };
            return en ? $"Definition of « {d.Nom} » ({quoi}), line {d.Emplacement.Ligne}"
                      : $"Définition de « {d.Nom} » ({quoi}), ligne {d.Emplacement.Ligne}";
        }

        /// <summary>Renomme toutes les occurrences du nom (en une seule opération annulable) ; renvoie leur nombre.</summary>
        public int Renommer(string ancien, string nouveau, int ligneReference)
        {
            if (ReadOnly || string.IsNullOrEmpty(ancien) || !Navigation.EstIdentifiant(nouveau)) return 0;
            var occurrences = Navigation.Occurrences(Text, ancien, ligneReference + 1);
            if (occurrences.Count == 0) return 0;
            int ligneCurseur = CurrentLine, colonne = CurrentPosition - Lines[CurrentLine].Position;
            BeginUndoAction();
            try
            {
                // De la fin vers le début : les positions des occurrences précédentes ne bougent pas
                foreach (var o in occurrences.OrderByDescending(o => o.Ligne).ThenByDescending(o => o.Colonne))
                {
                    int debut = Lines[o.Ligne - 1].Position + o.Colonne - 1;
                    SetTargetRange(debut, debut + o.Longueur);
                    ReplaceTarget(nouveau);
                }
            }
            finally { EndUndoAction(); }
            GotoPosition(Math.Min(Lines[ligneCurseur].Position + colonne, Lines[ligneCurseur].EndPosition));
            return occurrences.Count;
        }

        /// <summary>F2 : demande le nouveau nom puis renomme partout (portée respectée).</summary>
        public void DemanderRenommage()
        {
            bool en = Libelles.Anglais;
            int position = CurrentPosition;
            string nom = NomAuCurseur(position);
            if (nom == null || Navigation.EstMotCle(nom))
            {
                Notification?.Invoke(this, en ? "Place the cursor on a variable, constant or function name, then press F2."
                                              : "Placez le curseur sur un nom de variable, de constante ou de fonction, puis appuyez sur F2.");
                return;
            }
            int ligne = LineFromPosition(position);
            int nb = Navigation.Occurrences(Text, nom, ligne + 1).Count;
            string nouveau = FenetreSaisie.Demander(FindForm(),
                en ? "Rename" : "Renommer",
                en ? $"New name for « {nom} » ({nb} occurrence(s)):" : $"Nouveau nom pour « {nom} » ({nb} occurrence(s)) :",
                nom, Navigation.EstIdentifiant,
                en ? "A name starts with a letter and contains only letters, digits and _." : "Un nom commence par une lettre et ne contient que des lettres, des chiffres et _.");
            if (string.IsNullOrEmpty(nouveau) || nouveau == nom) return;
            if (Navigation.EstMotCle(nouveau))
            {
                Notification?.Invoke(this, en ? $"« {nouveau} » is a keyword." : $"« {nouveau} » est un mot-clé : choisissez un autre nom.");
                return;
            }
            int n = Renommer(nom, nouveau, ligne);
            Notification?.Invoke(this, en ? $"{n} occurrence(s) renamed (Ctrl+Z to undo)." : $"{n} occurrence(s) renommée(s) (Ctrl+Z pour annuler).");
        }

        private void SurClicSouris(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || (ModifierKeys & Keys.Control) == 0) return;
            int pos = CharPositionFromPointClose(e.X, e.Y);
            if (pos < 0) return;
            // Ctrl+clic sur un nom : aller à sa définition (après le traitement du clic par Scintilla)
            BeginInvoke((Action)(() => AllerALaDefinition(pos)));
        }

        /// <summary>Raccourcis des outils ; vrai si la touche a été traitée.</summary>
        private bool TraiterToucheOutils(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.OemPeriod:
                    AfficherCorrectifs(); return true;
                case Keys.F9:
                    BasculerPointArret(); return true;
                case Keys.F2:
                    DemanderRenommage(); return true;
                case Keys.F12:
                    AllerALaDefinition(); return true;
                case Keys.Control | Keys.Shift | Keys.F:
                    Formater(); return true;
            }
            return false;
        }
    }
}
