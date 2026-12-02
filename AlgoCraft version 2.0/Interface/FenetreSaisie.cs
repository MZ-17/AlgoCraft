using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Petite fenêtre de saisie aux couleurs du thème (remplace Interaction.InputBox) :
    /// un message, une zone de texte, la validation en direct, OK / Annuler.
    /// </summary>
    public sealed class FenetreSaisie : Form
    {
        private readonly TextBox _saisie = new TextBox();
        private readonly Label _erreur = new Label();
        private readonly BoutonModerne _ok;
        private readonly Func<string, bool> _valider;

        private FenetreSaisie(string titre, string message, string valeur, Func<string, bool> valider, string messageInvalide)
        {
            _valider = valider;
            Text = titre;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(420, 150);
            Adaptatif.Activer(this);
            Padding = new Padding(16);

            var lblMessage = new Label { Text = message, AutoSize = false, Dock = DockStyle.Top, Height = 40 };
            _saisie.Dock = DockStyle.Top;
            _saisie.Text = valeur ?? "";
            _saisie.Font = new Font("Segoe UI", 10.5f);
            _erreur.Dock = DockStyle.Top;
            _erreur.Height = 22;
            _erreur.Text = "";
            _erreur.Tag = "erreur";

            var boutons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 34, WrapContents = false };
            _ok = FenetreOutils.Bouton("OK", null, (s, e) => Valider(), accent: true);
            var annuler = FenetreOutils.Bouton(Libelles.Anglais ? "Cancel" : "Annuler", null, (s, e) => { DialogResult = DialogResult.Cancel; Close(); });
            _ok.Width = annuler.Width = 96;
            boutons.Controls.Add(_ok);
            boutons.Controls.Add(annuler);

            Controls.Add(_erreur);
            Controls.Add(_saisie);
            Controls.Add(lblMessage);
            Controls.Add(boutons);
            AcceptButton = _ok;
            CancelButton = annuler;

            _saisie.TextChanged += (s, e) =>
            {
                bool ok = _valider == null || _valider(_saisie.Text.Trim());
                _ok.Enabled = ok;
                _erreur.Text = ok ? "" : messageInvalide ?? "";
            };
            Shown += (s, e) => { _saisie.SelectAll(); _saisie.Focus(); };
            FenetreOutils.SuivreTheme(this, () => _erreur.ForeColor = ThemeManager.Courant.Erreur);
        }

        private void Valider()
        {
            if (_valider != null && !_valider(_saisie.Text.Trim())) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>Affiche la fenêtre et renvoie le texte saisi (sans espaces autour), ou null si l'utilisateur annule.</summary>
        public static string Demander(IWin32Window proprietaire, string titre, string message, string valeur = "",
                                      Func<string, bool> valider = null, string messageInvalide = null)
        {
            using var f = new FenetreSaisie(titre, message, valeur, valider, messageInvalide);
            return f.ShowDialog(proprietaire) == DialogResult.OK ? f._saisie.Text.Trim() : null;
        }
    }
}
