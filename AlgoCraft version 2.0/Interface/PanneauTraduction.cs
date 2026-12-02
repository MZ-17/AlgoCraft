using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Generation;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Panneau de traduction intégré, à droite de l'éditeur : choix du langage cible, code traduit
    /// mis à jour pendant la frappe, copie, enregistrement et ouverture dans une fenêtre séparée.
    /// La traduction passe par le cœur (AlgoCraft.Core.Generation.Traducteur) comme la fenêtre FormCodeTraduit.
    /// </summary>
    public class PanneauTraduction : UserControl, IControleTheme
    {
        public static readonly string[] Langages = { "Python", "C", "C++", "C#", "Java", "JavaScript" };

        private readonly EnTetePanneau _entete = new EnTetePanneau();
        private readonly FlowLayoutPanel _selecteur = new FlowLayoutPanel();
        private readonly VisionneuseCode _code = new VisionneuseCode();
        private readonly Label _etat = new Label();
        private readonly ToolTip _bulles = new ToolTip();
        private readonly Dictionary<string, BoutonModerne> _boutons = new Dictionary<string, BoutonModerne>();
        private Theme _theme = Theme.Clair;
        private string _langage = "Python";
        private string _extension = ".py";
        private string _dernierSource;
        private bool _aJour;

        /// <summary>Le langage choisi a changé.</summary>
        public event EventHandler LangageChange;
        /// <summary>Demande d'ouverture du code traduit dans une fenêtre séparée (langage, code).</summary>
        public event Action<string, string> OuvrirDansFenetre;
        /// <summary>Demande de masquer le panneau.</summary>
        public event EventHandler FermetureDemandee;

        public PanneauTraduction()
        {
            _entete.Titre = "Traduction";
            _entete.FondPanneau = false;
            _btnCopier = _entete.AjouterAction(Icones.Copier, "", (s, e) => Copier(), _bulles);
            _btnEnregistrer = _entete.AjouterAction(Icones.Enregistrer, "", (s, e) => Enregistrer(), _bulles);
            _btnFenetre = _entete.AjouterAction(Icones.Fenetre, "", (s, e) => OuvrirDansFenetre?.Invoke(_langage, CodeTraduit), _bulles);
            _btnMasquer = _entete.AjouterAction(Icones.Fermer, "", (s, e) => FermetureDemandee?.Invoke(this, EventArgs.Empty), _bulles);
            AppliquerLangue();

            _selecteur.Dock = DockStyle.Top;
            _selecteur.Height = 36;
            _selecteur.Padding = new Padding(8, 4, 8, 4);
            _selecteur.WrapContents = false;
            _selecteur.AutoScroll = false;
            foreach (var l in Langages)
            {
                var b = new BoutonModerne { Text = l, Height = 26, Padding = new Padding(8, 2, 8, 2), Rayon = 13, Margin = new Padding(0, 0, 4, 0) };
                b.Width = b.GetPreferredSize(Size.Empty).Width;
                string langage = l;
                b.Click += (s, e) => Langage = langage;
                _boutons[l] = b;
                _selecteur.Controls.Add(b);
            }

            _etat.Dock = DockStyle.Bottom;
            _etat.Height = 26;
            _etat.TextAlign = ContentAlignment.MiddleLeft;
            _etat.Padding = new Padding(10, 0, 0, 0);
            _etat.Font = new Font("Segoe UI", 8.75f);

            _code.Dock = DockStyle.Fill;

            Controls.Add(_code);
            Controls.Add(_etat);
            Controls.Add(_selecteur);
            Controls.Add(_entete);
            MettreAJourSelecteur();
            AppliquerTheme(ThemeManager.Courant);
        }

        /// <summary>Langage cible (Python, C, C++, C#, Java, JavaScript).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Langage
        {
            get => _langage;
            set
            {
                string v = Langages.FirstOrDefault(l => l.Equals(value, StringComparison.OrdinalIgnoreCase)) ?? "Python";
                if (v == _langage) return;
                _langage = v;
                _code.Langage = v;
                MettreAJourSelecteur();
                _aJour = false;
                if (_dernierSource != null) Traduire(_dernierSource);
                LangageChange?.Invoke(this, EventArgs.Empty);
            }
        }

        public string CodeTraduit => _code.Text;
        public string Extension => _extension;

        /// <summary>Texte du titre (langue de l'interface).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Titre { get => _entete.Titre; set => _entete.Titre = value; }

        private readonly Control _btnCopier, _btnEnregistrer, _btnFenetre, _btnMasquer;

        /// <summary>Info-bulles des boutons dans la langue de l'interface (appelé aussi au changement de langue).</summary>
        public void AppliquerLangue()
        {
            _bulles.SetToolTip(_btnCopier, Libelles.Tr("Copier le code traduit", "Copy the translated code"));
            _bulles.SetToolTip(_btnEnregistrer, Libelles.Tr("Enregistrer le code traduit…", "Save the translated code…"));
            _bulles.SetToolTip(_btnFenetre, Libelles.Tr("Ouvrir dans une fenêtre", "Open in a window"));
            _bulles.SetToolTip(_btnMasquer, Libelles.Tr("Masquer le panneau", "Hide the panel"));
        }

        /// <summary>Messages d'état (langue de l'interface) : à jour, erreurs, vide.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TexteAJour { get; set; } = "Traduction à jour";
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TexteErreurs { get; set; } = "Corrigez l'algorithme pour obtenir la traduction ({0} erreur(s)).";
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TexteVide { get; set; } = "Écrivez un algorithme pour voir sa traduction.";

        /// <summary>Version 5 : fichier de l'algorithme, pour résoudre « Importer "outils.agc" » dans la traduction.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string CheminFichier { get; set; }

        /// <summary>Traduit le pseudo-code (appelé après une pause de frappe).</summary>
        public void Traduire(string pseudoCode)
        {
            _dernierSource = pseudoCode ?? "";
            if (!Visible) { _aJour = false; return; }
            try
            {
                if (string.IsNullOrWhiteSpace(_dernierSource))
                {
                    _code.Afficher("");
                    AfficherEtat(TexteVide, _theme.TexteSecondaire);
                    return;
                }
                var r = Traducteur.Traduire(_dernierSource, _langage, CheminFichier);
                _extension = r.Extension ?? _extension;
                if (r.Reussi)
                {
                    _code.Afficher(r.Code);
                    AfficherEtat("✓  " + TexteAJour, _theme.Succes);
                }
                else
                {
                    // On garde la dernière traduction valide à l'écran, l'état indique les erreurs
                    int n = r.Diagnostics.Count(d => d.Gravite == Gravite.Erreur);
                    AfficherEtat("✖  " + string.Format(TexteErreurs, n), _theme.Erreur);
                    if (_code.TextLength == 0) _code.Afficher(Compilation.TraductionComplete.Traduire(_dernierSource, _langage));
                }
                _aJour = true;
            }
            catch (Exception ex)
            {
                Journal.Erreur("Traduction " + _langage, ex);
                AfficherEtat("✖  " + ex.Message, _theme.Erreur);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && !_aJour && _dernierSource != null) Traduire(_dernierSource);
        }

        private void AfficherEtat(string texte, Color couleur)
        {
            _etat.Text = texte;
            _etat.ForeColor = couleur;
        }

        private void MettreAJourSelecteur()
        {
            foreach (var kv in _boutons) kv.Value.Coche = kv.Key == _langage;
        }

        public void Copier()
        {
            if (_code.TextLength == 0) return;
            try { Clipboard.SetText(_code.Text); AfficherEtat(Libelles.Tr("✓  Code copié dans le presse-papiers", "✓  Code copied to the clipboard"), _theme.Succes); }
            catch (Exception ex) { Journal.Signaler(FindForm(), Libelles.Tr("La copie", "Copying"), ex); }
        }

        public void Enregistrer()
        {
            if (_code.TextLength == 0) return;
            using var sfd = new SaveFileDialog
            {
                Title = Libelles.Tr("Enregistrer le code ", "Save the code in ") + _langage,
                FileName = "algorithme" + _extension,
                Filter = Libelles.Tr($"Fichier {_langage} (*{_extension})|*{_extension}|Tous les fichiers (*.*)|*.*", $"{_langage} file (*{_extension})|*{_extension}|All files (*.*)|*.*")
            };
            if (sfd.ShowDialog(FindForm()) != DialogResult.OK) return;
            try
            {
                File.WriteAllText(sfd.FileName, _code.Text, new System.Text.UTF8Encoding(false));
                AfficherEtat(Libelles.Tr("✓  Enregistré : ", "✓  Saved: ") + Path.GetFileName(sfd.FileName), _theme.Succes);
            }
            catch (Exception ex) { Journal.Signaler(FindForm(), Libelles.Tr("L'enregistrement du code traduit", "Saving the translated code"), ex); }
        }

        public void AppliquerTheme(Theme t)
        {
            _theme = t;
            BackColor = t.EditeurFond;
            _entete.AppliquerTheme(t);
            _selecteur.BackColor = t.FondBarre;
            foreach (var b in _boutons.Values) b.AppliquerTheme(t);
            _code.AppliquerTheme(t);
            _etat.BackColor = t.FondBarre;
            if (_etat.ForeColor != t.Succes && _etat.ForeColor != t.Erreur) _etat.ForeColor = t.TexteSecondaire;
            if (_dernierSource != null) { _aJour = false; Traduire(_dernierSource); }
        }
    }
}
