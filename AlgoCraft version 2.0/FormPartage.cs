using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AlgoCraft.Core.Lexique;
using static AlgoCraft_version_2._0.FenetreOutils;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Partage du code (version 3).
    /// L'ancienne fenêtre proposait deux boutons radio (code actuel / fichier .agc) et trois canaux
    /// (WhatsApp, Telegram, Gmail) dans une fenêtre sans bordure au style d'origine.
    /// Elle devient une fenêtre aux couleurs du thème avec :
    ///  • quatre sources : le code actuel, un fichier .agc, le code traduit (Python, C, C++, C#, Java,
    ///    JavaScript ou pseudo-code anglais / français) et un fichier traduit déjà enregistré ;
    ///  • un aperçu coloré de ce qui sera envoyé, un message d'accompagnement facultatif ;
    ///  • six canaux : WhatsApp, Telegram, Gmail, messagerie (mailto), presse-papiers, fichier.
    /// Les trois canaux d'origine fonctionnent comme avant (mêmes adresses).
    /// Le nom de la classe et le constructeur sont inchangés.
    /// </summary>
    public partial class FormPartage : Form
    {
        private enum Source { CodeActuel, FichierAgc, CodeTraduit, FichierTraduit }

        private static readonly string[] Langages = { "Python", "C", "C++", "C#", "Java", "JavaScript" };
        private static readonly Dictionary<string, string> Extensions = new Dictionary<string, string>
        {
            ["Python"] = ".py", ["C"] = ".c", ["C++"] = ".cpp", ["C#"] = ".cs", ["Java"] = ".java", ["JavaScript"] = ".js",
            ["PseudoEn"] = ".agc", ["PseudoFr"] = ".agc"
        };

        private readonly string _codeActuel;
        private Source _source = Source.CodeActuel;
        private string _contenu = "";
        private string _nomFichier;          // nom du fichier choisi (sources « fichier »)
        private string _langageAffiche = "Pseudo";

        private readonly ToolTip _bulles = new ToolTip();
        private readonly List<BoutonModerne> _cartes = new List<BoutonModerne>();
        private readonly ComboBox _langage = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Font = new Font("Segoe UI", 9.5f), Margin = new Padding(0, 3, 8, 0) };
        private readonly BoutonModerne _btnChoisir;
        private readonly Label _detailSource = Etiquette("", true);
        private readonly VisionneuseCode _apercuCode = new VisionneuseCode { Dock = DockStyle.Fill };
        private readonly EditeurCode _apercuPseudo = new EditeurCode { Dock = DockStyle.Fill, ReadOnly = true };
        private readonly Label _infosApercu = new Label { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0), Tag = "secondaire", Font = new Font("Segoe UI", 8.5f) };
        private readonly TextBox _message = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f) };
        private readonly Label _notification = new Label { Dock = DockStyle.Bottom, Height = 0, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 9f), Tag = "theme:ignorer" };
        private readonly Timer _minuterieNotif = new Timer { Interval = 3500 };

        public FormPartage(string contenuCode, Form mdiParent = null)
        {
            InitializeComponent();
            _codeActuel = contenuCode ?? "";
            Text = L("Partager le code", "Share code") + " — AlgoCraft";
            Font = new Font("Segoe UI", 9f);
            MinimumSize = new Size(760, 560);
            Adaptatif.Activer(this, mettreALEchelle: false);
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            if (mdiParent != null && mdiParent.IsMdiContainer) MdiParent = mdiParent;
            try { IconManager.SetFormIcon(this); } catch { }

            // ── En-tête ──────────────────────────────────────────────────
            var entete = new EnTeteFenetre(Icones.Partager, L("Partager le code", "Share code"),
                L("Envoyez votre algorithme, sa traduction ou un fichier à vos camarades et enseignants.", "Send your algorithm, its translation or a file to classmates and teachers."))
            { Dock = DockStyle.Top };

            // ── 1. Que partager ? ────────────────────────────────────────
            var titre1 = Section("1", L("Que voulez-vous partager ?", "What do you want to share?"));
            var cartes = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 74, WrapContents = false, Padding = new Padding(20, 4, 20, 0) };
            AjouterCarte(cartes, Source.CodeActuel, Icones.Code, L("Code actuel", "Current code"), L("L'algorithme ouvert dans l'éditeur", "The algorithm open in the editor"));
            AjouterCarte(cartes, Source.FichierAgc, Icones.Fichier, L("Fichier .agc", ".agc file"), L("Un algorithme enregistré", "A saved algorithm"));
            AjouterCarte(cartes, Source.CodeTraduit, Icones.Traduire, L("Code traduit", "Translated code"), L("Traduction du code actuel", "Translation of the current code"));
            AjouterCarte(cartes, Source.FichierTraduit, Icones.Dossier, L("Fichier traduit", "Translated file"), L(".py, .c, .cpp, .cs, .java, .js", ".py, .c, .cpp, .cs, .java, .js"));

            var options = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false, Padding = new Padding(20, 4, 20, 0) };
            foreach (var l in Langages) _langage.Items.Add(l);
            _langage.Items.Add(L("Pseudo-code en anglais", "Pseudo-code in English"));
            _langage.Items.Add(L("Pseudo-code en français", "Pseudo-code in French"));
            _langage.SelectedIndex = 0;
            _langage.SelectedIndexChanged += (s, e) => { if (_source == Source.CodeTraduit) Charger(); };
            _btnChoisir = Bouton(L("Choisir un fichier…", "Choose a file…"), Icones.Ouvrir, (s, e) => ChoisirFichier());
            options.Controls.Add(_langage);
            options.Controls.Add(_btnChoisir);
            options.Controls.Add(_detailSource);

            // ── 2. Aperçu ────────────────────────────────────────────────
            var titre2 = Section("2", L("Aperçu", "Preview"));
            var cadreApercu = new PanneauBordure { Dock = DockStyle.Fill, Bordures = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, Padding = new Padding(1), Tag = "theme:ignorer" };
            cadreApercu.Controls.Add(_apercuCode);
            cadreApercu.Controls.Add(_apercuPseudo);
            cadreApercu.Controls.Add(_infosApercu);
            var zoneApercu = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 2, 20, 8) };
            zoneApercu.Controls.Add(cadreApercu);

            var zoneMessage = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(20, 4, 20, 4) };
            zoneMessage.Controls.Add(_message);
            var lblMessage = Etiquette(L("Message :", "Message:"), true);
            lblMessage.Dock = DockStyle.Left; lblMessage.AutoSize = false; lblMessage.Width = 76; lblMessage.Height = 26;
            zoneMessage.Controls.Add(lblMessage);
            _message.Text = L("Voici mon algorithme réalisé avec AlgoCraft :", "Here is my algorithm made with AlgoCraft:");

            // ── 3. Envoyer ───────────────────────────────────────────────
            var titre3 = Section("3", L("Envoyer avec", "Send with"));
            titre3.Dock = DockStyle.Bottom;
            var canaux = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 58, ColumnCount = 6, RowCount = 1, Padding = new Padding(18, 4, 18, 12) };
            for (int i = 0; i < 6; i++) canaux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6));
            AjouterCanal(canaux, "WhatsApp", Icones.Envoyer, Color.FromArgb(37, 211, 102), EnvoyerWhatsApp);
            AjouterCanal(canaux, "Telegram", Icones.Envoyer, Color.FromArgb(38, 165, 228), EnvoyerTelegram);
            AjouterCanal(canaux, "Gmail", Icones.Courriel, Color.FromArgb(234, 67, 53), EnvoyerGmail);
            AjouterCanal(canaux, L("E-mail", "E-mail"), Icones.Courriel, Color.Empty, EnvoyerMail);
            AjouterCanal(canaux, L("Copier", "Copy"), Icones.Copier, Color.Empty, (s, e) => Copier());
            AjouterCanal(canaux, L("Enregistrer…", "Save…"), Icones.Enregistrer, Color.Empty, (s, e) => EnregistrerSous());

            // Ordre d'ajout = ordre d'ancrage inversé : la zone Fill d'abord, puis les bandes du bas
            // de l'intérieur vers le bord (message, titre 3, canaux, notification), puis celles du haut.
            Controls.Add(zoneApercu);
            Controls.Add(zoneMessage);
            Controls.Add(titre3);
            Controls.Add(canaux);
            Controls.Add(_notification);
            Controls.Add(titre2);
            Controls.Add(options);
            Controls.Add(cartes);
            Controls.Add(titre1);
            Controls.Add(entete);

            _minuterieNotif.Tick += (s, e) => { _minuterieNotif.Stop(); _notification.Height = 0; };
            FormClosed += (s, e) => _minuterieNotif.Dispose();

            SuivreTheme(this, () =>
            {
                var t = ThemeManager.Courant;
                cadreApercu.CouleurBordure = t.Bordure;
                cadreApercu.BackColor = t.EditeurFond;
                _infosApercu.BackColor = t.FondPanneau;
                _apercuCode.AppliquerTheme(t);
                _apercuPseudo.AppliquerTheme(t);
                MettreAJourCartes();
            });
            Charger();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ══════════════════════════════════════════════════════════════════
        // Construction
        // ══════════════════════════════════════════════════════════════════

        private static Control Section(string numero, string titre) => new TitreSection(numero, titre) { Dock = DockStyle.Top };

        private void AjouterCarte(FlowLayoutPanel parent, Source source, string glyphe, string titre, string detail)
        {
            var b = new BoutonModerne
            {
                Glyphe = glyphe, Text = titre, FondVisible = true, AlignerAGauche = true,
                Size = new Size(200, 58), Margin = new Padding(0, 0, 12, 0), Font = new Font("Segoe UI Semibold", 9.5f),
                Padding = new Padding(14, 4, 10, 4), Rayon = 8, Tag = source
            };
            _bulles.SetToolTip(b, detail);
            b.Click += (s, e) => { _source = source; MettreAJourCartes(); if (source == Source.FichierAgc || source == Source.FichierTraduit) ChoisirFichier(); else Charger(); };
            _cartes.Add(b);
            parent.Controls.Add(b);
        }

        private void AjouterCanal(TableLayoutPanel parent, string texte, string glyphe, Color marque, EventHandler clic)
        {
            var b = new BoutonModerne { Text = texte, Glyphe = glyphe, FondVisible = true, Dock = DockStyle.Fill, Margin = new Padding(4, 0, 4, 0), Rayon = 8, Font = new Font("Segoe UI Semibold", 9f) };
            if (!marque.IsEmpty) b.Pastille = marque;
            b.Click += clic;
            parent.Controls.Add(b);
        }

        private void MettreAJourCartes()
        {
            foreach (var c in _cartes) c.Coche = (Source)c.Tag == _source;
            _langage.Visible = _source == Source.CodeTraduit;
            _btnChoisir.Visible = _source == Source.FichierAgc || _source == Source.FichierTraduit;
        }

        // ══════════════════════════════════════════════════════════════════
        // Contenu à partager
        // ══════════════════════════════════════════════════════════════════

        private void ChoisirFichier()
        {
            using var ofd = new OpenFileDialog
            {
                Title = L("Choisissez le fichier à partager", "Choose the file to share"),
                Filter = _source == Source.FichierAgc
                    ? L("Fichiers AlgoCraft (*.agc)|*.agc|Tous les fichiers|*.*", "AlgoCraft files (*.agc)|*.agc|All files|*.*")
                    : L("Code traduit|*.py;*.c;*.cpp;*.h;*.cs;*.java;*.js|Tous les fichiers|*.*", "Translated code|*.py;*.c;*.cpp;*.h;*.cs;*.java;*.js|All files|*.*")
            };
            if (ofd.ShowDialog(this) != DialogResult.OK) { Charger(); return; }
            try
            {
                var info = new FileInfo(ofd.FileName);
                if (info.Length > 2_000_000) throw new IOException(L("Le fichier est trop volumineux pour être partagé comme texte (2 Mo maximum).", "The file is too large to share as text (2 MB max)."));
                _nomFichier = ofd.FileName;
                Charger();
            }
            catch (Exception ex) { Journal.Signaler(this, L("Lecture du fichier", "Reading the file"), ex); }
        }

        private void Charger()
        {
            MettreAJourCartes();
            try
            {
                switch (_source)
                {
                    case Source.CodeActuel:
                        _contenu = _codeActuel;
                        _langageAffiche = "Pseudo";
                        _detailSource.Text = L("Code de l'éditeur", "Editor code");
                        break;
                    case Source.CodeTraduit:
                        int i = _langage.SelectedIndex;
                        if (i < Langages.Length)
                        {
                            _langageAffiche = Langages[i];
                            _contenu = Compilation.TraductionComplete.Traduire(_codeActuel, _langageAffiche);
                        }
                        else
                        {
                            bool anglais = i == Langages.Length;
                            _langageAffiche = anglais ? "PseudoEn" : "PseudoFr";
                            _contenu = TraducteurMotsCles.Traduire(_codeActuel, anglais);
                        }
                        _detailSource.Text = "";
                        break;
                    default:
                        if (_nomFichier != null && File.Exists(_nomFichier) && EstDuBonType(_nomFichier))
                        {
                            _contenu = File.ReadAllText(_nomFichier);
                            _langageAffiche = LangageDeLExtension(Path.GetExtension(_nomFichier));
                            _detailSource.Text = Path.GetFileName(_nomFichier);
                        }
                        else
                        {
                            _contenu = "";
                            _detailSource.Text = L("Aucun fichier choisi", "No file chosen");
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                _contenu = "";
                Journal.Signaler(this, L("Préparation du partage", "Preparing the share"), ex);
            }
            AfficherApercu();
        }

        private bool EstDuBonType(string chemin)
        {
            bool agc = Path.GetExtension(chemin).Equals(".agc", StringComparison.OrdinalIgnoreCase);
            return _source != Source.FichierAgc || agc;
        }

        private static string LangageDeLExtension(string ext) => (ext ?? "").ToLowerInvariant() switch
        {
            ".py" => "Python", ".c" => "C", ".h" => "C", ".cpp" => "C++", ".cs" => "C#", ".java" => "Java", ".js" => "JavaScript",
            _ => "Pseudo"
        };

        private bool EstPseudo => _langageAffiche.StartsWith("Pseudo", StringComparison.Ordinal);

        private void AfficherApercu()
        {
            _apercuPseudo.Visible = EstPseudo;
            _apercuCode.Visible = !EstPseudo;
            if (EstPseudo)
            {
                _apercuPseudo.ReadOnly = false;
                _apercuPseudo.Anglais = _langageAffiche == "PseudoEn";
                _apercuPseudo.Text = _contenu;
                _apercuPseudo.ReadOnly = true;
            }
            else
            {
                _apercuCode.Langage = _langageAffiche;
                _apercuCode.Afficher(_contenu);
            }
            int lignes = string.IsNullOrEmpty(_contenu) ? 0 : _contenu.Split('\n').Length;
            string langue = EstPseudo ? L("pseudo-code", "pseudo-code") + (_langageAffiche == "PseudoEn" ? L(" (anglais)", " (English)") : "") : _langageAffiche;
            _infosApercu.Text = string.IsNullOrEmpty(_contenu)
                ? L("Rien à partager pour l'instant.", "Nothing to share yet.")
                : $"{langue}  ·  {lignes} {L("lignes", "lines")}  ·  {_contenu.Length:N0} {L("caractères", "characters")}";
        }

        private string NomPartage()
        {
            if (_nomFichier != null && (_source == Source.FichierAgc || _source == Source.FichierTraduit)) return Path.GetFileName(_nomFichier);
            return "algorithme" + (Extensions.TryGetValue(_langageAffiche, out var e) ? e : ".agc");
        }

        /// <summary>Texte complet envoyé : message + nom + code.</summary>
        private string TexteComplet()
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(_message.Text)) sb.AppendLine(_message.Text.Trim()).AppendLine();
            if (_source == Source.CodeTraduit || _source == Source.FichierTraduit)
                sb.AppendLine($"— {NomPartage()} ({(EstPseudo ? "pseudo-code" : _langageAffiche)}) —").AppendLine();
            sb.Append(_contenu);
            return sb.ToString();
        }

        private bool Pret()
        {
            if (!string.IsNullOrWhiteSpace(_contenu)) return true;
            Notifier(_source == Source.FichierAgc || _source == Source.FichierTraduit
                ? L("Choisissez d'abord un fichier à partager.", "Choose a file to share first.")
                : L("Aucun code à partager : l'éditeur est vide.", "No code to share: the editor is empty."), true);
            return false;
        }

        // ══════════════════════════════════════════════════════════════════
        // Canaux
        // ══════════════════════════════════════════════════════════════════

        /// <summary>Les adresses web ont une longueur limitée : au-delà, le code est copié et l'utilisateur le colle.</summary>
        private const int LongueurUrlMax = 6000;

        private void OuvrirAvecTexte(string prefixe, string suffixe, string nomService)
        {
            if (!Pret()) return;
            string texte = TexteComplet();
            string encode = Uri.EscapeDataString(texte);
            if (encode.Length > LongueurUrlMax)
            {
                CopierTexte(texte);
                string court = (_message.Text ?? "").Trim();
                encode = Uri.EscapeDataString(court.Length > 0 ? court : "AlgoCraft");
                Notifier(L($"Code trop long pour un lien : il a été copié, collez-le dans {nomService} (Ctrl+V).", $"Code too long for a link: it was copied, paste it in {nomService} (Ctrl+V)."));
            }
            OuvrirDansNavigateur(prefixe + encode + suffixe);
        }

        private void EnvoyerWhatsApp(object sender, EventArgs e) => OuvrirAvecTexte("https://api.whatsapp.com/send?text=", "", "WhatsApp");
        private void EnvoyerTelegram(object sender, EventArgs e) => OuvrirAvecTexte("https://t.me/share/url?url=&text=", "", "Telegram");

        private void EnvoyerGmail(object sender, EventArgs e)
        {
            string sujet = Uri.EscapeDataString(L("Mon algorithme AlgoCraft", "My AlgoCraft algorithm") + " — " + NomPartage());
            OuvrirAvecTexte($"https://mail.google.com/mail/?view=cm&fs=1&to=&su={sujet}&body=", "", "Gmail");
        }

        private void EnvoyerMail(object sender, EventArgs e)
        {
            if (!Pret()) return;
            string sujet = Uri.EscapeDataString(L("Mon algorithme AlgoCraft", "My AlgoCraft algorithm") + " — " + NomPartage());
            string corps = Uri.EscapeDataString(TexteComplet());
            if (corps.Length > 1800)   // limite pratique des clients de messagerie pour mailto:
            {
                CopierTexte(TexteComplet());
                corps = Uri.EscapeDataString(L("(Collez ici le code copié par AlgoCraft : Ctrl+V)", "(Paste the code copied by AlgoCraft here: Ctrl+V)"));
                Notifier(L("Code copié : collez-le dans le message (Ctrl+V).", "Code copied: paste it in the message (Ctrl+V)."));
            }
            OuvrirDansNavigateur($"mailto:?subject={sujet}&body={corps}");
        }

        private void Copier()
        {
            if (!Pret()) return;
            if (CopierTexte(TexteComplet())) Notifier(L("✓ Copié dans le presse-papiers.", "✓ Copied to the clipboard."));
        }

        private bool CopierTexte(string texte)
        {
            try { Clipboard.SetText(texte); return true; }
            catch (Exception ex) { Journal.Signaler(this, L("Copie", "Copy"), ex); return false; }
        }

        private void EnregistrerSous()
        {
            if (!Pret()) return;
            string nom = NomPartage();
            string ext = Path.GetExtension(nom);
            using var sfd = new SaveFileDialog
            {
                FileName = nom,
                Filter = $"{L("Fichier", "File")} {ext}|*{ext}|{L("Tous les fichiers", "All files")}|*.*",
                Title = L("Enregistrer une copie à partager", "Save a copy to share")
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                File.WriteAllText(sfd.FileName, _contenu, new UTF8Encoding(false));
                Notifier(L("✓ Fichier enregistré : ", "✓ File saved: ") + Path.GetFileName(sfd.FileName));
                try { Process.Start("explorer.exe", "/select,\"" + sfd.FileName + "\""); } catch { }
            }
            catch (Exception ex) { Journal.Signaler(this, L("Enregistrement", "Saving"), ex); }
        }

        // .NET 8 : Process.Start(url) n'ouvre plus le navigateur par défaut (UseShellExecute vaut false).
        private void OuvrirDansNavigateur(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { Journal.Signaler(this, L("Ouverture du lien", "Opening the link"), ex); }
        }

        private void Notifier(string texte, bool erreur = false)
        {
            var t = ThemeManager.Courant;
            _notification.Text = texte;
            _notification.BackColor = erreur ? t.Erreur : t.Succes;
            _notification.ForeColor = Color.White;
            _notification.Height = 30;
            _minuterieNotif.Stop(); _minuterieNotif.Start();
        }

        // ══════════════════════════════════════════════════════════════════
        // Petits contrôles de présentation
        // ══════════════════════════════════════════════════════════════════

        private sealed class TitreSection : Control
        {
            private readonly string _numero;
            public TitreSection(string numero, string titre)
            {
                _numero = numero; Text = titre; Height = 34; Tag = "theme:ignorer";
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                var t = ThemeManager.Courant;
                var g = e.Graphics;
                g.Clear(t.Fond);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(t.Accent)) g.FillEllipse(b, 20, 9, 20, 20);
                using var pn = new Font("Segoe UI Semibold", 8.5f);
                TextRenderer.DrawText(g, _numero, pn, new Rectangle(20, 9, 20, 20), t.TexteSurAccent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                using var pt = new Font("Segoe UI Semibold", 10f);
                TextRenderer.DrawText(g, Text, pt, new Point(48, 10), t.Texte);
            }
        }
    }

    /// <summary>En-tête de fenêtre secondaire : symbole dans une pastille, titre et sous-titre.</summary>
    public sealed class EnTeteFenetre : Control
    {
        private readonly string _glyphe, _sousTitre;
        public EnTeteFenetre(string glyphe, string titre, string sousTitre)
        {
            _glyphe = glyphe; Text = titre; _sousTitre = sousTitre; Height = 76; Tag = "theme:ignorer";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var t = ThemeManager.Courant;
            var g = e.Graphics;
            g.Clear(t.FondBarre);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var p = new Pen(t.Bordure)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
            var r = new Rectangle(20, 16, 44, 44);
            using (var b = new SolidBrush(t.Accent)) g.FillEllipse(b, r);
            var img = Icones.Image(_glyphe, t.TexteSurAccent, 22);
            g.DrawImage(img, r.X + 11, r.Y + 11, 22, 22);
            using var pt = new Font("Segoe UI Semibold", 14f);
            using var ps = new Font("Segoe UI", 9f);
            TextRenderer.DrawText(g, Text, pt, new Point(76, 14), t.Texte);
            TextRenderer.DrawText(g, _sousTitre, ps, new Rectangle(77, 44, Width - 90, 20), t.TexteSecondaire, TextFormatFlags.EndEllipsis);
        }
    }
}
