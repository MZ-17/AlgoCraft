using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Lexique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Améliorations de la version 3.1 (étape 6) regroupées dans un fichier à part :
    ///  • onglet « Variables » du panneau du bas : valeur finale de chaque variable après une exécution ;
    ///  • panneau « Structure » dans la barre latérale : algorithme, fonctions et procédures, clic = aller à la ligne ;
    ///  • reprise de la session : les fichiers ouverts à la fermeture sont rouverts au démarrage ;
    ///  • Édition › Mots-clés en anglais / en français (conversion du code de l'éditeur) ;
    ///  • Aide › Manuel d'utilisation (F1), Site web, Télécharger, Nous contacter.
    /// </summary>
    public partial class MainForm
    {
        private BarreOnglets.Onglet _ongletVariables;
        private readonly ListView _listeVariables = new ListView
        {
            Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None,
            HeaderStyle = ColumnHeaderStyle.Nonclickable, Font = new Font("Segoe UI", 9.5f), ShowItemToolTips = true
        };
        private readonly Label _variablesVide = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Tag = "secondaire", Font = new Font("Segoe UI", 9.5f) };
        private readonly Panel _panneauVariables = new Panel { Dock = DockStyle.Fill };

        private EnTetePanneau _enTeteStructure;
        private readonly ListBox _listeStructure = new ListBox
        {
            Dock = DockStyle.Top, BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, ItemHeight = 24, Height = 0
        };

        private sealed class ElementStructure
        {
            public string Texte, Detail, Glyphe;
            public int Ligne;
            public Func<Theme, Color> Couleur;
        }

        /// <summary>Appelé à la fin de InitializeApplication.</summary>
        private void InitialiserAmeliorations()
        {
            // ── Onglet Variables ─────────────────────────────────────────
            // Tailles à l'échelle du zoom Windows ; la colonne Valeur prend toute la largeur restante
            _listeStructure.ItemHeight = Math.Min(255, LogicalToDeviceUnits(24));
            _listeVariables.Columns.Add(L("variables.nom"), LogicalToDeviceUnits(150));
            _listeVariables.Columns.Add(L("variables.type"), LogicalToDeviceUnits(120));
            _listeVariables.Columns.Add(L("variables.valeur"), LogicalToDeviceUnits(420));
            _listeVariables.Resize += (s, e) =>
            {
                int reste = _listeVariables.ClientSize.Width - _listeVariables.Columns[0].Width - _listeVariables.Columns[1].Width - 4;
                if (reste > LogicalToDeviceUnits(120)) _listeVariables.Columns[2].Width = reste;
            };
            _panneauVariables.Controls.Add(_listeVariables);
            _panneauVariables.Controls.Add(_variablesVide);
            _variablesVide.Text = L("variables.vide");
            _listeVariables.Visible = false;
            // Le panneau doit être placé dans le panneau du bas, à côté de la console et des problèmes :
            // sans cela, l'onglet masquait la console sans rien afficher à la place.
            pnlBas.Controls.Add(_panneauVariables);
            pnlBas.Controls.SetChildIndex(_panneauVariables, 0);
            _ongletVariables = ongletsBas.Ajouter(L("panneau.variables"), Icones.Variables, _panneauVariables);
            _listeVariables.DoubleClick += (s, e) =>
            {
                if (_listeVariables.SelectedItems.Count == 0) return;
                var it = _listeVariables.SelectedItems[0];
                try { Clipboard.SetText($"{it.Text} = {it.SubItems[2].Text}"); Notifier(L("msg.copie")); } catch { }
            };

            // ── Panneau Structure (barre latérale) ───────────────────────
            _enTeteStructure = new EnTetePanneau { Dock = DockStyle.Top, Titre = L("panneau.structure"), Height = LogicalToDeviceUnits(32) };
            _listeStructure.DrawItem += DessinerElementStructure;
            _listeStructure.MouseClick += (s, e) =>
            {
                int i = _listeStructure.IndexFromPoint(e.Location);
                if (i >= 0 && _listeStructure.Items[i] is ElementStructure el && el.Ligne > 0) { editeur.AllerA(el.Ligne, 1); editeur.Focus(); }
            };
            pnlLateral.Controls.Add(_enTeteStructure);
            pnlLateral.Controls.Add(_listeStructure);
            // Ordre d'ancrage : Projet, fichiers, Structure, séparateur, palette
            pnlLateral.Controls.SetChildIndex(_listeStructure, pnlLateral.Controls.GetChildIndex(separateurLateral) + 1);
            pnlLateral.Controls.SetChildIndex(_enTeteStructure, pnlLateral.Controls.GetChildIndex(_listeStructure) + 1);
            AppliquerThemeAmeliorations(ThemeManager.Courant);
            InitialiserPalette();
            ConfigurerSectionsLaterales();
            InitialiserDessin();
            InitialiserProjets();
            InitialiserCommandes();
            InitialiserVersion4();
        }

        private bool _structureRepliee;

        /// <summary>
        /// Version 5.1 : Projet, Structure et Insertion rapide sont trois sections repliables, comme dans
        /// l'explorateur de VS Code (chevron ▾ / ▸, clic sur le titre). L'état est gardé dans les préférences.
        /// Les boutons d'en-tête (nouveau, ouvrir) n'apparaissent qu'au survol, pour une barre plus épurée.
        /// </summary>
        private void ConfigurerSectionsLaterales()
        {
            enTeteExplorateur.Repliable = true;
            enTeteExplorateur.ActionsAuSurvol = true;
            _enTeteStructure.Repliable = true;
            _enTeteStructure.TraitHaut = true;
            enTeteInsertion.Repliable = true;
            separateurLateral.Visible = false;   // remplacé par le trait de l'en-tête
            enTeteInsertion.TraitHaut = true;

            enTeteExplorateur.ReplieChange += (s, e) =>
            {
                lstFichiers.Visible = !enTeteExplorateur.Replie;
                _prefs.ProjetReplie = enTeteExplorateur.Replie;
            };
            _enTeteStructure.ReplieChange += (s, e) =>
            {
                _structureRepliee = _enTeteStructure.Replie;
                _prefs.StructureReplie = _structureRepliee;
                AjusterHauteurStructure();
            };
            enTeteInsertion.ReplieChange += (s, e) =>
            {
                if (_palette != null) _palette.Visible = !enTeteInsertion.Replie;
                _prefs.InsertionRepliee = enTeteInsertion.Replie;
                RepartirSections();
            };
            enTeteExplorateur.ReplieChange += (s, e) => RepartirSections();
            pnlLateral.Resize += (s, e) => RepartirSections();

            enTeteExplorateur.Replie = _prefs.ProjetReplie;
            _enTeteStructure.Replie = _prefs.StructureReplie;
            enTeteInsertion.Replie = _prefs.InsertionRepliee;
        }

        private void AjusterHauteurStructure() => RepartirSections();

        private bool _repartitionEnCours;

        /// <summary>
        /// Version 5.1 : répartit la hauteur de la barre latérale entre ses trois sections, d'après la place
        /// disponible (et non plus avec des tailles fixes), comme l'explorateur de VS Code :
        ///  • Insertion rapide dépliée : Projet et Structure prennent la hauteur de leur contenu, chacune plafonnée
        ///    à un quart de la barre ; la palette occupe tout le reste ;
        ///  • Insertion rapide repliée : son en-tête descend en bas, Structure s'étend sur la place libérée.
        /// Recalculée au redimensionnement, au changement de fichier et à chaque repli.
        /// </summary>
        private void RepartirSections()
        {
            if (_repartitionEnCours || _enTeteStructure == null) return;
            _repartitionEnCours = true;
            try
            {
                pnlLateral.SuspendLayout();
                int hauteur = pnlLateral.ClientSize.Height;
                int entetes = enTeteExplorateur.Height + _enTeteStructure.Height + enTeteInsertion.Height;
                int libre = Math.Max(0, hauteur - entetes);
                bool insertionRepliee = enTeteInsertion.Replie;
                int plafond = insertionRepliee ? libre / 2 : Math.Max(lstFichiers.ItemHeight * 2, hauteur / 4);

                int nf = Math.Max(1, lstFichiers.Items.Count);
                int hFichiers = enTeteExplorateur.Replie ? 0 : Math.Min(plafond, nf * lstFichiers.ItemHeight + 6);
                if (!enTeteExplorateur.Replie) lstFichiers.Height = Math.Max(lstFichiers.ItemHeight + 6, hFichiers);

                int ns = _listeStructure.Items.Count;
                int contenuStructure = ns * _listeStructure.ItemHeight + 4;
                int hStructure;
                if (_structureRepliee || ns == 0) hStructure = 0;
                else if (insertionRepliee) hStructure = Math.Max(_listeStructure.ItemHeight + 4, libre - hFichiers);
                else hStructure = Math.Min(Math.Max(_listeStructure.ItemHeight * 2, hauteur / 4), contenuStructure);
                _listeStructure.Height = hStructure;

                // Insertion repliée : seul son en-tête reste, en bas de la barre
                pnlPalette.Dock = insertionRepliee ? DockStyle.Bottom : DockStyle.Fill;
                if (insertionRepliee) pnlPalette.Height = enTeteInsertion.Height;
            }
            finally
            {
                pnlLateral.ResumeLayout(true);
                _repartitionEnCours = false;
            }
            DisposerPalette();
        }

        private void AppliquerThemeAmeliorations(Theme t)
        {
            _listeStructure.BackColor = t.FondPanneau;
            _listeStructure.Invalidate();
            _panneauVariables.BackColor = t.Fond;
            _listeVariables.BackColor = t.Fond;
            _listeVariables.ForeColor = t.Texte;
            _variablesVide.ForeColor = t.TexteSecondaire;
            _variablesVide.BackColor = t.Fond;
            AppliquerIconesVersion4(t);
        }

        private void AppliquerLangueAmeliorations()
        {
            if (_ongletVariables != null) ongletsBas.DefinirTexte(_ongletVariables, L("panneau.variables"));
            if (_enTeteStructure != null) _enTeteStructure.Titre = L("panneau.structure");
            if (_listeVariables.Columns.Count == 3)
            {
                _listeVariables.Columns[0].Text = L("variables.nom");
                _listeVariables.Columns[1].Text = L("variables.type");
                _listeVariables.Columns[2].Text = L("variables.valeur");
            }
            _variablesVide.Text = L("variables.vide");
            RemplirPalette();
            AppliquerLangueDessin();
            AppliquerLangueProjets();
            AppliquerLangueCommandes();
            AppliquerLangueVersion4();
            AppliquerLangueVersion5();
        }

        // ══════════════════════════════════════════════════════════════════
        // Variables après exécution
        // ══════════════════════════════════════════════════════════════════

        private void ViderVariablesFinales()
        {
            _listeVariables.Items.Clear();
            _listeVariables.Visible = false;
            _variablesVide.Visible = true;
        }

        private void AfficherVariablesFinales()
        {
            Dictionary<string, string> etat;
            try { etat = _interpreteur.GetEtatVariables(); }
            catch (Exception ex) { Journal.Avertir("Variables finales", ex); return; }
            if (_listeVariables.Columns.Count == 3) _listeVariables.Columns[2].Text = L("variables.valeur");
            _listeVariables.BeginUpdate();
            _listeVariables.Items.Clear();
            foreach (var kv in etat.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                string v = kv.Value ?? "";
                int eg = v.IndexOf(" = ", StringComparison.Ordinal);
                string type = eg >= 0 ? v.Substring(0, eg) : "";
                if (_estEnAnglais) type = AlgoCraft.Core.Diagnostics.TraductionMessages.Fragment(type);   // « entier » → « integer »
                string valeur = eg >= 0 ? v.Substring(eg + 3) : v;
                var item = new ListViewItem(kv.Key) { ToolTipText = valeur };
                item.SubItems.Add(type);
                item.SubItems.Add(valeur);
                _listeVariables.Items.Add(item);
            }
            _listeVariables.EndUpdate();
            bool vide = _listeVariables.Items.Count == 0;
            _listeVariables.Visible = !vide;
            _variablesVide.Visible = vide;
            ongletsBas.DefinirBadge(_ongletVariables, vide ? null : _listeVariables.Items.Count.ToString());
        }

        // ══════════════════════════════════════════════════════════════════
        // Structure de l'algorithme
        // ══════════════════════════════════════════════════════════════════

        private void MettreAJourStructure(Programme p)
        {
            if (p == null) return;
            var elements = new List<ElementStructure>
            {
                new ElementStructure { Texte = p.Nom, Detail = _estEnAnglais ? "algorithm" : "algorithme", Glyphe = Icones.Code, Ligne = 1, Couleur = t => t.Accent }
            };
            // Version 5 : les routines importées (« Importer ») sont dans un autre fichier : pas de ligne ici
            foreach (var r in p.Routines.Where(x => x.FichierOrigine == null))
            {
                string ps = string.Join(", ", r.Parametres.Select(x => x.Nom));
                elements.Add(new ElementStructure
                {
                    Texte = $"{r.Nom}({ps})",
                    Detail = r.EstFonction
                        ? (_estEnAnglais ? AlgoCraft.Core.Diagnostics.TraductionMessages.Fragment(r.TypeRetour?.ToString() ?? "") : (r.TypeRetour?.ToString() ?? ""))
                        : (_estEnAnglais ? "procedure" : "procédure"),
                    Glyphe = Icones.Insertion,
                    Ligne = r.Position.Ligne,
                    Couleur = t => r.EstFonction ? t.SyntaxeFonction : t.SyntaxeStructure
                });
            }
            int debut = LigneDebutPrincipal();
            if (debut > 0)
                elements.Add(new ElementStructure { Texte = _estEnAnglais ? "Main program" : "Programme principal", Detail = "", Glyphe = Icones.Executer, Ligne = debut, Couleur = t => t.Succes });

            // Rien n'a changé : pas de redessin (l'analyse en direct tourne à chaque pause de frappe)
            var actuels = _listeStructure.Items.Cast<ElementStructure>().ToList();
            if (actuels.Count == elements.Count && actuels.Zip(elements, (a, b) => a.Texte == b.Texte && a.Ligne == b.Ligne && a.Detail == b.Detail).All(x => x)) return;

            _listeStructure.BeginUpdate();
            _listeStructure.Items.Clear();
            foreach (var e in elements) _listeStructure.Items.Add(e);
            _listeStructure.EndUpdate();
            AjusterHauteurStructure();
        }

        /// <summary>Ligne du « Debut » du programme principal (le premier qui n'est pas dans une routine).</summary>
        private int LigneDebutPrincipal()
        {
            int profondeur = 0;
            for (int i = 0; i < editeur.Lines.Count; i++)
            {
                string mot = EditeurCode.PremierMot(editeur.Lines[i].Text);
                switch (mot)
                {
                    case "fonction": case "procedure": case "procédure": case "function": profondeur++; break;
                    case "finfonction": case "finprocedure": case "finprocédure": case "endfunction": case "endprocedure": profondeur--; break;
                    case "debut": case "début": case "begin":
                        if (profondeur <= 0) return i + 1;
                        break;
                }
            }
            return 0;
        }

        private void DessinerElementStructure(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || !(_listeStructure.Items[e.Index] is ElementStructure el)) return;
            var t = ThemeManager.Courant;
            using (var fond = new SolidBrush(t.FondPanneau)) e.Graphics.FillRectangle(fond, e.Bounds);
            var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 1, e.Bounds.Width - 12, e.Bounds.Height - 2);
            bool courant = editeur != null && LigneCouranteDans(el, e.Index);
            if (courant) RenduModerne.RemplirArrondi(e.Graphics, r, t.FondSurvol, 5);
            int retrait = e.Index == 0 ? 0 : 12;
            e.Graphics.DrawImage(Icones.Image(el.Glyphe, el.Couleur(t), 14), r.X + 6 + retrait, r.Y + (r.Height - 14) / 2);
            var police = e.Index == 0 ? new Font(Font, FontStyle.Bold) : Font;
            int xTexte = r.X + 26 + retrait;
            var taille = TextRenderer.MeasureText(el.Texte, police);
            TextRenderer.DrawText(e.Graphics, el.Texte, police, new Rectangle(xTexte, r.Y, r.Right - xTexte, r.Height), t.Texte,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (!string.IsNullOrEmpty(el.Detail) && xTexte + taille.Width + 20 < r.Right)
                TextRenderer.DrawText(e.Graphics, el.Detail, Font, new Rectangle(xTexte + taille.Width, r.Y, r.Right - xTexte - taille.Width - 4, r.Height),
                    t.TexteSecondaire, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (e.Index == 0) police.Dispose();
        }

        /// <summary>L'élément contient-il la ligne du curseur ? (de sa ligne jusqu'à la ligne de l'élément suivant)</summary>
        private bool LigneCouranteDans(ElementStructure el, int index)
        {
            if (index == 0) return false;
            int ligne = editeur.CurrentLine + 1;
            int fin = int.MaxValue;
            foreach (ElementStructure autre in _listeStructure.Items)
                if (autre.Ligne > el.Ligne && autre.Ligne < fin) fin = autre.Ligne;
            return ligne >= el.Ligne && ligne < fin;
        }

        private int _derniereLigneStructure = -1;

        /// <summary>Met en évidence l'élément où se trouve le curseur (appelé quand la position change).</summary>
        private void SuivreCurseurStructure()
        {
            int l = editeur.CurrentLine;
            if (l == _derniereLigneStructure) return;
            _derniereLigneStructure = l;
            if (_listeStructure.Height > 0) _listeStructure.Invalidate();
        }

        // ══════════════════════════════════════════════════════════════════
        // Session
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Rouvre les fichiers de la dernière session ; faux s'il n'y en avait aucun.</summary>
        private bool RestaurerSession()
        {
            var chemins = (_prefs.Session ?? new List<string>()).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (chemins.Count == 0) return false;
            foreach (var c in chemins) OuvrirFichier(c);
            if (!string.IsNullOrEmpty(_prefs.SessionActif))
            {
                var nom = _cheminsFichiers.FirstOrDefault(kv => string.Equals(kv.Value, _prefs.SessionActif, StringComparison.OrdinalIgnoreCase)).Key;
                if (nom != null) ChargerFichier(nom);
            }
            return _fichiersProjet.Count > 0;
        }

        private void EnregistrerSession()
        {
            _prefs.Session = _cheminsFichiers.Values.Where(c => !string.IsNullOrEmpty(c) && File.Exists(c)).ToList();
            _prefs.SessionActif = _cheminsFichiers.TryGetValue(_fichierActif ?? "", out var c2) ? c2 : null;
        }

        // ══════════════════════════════════════════════════════════════════
        // Menus
        // ══════════════════════════════════════════════════════════════════

        private void motsClesAnglaisToolStripMenuItem_Click(object sender, EventArgs e) => ConvertirMotsCles(true);
        private void motsClesFrancaisToolStripMenuItem_Click(object sender, EventArgs e) => ConvertirMotsCles(false);

        /// <summary>
        /// Réécrit le code de l'éditeur avec les mots-clés dans l'autre langue (Afficher ↔ Print…).
        /// Les noms choisis par l'utilisateur, les textes entre guillemets et les commentaires ne changent pas.
        /// L'opération s'annule d'un seul Ctrl+Z.
        /// </summary>
        private void ConvertirMotsCles(bool versAnglais)
        {
            try
            {
                string avant = editeur.Text;
                string apres = TraducteurMotsCles.Traduire(avant, versAnglais);
                if (apres == avant) { Notifier(string.Format(L("msg.motsClesTraduits"), "0")); return; }
                int ligne = editeur.CurrentLine;
                editeur.BeginUndoAction();
                editeur.TargetStart = 0;
                editeur.TargetEnd = editeur.TextLength;
                editeur.ReplaceTarget(apres);
                editeur.EndUndoAction();
                if (ligne < editeur.Lines.Count) editeur.GotoPosition(editeur.Lines[ligne].Position);
                Notifier(string.Format(L("msg.motsClesTraduits"), versAnglais ? "English" : "français"));
            }
            catch (Exception ex) { Journal.Signaler(this, L(versAnglais ? "motsClesAnglaisToolStripMenuItem" : "motsClesFrancaisToolStripMenuItem"), ex); }
        }

        private void manuelToolStripMenuItem_Click(object sender, EventArgs e) => Liens.OuvrirManuel(this);
        private void telechargerToolStripMenuItem_Click(object sender, EventArgs e) => Liens.OuvrirSite(this, "#telecharger");
        private void contactToolStripMenuItem_Click(object sender, EventArgs e) => Liens.OuvrirSite(this, "#contact");
    }
}
