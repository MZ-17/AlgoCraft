using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Version 5 — Affichage › Compatibilité d'affichage : deux réglages pour les postes où l'affichage posait problème
    /// (retours de test : boutons invisibles sur certains écrans, gros défauts d'affichage à la création d'un projet).
    ///  • Rendu accéléré de l'éditeur (DirectWrite) : plus lisse, mais source de zones noires sur certaines cartes
    ///    graphiques, machines virtuelles et en bureau à distance. Désactivé par défaut, changeable à chaud.
    ///  • Mise à l'échelle par écran (PerMonitorV2) : texte plus net sur un second écran d'échelle différente.
    ///    Désactivé par défaut (mise à l'échelle système, la plus fiable). Pris en compte au redémarrage.
    /// </summary>
    public partial class MainForm
    {
        private ToolStripMenuItem _menuCompatibilite, _menuRenduAccelere, _menuEchelleParEcran;

        private void InitialiserAffichage()
        {
            _menuRenduAccelere = new ToolStripMenuItem { CheckOnClick = true, Checked = _prefs.RenduAccelere && EditeurCode.RenduAccelere };
            _menuRenduAccelere.CheckedChanged += (s, e) =>
            {
                _prefs.RenduAccelere = _menuRenduAccelere.Checked;
                EditeurCode.RenduAccelere = _prefs.RenduAccelere && !SystemInformation.TerminalServerSession && !Program.ModeSansEchec;
                foreach (var ed in TousLesControles(this).OfType<EditeurCode>()) ed.ChangerRendu(EditeurCode.RenduAccelere);
                _prefs.Enregistrer();
            };
            _menuEchelleParEcran = new ToolStripMenuItem { CheckOnClick = true, Checked = _prefs.EchelleParEcran };
            _menuEchelleParEcran.CheckedChanged += (s, e) =>
            {
                _prefs.EchelleParEcran = _menuEchelleParEcran.Checked;
                _prefs.Enregistrer();
                Notifier(Libelles.Tr("Réglage enregistré : il sera appliqué au prochain démarrage d'AlgoCraft.",
                                     "Setting saved: it will apply the next time AlgoCraft starts."));
            };
            _menuCompatibilite = new ToolStripMenuItem();
            _menuCompatibilite.DropDownItems.Add(_menuRenduAccelere);
            _menuCompatibilite.DropDownItems.Add(_menuEchelleParEcran);
            affichageToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            affichageToolStripMenuItem.DropDownItems.Add(_menuCompatibilite);
            AppliquerLangueAffichage();
            InitialiserBarreAdaptative();
            if (Program.ModeSansEchec)
                Notifier(Libelles.Tr("Mode sans échec : mise à l'échelle et rendu accéléré désactivés.", "Safe mode: scaling and accelerated rendering are off."));
        }

        private void AppliquerLangueAffichage()
        {
            if (_menuCompatibilite == null) return;
            _menuCompatibilite.Text = Libelles.Tr("Compatibilité d'affichage", "Display compatibility");
            _menuRenduAccelere.Text = Libelles.Tr("Rendu accéléré de l'éditeur (DirectWrite)", "Accelerated editor rendering (DirectWrite)");
            _menuRenduAccelere.ToolTipText = Libelles.Tr("Texte plus lisse. À désactiver si l'éditeur affiche des zones noires ou du texte illisible.",
                                                        "Smoother text. Turn it off if the editor shows black areas or garbled text.");
            _menuEchelleParEcran.Text = Libelles.Tr("Mise à l'échelle par écran (redémarrage)", "Per-monitor scaling (restart)");
            _menuEchelleParEcran.ToolTipText = Libelles.Tr("Texte plus net sur un second écran d'échelle différente. À désactiver si des boutons disparaissent.",
                                                          "Sharper text on a second screen with a different scale. Turn it off if buttons disappear.");
            // Les libellés changent de longueur avec la langue : la barre d'outils se réadapte
            if (_stylesBarre.Count > 0 && IsHandleCreated) BeginInvoke(new Action(AdapterBarre));
        }

        // ── Barre d'outils adaptative ─────────────────────────────────────────
        //
        // Quand la barre est trop étroite (portable 1366 × 768 avec un zoom Windows à 125 % ou 150 %), les boutons de
        // droite passaient dans le menu de débordement et semblaient disparaître. On récupère d'abord de la place :
        //   1. les boutons avec texte (Exécuter, Arrêter, Pas-à-pas…) n'affichent plus que leur icône (info-bulle = texte) ;
        //   2. l'étiquette « Traduire en » est masquée et la liste des langages rétrécit.
        // Le débordement (») ne sert plus qu'en dernier recours, et il est maintenant bien visible.

        private readonly System.Collections.Generic.Dictionary<ToolStripItem, ToolStripItemDisplayStyle> _stylesBarre =
            new System.Collections.Generic.Dictionary<ToolStripItem, ToolStripItemDisplayStyle>();
        private int _largeurComboBarre;
        private bool _barreCompacte, _adaptationBarreEnCours;

        private void InitialiserBarreAdaptative()
        {
            barreOutils.CanOverflow = true;
            barreOutils.ShowItemToolTips = true;
            _largeurComboBarre = cmbLangage.Width;
            foreach (ToolStripItem item in barreOutils.Items)
                if (item is ToolStripButton b && b.DisplayStyle == ToolStripItemDisplayStyle.ImageAndText)
                {
                    _stylesBarre[b] = b.DisplayStyle;
                    if (string.IsNullOrEmpty(b.ToolTipText)) b.ToolTipText = b.Text;
                }
            barreOutils.SizeChanged += (s, e) => AdapterBarre();
            DpiChanged += (s, e) => BeginInvoke(new Action(AdapterBarre));
            Shown += (s, e) => AdapterBarre();
        }

        /// <summary>Largeur nécessaire pour afficher tous les éléments visibles de la barre.</summary>
        private int LargeurNecessaireBarre()
        {
            int total = barreOutils.Padding.Horizontal + LogicalToDeviceUnits(16);
            foreach (ToolStripItem item in barreOutils.Items)
            {
                if (!item.Available) continue;
                int l = item is ToolStripControlHost h ? h.Width : item.GetPreferredSize(Size.Empty).Width;
                total += l + item.Margin.Horizontal;
            }
            return total;
        }

        private void AdapterBarre()
        {
            if (_adaptationBarreEnCours || !IsHandleCreated || barreOutils.Width <= 0) return;
            _adaptationBarreEnCours = true;
            try
            {
                barreOutils.SuspendLayout();
                // On repart de la disposition complète, puis on compacte si nécessaire
                DefinirBarreCompacte(false);
                if (LargeurNecessaireBarre() > barreOutils.Width) DefinirBarreCompacte(true);
            }
            catch (Exception ex) { Journal.Avertir("Barre d'outils adaptative", ex); }
            finally
            {
                barreOutils.ResumeLayout();
                _adaptationBarreEnCours = false;
            }
        }

        private void DefinirBarreCompacte(bool compacte)
        {
            if (compacte == _barreCompacte && compacte) return;
            _barreCompacte = compacte;
            foreach (var kv in _stylesBarre)
            {
                // Le bouton principal (Exécuter) garde son texte tant que possible : c'est l'action la plus utilisée
                kv.Key.DisplayStyle = compacte ? ToolStripItemDisplayStyle.Image : kv.Value;
            }
            lblTraduireVers.Available = !compacte;
            cmbLangage.Width = compacte ? Math.Min(_largeurComboBarre, LogicalToDeviceUnits(86)) : _largeurComboBarre;
            if (compacte && LargeurNecessaireBarre() <= barreOutils.Width - LogicalToDeviceUnits(80))
            {
                // Assez de place pour redonner son texte au bouton Exécuter
                foreach (var kv in _stylesBarre)
                    if (kv.Key.Tag is string t && t == "accent") kv.Key.DisplayStyle = kv.Value;
            }
        }

        private static System.Collections.Generic.IEnumerable<Control> TousLesControles(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                yield return c;
                foreach (var e in TousLesControles(c)) yield return e;
            }
        }
    }
}
