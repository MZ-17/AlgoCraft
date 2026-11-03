using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
			this.pnlAll1 = new System.Windows.Forms.Panel();
			this.btnUndo = new System.Windows.Forms.Button();
			this.btnRedo = new System.Windows.Forms.Button();
			this.button13 = new System.Windows.Forms.Button();
			this.btnEnregistrer = new System.Windows.Forms.Button();
			this.btnOuvrirFichier = new System.Windows.Forms.Button();
			this.btnNouveau = new System.Windows.Forms.Button();
			this.pnlAll2 = new System.Windows.Forms.Panel();
			this.btnProjets = new System.Windows.Forms.Button();
			this.label2 = new System.Windows.Forms.Label();
			this.panelNomProjet = new System.Windows.Forms.RichTextBox();
			this.pnlNbLignes = new System.Windows.Forms.Panel();
			this.rtbConsole = new System.Windows.Forms.RichTextBox();
			this.txtApropos = new System.Windows.Forms.TextBox();
			this.lblApropos = new System.Windows.Forms.Label();
			this.panel8 = new System.Windows.Forms.Panel();
			this.descriptionLabel = new System.Windows.Forms.Label();
			this.lstSuggestion = new System.Windows.Forms.ListBox();
			this.rtbErreur = new System.Windows.Forms.RichTextBox();
			this.btnTester = new System.Windows.Forms.Button();
			this.rtbCode = new System.Windows.Forms.RichTextBox();
			this.pnl_Boucle_Prod_Fonc = new System.Windows.Forms.Panel();
			this.btnFontionMath = new System.Windows.Forms.Button();
			this.btnBoucles = new System.Windows.Forms.Button();
			this.btnProcedFonction = new System.Windows.Forms.Button();
			this.panel1 = new System.Windows.Forms.Panel();
			this.pnlBoucles = new System.Windows.Forms.Panel();
			this.gpbiteration = new System.Windows.Forms.GroupBox();
			this.btnPour = new System.Windows.Forms.Button();
			this.btnTanque = new System.Windows.Forms.Button();
			this.btnRepeter = new System.Windows.Forms.Button();
			this.gpbBoucles = new System.Windows.Forms.GroupBox();
			this.btnCommentaire = new System.Windows.Forms.Button();
			this.btnSi_Sinon = new System.Windows.Forms.Button();
			this.btnEcrire = new System.Windows.Forms.Button();
			this.btnLire = new System.Windows.Forms.Button();
			this.btnAffectation = new System.Windows.Forms.Button();
			this.btnSi = new System.Windows.Forms.Button();
			this.pnlProcedFonction = new System.Windows.Forms.Panel();
			this.btnProcedure = new System.Windows.Forms.Button();
			this.btnFonction = new System.Windows.Forms.Button();
			this.pnlFontionMath = new System.Windows.Forms.Panel();
			this.btnAbsolu = new System.Windows.Forms.Button();
			this.btnMAx = new System.Windows.Forms.Button();
			this.btnCos = new System.Windows.Forms.Button();
			this.btnMin = new System.Windows.Forms.Button();
			this.btnCaree = new System.Windows.Forms.Button();
			this.btnPow = new System.Windows.Forms.Button();
			this.btnSin = new System.Windows.Forms.Button();
			this.btnTan = new System.Windows.Forms.Button();
			this.menuStrip_onglets_1 = new System.Windows.Forms.MenuStrip();
			this.fichierToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.nouveauToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.ouvrirToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.enregistrerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.enregistrerSousToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
			this.exporterLeCodeVersUnFichierTexteToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.exporterEnFichierPDFToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
			this.quitterToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.editionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.copierLigneCtrlCToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.collerLigneCtrlVToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.couperLigneCtrlXToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.selctionnerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.traductionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.langageCToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.langageCCToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
			this.langagePythonToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.langageJavaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.langageCToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
			this.langageJavaScriptToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.activerLeModeSombreToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.BlackToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.whiteToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.blueNightToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.aideToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.aideBToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
			this.aProposAlgoCraftToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.optionToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.partageToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.algorigrammeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.visualisationDesTableauxToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.langueToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.françaisToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.anglaisToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.visualiserTableauxToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.pnlAll1.SuspendLayout();
			this.pnlAll2.SuspendLayout();
			this.panel8.SuspendLayout();
			this.pnl_Boucle_Prod_Fonc.SuspendLayout();
			this.panel1.SuspendLayout();
			this.pnlBoucles.SuspendLayout();
			this.gpbiteration.SuspendLayout();
			this.gpbBoucles.SuspendLayout();
			this.pnlProcedFonction.SuspendLayout();
			this.pnlFontionMath.SuspendLayout();
			this.menuStrip_onglets_1.SuspendLayout();
			this.SuspendLayout();
			// 
			// pnlAll1
			// 
			this.pnlAll1.BackColor = System.Drawing.SystemColors.ActiveCaption;
			this.pnlAll1.Controls.Add(this.btnUndo);
			this.pnlAll1.Controls.Add(this.btnRedo);
			this.pnlAll1.Controls.Add(this.button13);
			this.pnlAll1.Controls.Add(this.btnEnregistrer);
			this.pnlAll1.Controls.Add(this.btnOuvrirFichier);
			this.pnlAll1.Controls.Add(this.btnNouveau);
			this.pnlAll1.Controls.Add(this.pnlAll2);
			this.pnlAll1.Controls.Add(this.menuStrip_onglets_1);
			this.pnlAll1.Dock = System.Windows.Forms.DockStyle.Fill;
			this.pnlAll1.Location = new System.Drawing.Point(0, 0);
			this.pnlAll1.Name = "pnlAll1";
			this.pnlAll1.Size = new System.Drawing.Size(1350, 771);
			this.pnlAll1.TabIndex = 3;
			// 
			// btnUndo
			// 
			this.btnUndo.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.btnUndo.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnUndo.FlatStyle = System.Windows.Forms.FlatStyle.System;
			this.btnUndo.Font = new System.Drawing.Font("Times New Roman", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnUndo.Location = new System.Drawing.Point(186, 38);
			this.btnUndo.Name = "btnUndo";
			this.btnUndo.Size = new System.Drawing.Size(31, 33);
			this.btnUndo.TabIndex = 36;
			this.btnUndo.Text = "←";
			this.btnUndo.UseVisualStyleBackColor = true;
			this.btnUndo.Click += new System.EventHandler(this.btnUndo_Click);
			// 
			// btnRedo
			// 
			this.btnRedo.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.btnRedo.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnRedo.FlatStyle = System.Windows.Forms.FlatStyle.System;
			this.btnRedo.Font = new System.Drawing.Font("Times New Roman", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnRedo.Location = new System.Drawing.Point(230, 38);
			this.btnRedo.Name = "btnRedo";
			this.btnRedo.Size = new System.Drawing.Size(31, 33);
			this.btnRedo.TabIndex = 35;
			this.btnRedo.Text = "→";
			this.btnRedo.UseVisualStyleBackColor = true;
			this.btnRedo.Click += new System.EventHandler(this.btnRedo_Click);
			// 
			// button13
			// 
			this.button13.BackColor = System.Drawing.SystemColors.ActiveCaption;
			this.button13.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.play1;
			this.button13.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.button13.Cursor = System.Windows.Forms.Cursors.Hand;
			this.button13.FlatAppearance.BorderSize = 0;
			this.button13.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.button13.Location = new System.Drawing.Point(145, 38);
			this.button13.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
			this.button13.Name = "button13";
			this.button13.Size = new System.Drawing.Size(31, 33);
			this.button13.TabIndex = 34;
			this.button13.TabStop = false;
			this.button13.UseVisualStyleBackColor = false;
			this.button13.Click += new System.EventHandler(this.btnTester_Click);
			// 
			// btnEnregistrer
			// 
			this.btnEnregistrer.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.save;
			this.btnEnregistrer.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.btnEnregistrer.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnEnregistrer.FlatAppearance.BorderSize = 0;
			this.btnEnregistrer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnEnregistrer.Location = new System.Drawing.Point(104, 37);
			this.btnEnregistrer.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
			this.btnEnregistrer.Name = "btnEnregistrer";
			this.btnEnregistrer.Size = new System.Drawing.Size(31, 33);
			this.btnEnregistrer.TabIndex = 33;
			this.btnEnregistrer.TabStop = false;
			this.btnEnregistrer.UseVisualStyleBackColor = true;
			this.btnEnregistrer.Click += new System.EventHandler(this.btnEnregistrer_Click);
			// 
			// btnOuvrirFichier
			// 
			this.btnOuvrirFichier.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.ouvrir;
			this.btnOuvrirFichier.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.btnOuvrirFichier.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnOuvrirFichier.FlatAppearance.BorderSize = 0;
			this.btnOuvrirFichier.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnOuvrirFichier.Location = new System.Drawing.Point(57, 37);
			this.btnOuvrirFichier.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
			this.btnOuvrirFichier.Name = "btnOuvrirFichier";
			this.btnOuvrirFichier.Size = new System.Drawing.Size(31, 33);
			this.btnOuvrirFichier.TabIndex = 32;
			this.btnOuvrirFichier.TabStop = false;
			this.btnOuvrirFichier.UseVisualStyleBackColor = true;
			this.btnOuvrirFichier.Click += new System.EventHandler(this.btnOuvrirFichier_Click);
			// 
			// btnNouveau
			// 
			this.btnNouveau.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.nouv;
			this.btnNouveau.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.btnNouveau.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnNouveau.FlatAppearance.BorderSize = 0;
			this.btnNouveau.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnNouveau.Location = new System.Drawing.Point(13, 38);
			this.btnNouveau.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
			this.btnNouveau.Name = "btnNouveau";
			this.btnNouveau.Size = new System.Drawing.Size(31, 33);
			this.btnNouveau.TabIndex = 31;
			this.btnNouveau.TabStop = false;
			this.btnNouveau.UseVisualStyleBackColor = true;
			this.btnNouveau.Click += new System.EventHandler(this.btnNouveau_Click);
			// 
			// pnlAll2
			// 
			this.pnlAll2.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.pnlAll2.BackColor = System.Drawing.SystemColors.ActiveCaption;
			this.pnlAll2.Controls.Add(this.btnProjets);
			this.pnlAll2.Controls.Add(this.label2);
			this.pnlAll2.Controls.Add(this.panelNomProjet);
			this.pnlAll2.Controls.Add(this.pnlNbLignes);
			this.pnlAll2.Controls.Add(this.rtbConsole);
			this.pnlAll2.Controls.Add(this.txtApropos);
			this.pnlAll2.Controls.Add(this.lblApropos);
			this.pnlAll2.Controls.Add(this.panel8);
			this.pnlAll2.Controls.Add(this.pnl_Boucle_Prod_Fonc);
			this.pnlAll2.Location = new System.Drawing.Point(0, 74);
			this.pnlAll2.Name = "pnlAll2";
			this.pnlAll2.Size = new System.Drawing.Size(1351, 693);
			this.pnlAll2.TabIndex = 10;
			// 
			// btnProjets
			// 
			this.btnProjets.BackColor = System.Drawing.SystemColors.Control;
			this.btnProjets.FlatAppearance.BorderSize = 0;
			this.btnProjets.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnProjets.Font = new System.Drawing.Font("Palatino Linotype", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnProjets.ForeColor = System.Drawing.Color.Black;
			this.btnProjets.Location = new System.Drawing.Point(3, 60);
			this.btnProjets.Name = "btnProjets";
			this.btnProjets.Size = new System.Drawing.Size(107, 37);
			this.btnProjets.TabIndex = 42;
			this.btnProjets.Text = "Projets";
			this.btnProjets.UseVisualStyleBackColor = false;
			// 
			// label2
			// 
			this.label2.AutoSize = true;
			this.label2.Location = new System.Drawing.Point(10, 104);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(41, 15);
			this.label2.TabIndex = 41;
			this.label2.Text = "label2";
			this.label2.Visible = false;
			// 
			// panelNomProjet
			// 
			this.panelNomProjet.Location = new System.Drawing.Point(3, 97);
			this.panelNomProjet.Name = "panelNomProjet";
			this.panelNomProjet.ReadOnly = true;
			this.panelNomProjet.Size = new System.Drawing.Size(280, 312);
			this.panelNomProjet.TabIndex = 40;
			this.panelNomProjet.Text = "";
			// 
			// pnlNbLignes
			// 
			this.pnlNbLignes.BackColor = System.Drawing.SystemColors.ButtonHighlight;
			this.pnlNbLignes.ForeColor = System.Drawing.Color.Black;
			this.pnlNbLignes.Location = new System.Drawing.Point(287, 62);
			this.pnlNbLignes.Name = "pnlNbLignes";
			this.pnlNbLignes.Size = new System.Drawing.Size(36, 348);
			this.pnlNbLignes.TabIndex = 22;
			this.pnlNbLignes.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlNbLignes_Paint);
			// 
			// rtbConsole
			// 
			this.rtbConsole.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.rtbConsole.BackColor = System.Drawing.SystemColors.HighlightText;
			this.rtbConsole.EnableAutoDragDrop = true;
			this.rtbConsole.Font = new System.Drawing.Font("Palatino Linotype", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.rtbConsole.ForeColor = System.Drawing.Color.Black;
			this.rtbConsole.Location = new System.Drawing.Point(328, 417);
			this.rtbConsole.Name = "rtbConsole";
			this.rtbConsole.ReadOnly = true;
			this.rtbConsole.Size = new System.Drawing.Size(1012, 274);
			this.rtbConsole.TabIndex = 24;
			this.rtbConsole.Text = "";
			// 
			// txtApropos
			// 
			this.txtApropos.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.txtApropos.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.txtApropos.Location = new System.Drawing.Point(222, 14);
			this.txtApropos.Multiline = true;
			this.txtApropos.Name = "txtApropos";
			this.txtApropos.Size = new System.Drawing.Size(1118, 42);
			this.txtApropos.TabIndex = 18;
			// 
			// lblApropos
			// 
			this.lblApropos.AutoSize = true;
			this.lblApropos.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.lblApropos.ForeColor = System.Drawing.Color.White;
			this.lblApropos.Location = new System.Drawing.Point(17, 17);
			this.lblApropos.Name = "lblApropos";
			this.lblApropos.Size = new System.Drawing.Size(215, 23);
			this.lblApropos.TabIndex = 17;
			this.lblApropos.Text = "A propos de cet algorithme";
			// 
			// panel8
			// 
			this.panel8.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.panel8.BackColor = System.Drawing.Color.Transparent;
			this.panel8.Controls.Add(this.descriptionLabel);
			this.panel8.Controls.Add(this.lstSuggestion);
			this.panel8.Controls.Add(this.rtbErreur);
			this.panel8.Controls.Add(this.btnTester);
			this.panel8.Controls.Add(this.rtbCode);
			this.panel8.Location = new System.Drawing.Point(328, 62);
			this.panel8.Name = "panel8";
			this.panel8.Size = new System.Drawing.Size(1012, 348);
			this.panel8.TabIndex = 36;
			// 
			// descriptionLabel
			// 
			this.descriptionLabel.AutoSize = true;
			this.descriptionLabel.Location = new System.Drawing.Point(218, 105);
			this.descriptionLabel.Name = "descriptionLabel";
			this.descriptionLabel.Size = new System.Drawing.Size(41, 15);
			this.descriptionLabel.TabIndex = 32;
			this.descriptionLabel.Text = "label3";
			this.descriptionLabel.Visible = false;
			// 
			// lstSuggestion
			// 
			this.lstSuggestion.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.lstSuggestion.FormattingEnabled = true;
			this.lstSuggestion.ItemHeight = 20;
			this.lstSuggestion.Items.AddRange(new object[] {
            "Made by AlgoTeach"});
			this.lstSuggestion.Location = new System.Drawing.Point(23, 105);
			this.lstSuggestion.Name = "lstSuggestion";
			this.lstSuggestion.Size = new System.Drawing.Size(180, 64);
			this.lstSuggestion.TabIndex = 31;
			this.lstSuggestion.TabStop = false;
			this.lstSuggestion.Visible = false;
			// 
			// rtbErreur
			// 
			this.rtbErreur.Anchor = System.Windows.Forms.AnchorStyles.Right;
			this.rtbErreur.BackColor = System.Drawing.SystemColors.Info;
			this.rtbErreur.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.rtbErreur.ForeColor = System.Drawing.Color.Black;
			this.rtbErreur.Location = new System.Drawing.Point(767, 3);
			this.rtbErreur.Name = "rtbErreur";
			this.rtbErreur.ReadOnly = true;
			this.rtbErreur.Size = new System.Drawing.Size(245, 291);
			this.rtbErreur.TabIndex = 21;
			this.rtbErreur.Text = "";
			// 
			// btnTester
			// 
			this.btnTester.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
			this.btnTester.BackColor = System.Drawing.SystemColors.HighlightText;
			this.btnTester.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnTester.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnTester.Font = new System.Drawing.Font("Palatino Linotype", 14F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnTester.Location = new System.Drawing.Point(767, 299);
			this.btnTester.Name = "btnTester";
			this.btnTester.Size = new System.Drawing.Size(242, 47);
			this.btnTester.TabIndex = 30;
			this.btnTester.Text = "Tester";
			this.btnTester.UseVisualStyleBackColor = false;
			this.btnTester.Click += new System.EventHandler(this.btnTester_Click);
			// 
			// rtbCode
			// 
			this.rtbCode.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.rtbCode.BackColor = System.Drawing.SystemColors.HighlightText;
			this.rtbCode.EnableAutoDragDrop = true;
			this.rtbCode.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.rtbCode.ForeColor = System.Drawing.Color.Black;
			this.rtbCode.Location = new System.Drawing.Point(0, 3);
			this.rtbCode.Name = "rtbCode";
			this.rtbCode.Size = new System.Drawing.Size(763, 343);
			this.rtbCode.TabIndex = 20;
			this.rtbCode.Text = "";
			this.rtbCode.Click += new System.EventHandler(this.rtbCode_Click);
			this.rtbCode.TextChanged += new System.EventHandler(this.rtbCode_TextChanged);
			this.rtbCode.KeyDown += new System.Windows.Forms.KeyEventHandler(this.rtbCode_KeyDown);
			// 
			// pnl_Boucle_Prod_Fonc
			// 
			this.pnl_Boucle_Prod_Fonc.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
			this.pnl_Boucle_Prod_Fonc.BackColor = System.Drawing.Color.Gray;
			this.pnl_Boucle_Prod_Fonc.Controls.Add(this.btnFontionMath);
			this.pnl_Boucle_Prod_Fonc.Controls.Add(this.btnBoucles);
			this.pnl_Boucle_Prod_Fonc.Controls.Add(this.btnProcedFonction);
			this.pnl_Boucle_Prod_Fonc.Controls.Add(this.panel1);
			this.pnl_Boucle_Prod_Fonc.ForeColor = System.Drawing.Color.Honeydew;
			this.pnl_Boucle_Prod_Fonc.Location = new System.Drawing.Point(3, 417);
			this.pnl_Boucle_Prod_Fonc.Name = "pnl_Boucle_Prod_Fonc";
			this.pnl_Boucle_Prod_Fonc.Size = new System.Drawing.Size(320, 273);
			this.pnl_Boucle_Prod_Fonc.TabIndex = 24;
			// 
			// btnFontionMath
			// 
			this.btnFontionMath.BackColor = System.Drawing.SystemColors.AppWorkspace;
			this.btnFontionMath.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnFontionMath.FlatAppearance.BorderSize = 0;
			this.btnFontionMath.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnFontionMath.Font = new System.Drawing.Font("Palatino Linotype", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnFontionMath.ForeColor = System.Drawing.Color.Black;
			this.btnFontionMath.Location = new System.Drawing.Point(214, 0);
			this.btnFontionMath.Name = "btnFontionMath";
			this.btnFontionMath.Size = new System.Drawing.Size(105, 47);
			this.btnFontionMath.TabIndex = 36;
			this.btnFontionMath.Text = "Fonctions \r\nMaths";
			this.btnFontionMath.UseVisualStyleBackColor = false;
			this.btnFontionMath.Click += new System.EventHandler(this.btnFontionMath_Click);
			// 
			// btnBoucles
			// 
			this.btnBoucles.BackColor = System.Drawing.SystemColors.Control;
			this.btnBoucles.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnBoucles.FlatAppearance.BorderSize = 0;
			this.btnBoucles.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnBoucles.Font = new System.Drawing.Font("Palatino Linotype", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnBoucles.ForeColor = System.Drawing.Color.Black;
			this.btnBoucles.Location = new System.Drawing.Point(0, -1);
			this.btnBoucles.Name = "btnBoucles";
			this.btnBoucles.Size = new System.Drawing.Size(107, 48);
			this.btnBoucles.TabIndex = 35;
			this.btnBoucles.Text = "Boucles";
			this.btnBoucles.UseVisualStyleBackColor = false;
			this.btnBoucles.Click += new System.EventHandler(this.btnBoucles_Click);
			// 
			// btnProcedFonction
			// 
			this.btnProcedFonction.BackColor = System.Drawing.SystemColors.AppWorkspace;
			this.btnProcedFonction.Cursor = System.Windows.Forms.Cursors.Hand;
			this.btnProcedFonction.FlatAppearance.BorderSize = 0;
			this.btnProcedFonction.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnProcedFonction.Font = new System.Drawing.Font("Palatino Linotype", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnProcedFonction.ForeColor = System.Drawing.Color.Black;
			this.btnProcedFonction.Location = new System.Drawing.Point(108, -1);
			this.btnProcedFonction.Name = "btnProcedFonction";
			this.btnProcedFonction.Size = new System.Drawing.Size(107, 48);
			this.btnProcedFonction.TabIndex = 36;
			this.btnProcedFonction.Text = "Proc/Fonc";
			this.btnProcedFonction.UseVisualStyleBackColor = false;
			this.btnProcedFonction.Click += new System.EventHandler(this.btnProcedFonction_Click);
			// 
			// panel1
			// 
			this.panel1.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
			this.panel1.Controls.Add(this.pnlBoucles);
			this.panel1.Controls.Add(this.pnlProcedFonction);
			this.panel1.Controls.Add(this.pnlFontionMath);
			this.panel1.Location = new System.Drawing.Point(3, 48);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(318, 229);
			this.panel1.TabIndex = 37;
			// 
			// pnlBoucles
			// 
			this.pnlBoucles.BackColor = System.Drawing.Color.White;
			this.pnlBoucles.Controls.Add(this.gpbiteration);
			this.pnlBoucles.Controls.Add(this.gpbBoucles);
			this.pnlBoucles.Dock = System.Windows.Forms.DockStyle.Fill;
			this.pnlBoucles.ForeColor = System.Drawing.Color.Honeydew;
			this.pnlBoucles.Location = new System.Drawing.Point(0, 0);
			this.pnlBoucles.Name = "pnlBoucles";
			this.pnlBoucles.Size = new System.Drawing.Size(318, 229);
			this.pnlBoucles.TabIndex = 37;
			// 
			// gpbiteration
			// 
			this.gpbiteration.BackColor = System.Drawing.Color.Transparent;
			this.gpbiteration.Controls.Add(this.btnPour);
			this.gpbiteration.Controls.Add(this.btnTanque);
			this.gpbiteration.Controls.Add(this.btnRepeter);
			this.gpbiteration.Location = new System.Drawing.Point(0, 102);
			this.gpbiteration.Name = "gpbiteration";
			this.gpbiteration.Size = new System.Drawing.Size(317, 99);
			this.gpbiteration.TabIndex = 1;
			this.gpbiteration.TabStop = false;
			this.gpbiteration.Text = "iteration";
			// 
			// btnPour
			// 
			this.btnPour.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnPour.FlatAppearance.BorderSize = 0;
			this.btnPour.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnPour.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnPour.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnPour.ForeColor = System.Drawing.Color.White;
			this.btnPour.Location = new System.Drawing.Point(6, 53);
			this.btnPour.Name = "btnPour";
			this.btnPour.Size = new System.Drawing.Size(144, 34);
			this.btnPour.TabIndex = 41;
			this.btnPour.Text = "Pour...FinPour";
			this.btnPour.UseVisualStyleBackColor = false;
			this.btnPour.Click += new System.EventHandler(this.btnPour_Click);
			// 
			// btnTanque
			// 
			this.btnTanque.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnTanque.FlatAppearance.BorderSize = 0;
			this.btnTanque.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnTanque.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnTanque.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnTanque.ForeColor = System.Drawing.Color.White;
			this.btnTanque.Location = new System.Drawing.Point(6, 19);
			this.btnTanque.Name = "btnTanque";
			this.btnTanque.Size = new System.Drawing.Size(144, 31);
			this.btnTanque.TabIndex = 42;
			this.btnTanque.Text = "Tant que...Fin Tant que";
			this.btnTanque.UseVisualStyleBackColor = false;
			this.btnTanque.Click += new System.EventHandler(this.btnTantQue_Click);
			// 
			// btnRepeter
			// 
			this.btnRepeter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnRepeter.FlatAppearance.BorderSize = 0;
			this.btnRepeter.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnRepeter.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnRepeter.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnRepeter.ForeColor = System.Drawing.Color.White;
			this.btnRepeter.Location = new System.Drawing.Point(155, 19);
			this.btnRepeter.Name = "btnRepeter";
			this.btnRepeter.Size = new System.Drawing.Size(144, 31);
			this.btnRepeter.TabIndex = 40;
			this.btnRepeter.Text = "Répeter...Jusqu\'à";
			this.btnRepeter.UseVisualStyleBackColor = false;
			this.btnRepeter.Click += new System.EventHandler(this.btnRepeter_Click);
			// 
			// gpbBoucles
			// 
			this.gpbBoucles.BackColor = System.Drawing.Color.Transparent;
			this.gpbBoucles.Controls.Add(this.btnCommentaire);
			this.gpbBoucles.Controls.Add(this.btnSi_Sinon);
			this.gpbBoucles.Controls.Add(this.btnEcrire);
			this.gpbBoucles.Controls.Add(this.btnLire);
			this.gpbBoucles.Controls.Add(this.btnAffectation);
			this.gpbBoucles.Controls.Add(this.btnSi);
			this.gpbBoucles.Location = new System.Drawing.Point(0, 0);
			this.gpbBoucles.Name = "gpbBoucles";
			this.gpbBoucles.Size = new System.Drawing.Size(318, 98);
			this.gpbBoucles.TabIndex = 0;
			this.gpbBoucles.TabStop = false;
			this.gpbBoucles.Text = "Instructions";
			// 
			// btnCommentaire
			// 
			this.btnCommentaire.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnCommentaire.FlatAppearance.BorderSize = 0;
			this.btnCommentaire.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnCommentaire.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnCommentaire.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnCommentaire.ForeColor = System.Drawing.Color.White;
			this.btnCommentaire.Location = new System.Drawing.Point(209, 58);
			this.btnCommentaire.Name = "btnCommentaire";
			this.btnCommentaire.Size = new System.Drawing.Size(98, 33);
			this.btnCommentaire.TabIndex = 43;
			this.btnCommentaire.Text = "Commentaire";
			this.btnCommentaire.UseVisualStyleBackColor = false;
			this.btnCommentaire.Click += new System.EventHandler(this.btnComment_Click);
			// 
			// btnSi_Sinon
			// 
			this.btnSi_Sinon.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnSi_Sinon.FlatAppearance.BorderSize = 0;
			this.btnSi_Sinon.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnSi_Sinon.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnSi_Sinon.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnSi_Sinon.ForeColor = System.Drawing.Color.White;
			this.btnSi_Sinon.Location = new System.Drawing.Point(106, 58);
			this.btnSi_Sinon.Name = "btnSi_Sinon";
			this.btnSi_Sinon.Size = new System.Drawing.Size(98, 33);
			this.btnSi_Sinon.TabIndex = 43;
			this.btnSi_Sinon.Text = "Si...Sinon...FinSi";
			this.btnSi_Sinon.UseVisualStyleBackColor = false;
			this.btnSi_Sinon.Click += new System.EventHandler(this.btnSiSinon_Click);
			// 
			// btnEcrire
			// 
			this.btnEcrire.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnEcrire.FlatAppearance.BorderSize = 0;
			this.btnEcrire.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnEcrire.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnEcrire.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnEcrire.ForeColor = System.Drawing.Color.White;
			this.btnEcrire.Location = new System.Drawing.Point(3, 19);
			this.btnEcrire.Name = "btnEcrire";
			this.btnEcrire.Size = new System.Drawing.Size(98, 33);
			this.btnEcrire.TabIndex = 42;
			this.btnEcrire.Text = "Ecrire";
			this.btnEcrire.UseVisualStyleBackColor = false;
			this.btnEcrire.Click += new System.EventHandler(this.btnEcrire_Click);
			// 
			// btnLire
			// 
			this.btnLire.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnLire.FlatAppearance.BorderSize = 0;
			this.btnLire.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnLire.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnLire.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnLire.ForeColor = System.Drawing.Color.White;
			this.btnLire.Location = new System.Drawing.Point(106, 19);
			this.btnLire.Name = "btnLire";
			this.btnLire.Size = new System.Drawing.Size(98, 33);
			this.btnLire.TabIndex = 41;
			this.btnLire.Text = "Lire";
			this.btnLire.UseVisualStyleBackColor = false;
			this.btnLire.Click += new System.EventHandler(this.btnLire_Click);
			// 
			// btnAffectation
			// 
			this.btnAffectation.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnAffectation.FlatAppearance.BorderSize = 0;
			this.btnAffectation.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnAffectation.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnAffectation.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnAffectation.ForeColor = System.Drawing.Color.White;
			this.btnAffectation.Location = new System.Drawing.Point(209, 19);
			this.btnAffectation.Name = "btnAffectation";
			this.btnAffectation.Size = new System.Drawing.Size(98, 33);
			this.btnAffectation.TabIndex = 43;
			this.btnAffectation.Text = "Affectation";
			this.btnAffectation.UseVisualStyleBackColor = false;
			this.btnAffectation.Click += new System.EventHandler(this.btnAffectation_Click);
			// 
			// btnSi
			// 
			this.btnSi.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnSi.FlatAppearance.BorderSize = 0;
			this.btnSi.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnSi.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnSi.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnSi.ForeColor = System.Drawing.Color.White;
			this.btnSi.Location = new System.Drawing.Point(4, 58);
			this.btnSi.Name = "btnSi";
			this.btnSi.Size = new System.Drawing.Size(98, 33);
			this.btnSi.TabIndex = 40;
			this.btnSi.Text = "Si...FinSi";
			this.btnSi.UseVisualStyleBackColor = false;
			this.btnSi.Click += new System.EventHandler(this.btnSi_Click);
			// 
			// pnlProcedFonction
			// 
			this.pnlProcedFonction.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
			this.pnlProcedFonction.BackColor = System.Drawing.Color.White;
			this.pnlProcedFonction.Controls.Add(this.btnProcedure);
			this.pnlProcedFonction.Controls.Add(this.btnFonction);
			this.pnlProcedFonction.Location = new System.Drawing.Point(0, 0);
			this.pnlProcedFonction.Name = "pnlProcedFonction";
			this.pnlProcedFonction.Size = new System.Drawing.Size(318, 229);
			this.pnlProcedFonction.TabIndex = 37;
			// 
			// btnProcedure
			// 
			this.btnProcedure.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnProcedure.FlatAppearance.BorderSize = 0;
			this.btnProcedure.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnProcedure.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnProcedure.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnProcedure.ForeColor = System.Drawing.Color.White;
			this.btnProcedure.Location = new System.Drawing.Point(0, 3);
			this.btnProcedure.Name = "btnProcedure";
			this.btnProcedure.Size = new System.Drawing.Size(158, 42);
			this.btnProcedure.TabIndex = 41;
			this.btnProcedure.Text = "Procedure";
			this.btnProcedure.UseVisualStyleBackColor = false;
			this.btnProcedure.Click += new System.EventHandler(this.btnProcedure_Click);
			// 
			// btnFonction
			// 
			this.btnFonction.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnFonction.FlatAppearance.BorderSize = 0;
			this.btnFonction.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnFonction.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnFonction.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnFonction.ForeColor = System.Drawing.Color.White;
			this.btnFonction.Location = new System.Drawing.Point(0, 49);
			this.btnFonction.Name = "btnFonction";
			this.btnFonction.Size = new System.Drawing.Size(158, 42);
			this.btnFonction.TabIndex = 40;
			this.btnFonction.Text = "fonction";
			this.btnFonction.UseVisualStyleBackColor = false;
			this.btnFonction.Click += new System.EventHandler(this.btnFonction_Click);
			// 
			// pnlFontionMath
			// 
			this.pnlFontionMath.BackColor = System.Drawing.Color.White;
			this.pnlFontionMath.Controls.Add(this.btnAbsolu);
			this.pnlFontionMath.Controls.Add(this.btnMAx);
			this.pnlFontionMath.Controls.Add(this.btnCos);
			this.pnlFontionMath.Controls.Add(this.btnMin);
			this.pnlFontionMath.Controls.Add(this.btnCaree);
			this.pnlFontionMath.Controls.Add(this.btnPow);
			this.pnlFontionMath.Controls.Add(this.btnSin);
			this.pnlFontionMath.Controls.Add(this.btnTan);
			this.pnlFontionMath.Dock = System.Windows.Forms.DockStyle.Fill;
			this.pnlFontionMath.Location = new System.Drawing.Point(0, 0);
			this.pnlFontionMath.Name = "pnlFontionMath";
			this.pnlFontionMath.Size = new System.Drawing.Size(318, 229);
			this.pnlFontionMath.TabIndex = 42;
			// 
			// btnAbsolu
			// 
			this.btnAbsolu.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnAbsolu.FlatAppearance.BorderSize = 0;
			this.btnAbsolu.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnAbsolu.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnAbsolu.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnAbsolu.ForeColor = System.Drawing.Color.White;
			this.btnAbsolu.Location = new System.Drawing.Point(3, 4);
			this.btnAbsolu.Name = "btnAbsolu";
			this.btnAbsolu.Size = new System.Drawing.Size(98, 33);
			this.btnAbsolu.TabIndex = 43;
			this.btnAbsolu.Text = "Absolu";
			this.btnAbsolu.UseVisualStyleBackColor = false;
			this.btnAbsolu.Click += new System.EventHandler(this.btnAbsolu_Click);
			// 
			// btnMAx
			// 
			this.btnMAx.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnMAx.FlatAppearance.BorderSize = 0;
			this.btnMAx.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnMAx.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnMAx.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnMAx.ForeColor = System.Drawing.Color.White;
			this.btnMAx.Location = new System.Drawing.Point(214, 43);
			this.btnMAx.Name = "btnMAx";
			this.btnMAx.Size = new System.Drawing.Size(98, 33);
			this.btnMAx.TabIndex = 47;
			this.btnMAx.Text = "Maximum";
			this.btnMAx.UseVisualStyleBackColor = false;
			this.btnMAx.Click += new System.EventHandler(this.btnMaximum_Click);
			// 
			// btnCos
			// 
			this.btnCos.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnCos.FlatAppearance.BorderSize = 0;
			this.btnCos.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnCos.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnCos.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnCos.ForeColor = System.Drawing.Color.White;
			this.btnCos.Location = new System.Drawing.Point(214, 4);
			this.btnCos.Name = "btnCos";
			this.btnCos.Size = new System.Drawing.Size(98, 33);
			this.btnCos.TabIndex = 49;
			this.btnCos.Text = "Cos";
			this.btnCos.UseVisualStyleBackColor = false;
			this.btnCos.Click += new System.EventHandler(this.btnCos_Click);
			// 
			// btnMin
			// 
			this.btnMin.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnMin.FlatAppearance.BorderSize = 0;
			this.btnMin.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnMin.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnMin.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnMin.ForeColor = System.Drawing.Color.White;
			this.btnMin.Location = new System.Drawing.Point(3, 82);
			this.btnMin.Name = "btnMin";
			this.btnMin.Size = new System.Drawing.Size(98, 33);
			this.btnMin.TabIndex = 46;
			this.btnMin.Text = "Minimum";
			this.btnMin.UseVisualStyleBackColor = false;
			this.btnMin.Click += new System.EventHandler(this.btnMinimum_Click);
			// 
			// btnCaree
			// 
			this.btnCaree.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnCaree.FlatAppearance.BorderSize = 0;
			this.btnCaree.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnCaree.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnCaree.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnCaree.ForeColor = System.Drawing.Color.White;
			this.btnCaree.Location = new System.Drawing.Point(108, 4);
			this.btnCaree.Name = "btnCaree";
			this.btnCaree.Size = new System.Drawing.Size(98, 33);
			this.btnCaree.TabIndex = 44;
			this.btnCaree.Text = "Racine Carrée";
			this.btnCaree.UseVisualStyleBackColor = false;
			this.btnCaree.Click += new System.EventHandler(this.btnRacine_Click);
			// 
			// btnPow
			// 
			this.btnPow.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnPow.FlatAppearance.BorderSize = 0;
			this.btnPow.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnPow.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnPow.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnPow.ForeColor = System.Drawing.Color.White;
			this.btnPow.Location = new System.Drawing.Point(108, 82);
			this.btnPow.Name = "btnPow";
			this.btnPow.Size = new System.Drawing.Size(98, 33);
			this.btnPow.TabIndex = 45;
			this.btnPow.Text = "Puissance";
			this.btnPow.UseVisualStyleBackColor = false;
			this.btnPow.Click += new System.EventHandler(this.btnPuissance_Click);
			// 
			// btnSin
			// 
			this.btnSin.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnSin.FlatAppearance.BorderSize = 0;
			this.btnSin.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnSin.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnSin.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnSin.ForeColor = System.Drawing.Color.White;
			this.btnSin.Location = new System.Drawing.Point(3, 43);
			this.btnSin.Name = "btnSin";
			this.btnSin.Size = new System.Drawing.Size(98, 33);
			this.btnSin.TabIndex = 48;
			this.btnSin.Text = "Sin";
			this.btnSin.UseVisualStyleBackColor = false;
			this.btnSin.Click += new System.EventHandler(this.btnSin_Click);
			// 
			// btnTan
			// 
			this.btnTan.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
			this.btnTan.FlatAppearance.BorderSize = 0;
			this.btnTan.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
			this.btnTan.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.btnTan.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnTan.ForeColor = System.Drawing.Color.White;
			this.btnTan.Location = new System.Drawing.Point(108, 43);
			this.btnTan.Name = "btnTan";
			this.btnTan.Size = new System.Drawing.Size(98, 33);
			this.btnTan.TabIndex = 50;
			this.btnTan.Text = "Tan";
			this.btnTan.UseVisualStyleBackColor = false;
			this.btnTan.Click += new System.EventHandler(this.btnTan_Click);
			// 
			// menuStrip_onglets_1
			// 
			this.menuStrip_onglets_1.ImageScalingSize = new System.Drawing.Size(20, 20);
			this.menuStrip_onglets_1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fichierToolStripMenuItem,
            this.editionToolStripMenuItem,
            this.traductionToolStripMenuItem,
            this.activerLeModeSombreToolStripMenuItem,
            this.aideToolStripMenuItem,
            this.optionToolStripMenuItem,
            this.langueToolStripMenuItem});
			this.menuStrip_onglets_1.Location = new System.Drawing.Point(0, 0);
			this.menuStrip_onglets_1.Name = "menuStrip_onglets_1";
			this.menuStrip_onglets_1.Padding = new System.Windows.Forms.Padding(5, 2, 0, 2);
			this.menuStrip_onglets_1.Size = new System.Drawing.Size(1350, 31);
			this.menuStrip_onglets_1.TabIndex = 14;
			this.menuStrip_onglets_1.Text = "menuStrip1";
			// 
			// fichierToolStripMenuItem
			// 
			this.fichierToolStripMenuItem.BackColor = System.Drawing.Color.Transparent;
			this.fichierToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.nouveauToolStripMenuItem,
            this.ouvrirToolStripMenuItem,
            this.enregistrerToolStripMenuItem,
            this.enregistrerSousToolStripMenuItem,
            this.toolStripSeparator1,
            this.exporterLeCodeVersUnFichierTexteToolStripMenuItem,
            this.exporterEnFichierPDFToolStripMenuItem,
            this.toolStripSeparator2,
            this.quitterToolStripMenuItem});
			this.fichierToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.fichierToolStripMenuItem.Name = "fichierToolStripMenuItem";
			this.fichierToolStripMenuItem.Size = new System.Drawing.Size(76, 27);
			this.fichierToolStripMenuItem.Text = "Fichier";
			// 
			// nouveauToolStripMenuItem
			// 
			this.nouveauToolStripMenuItem.Image = ((System.Drawing.Image)(resources.GetObject("nouveauToolStripMenuItem.Image")));
			this.nouveauToolStripMenuItem.Name = "nouveauToolStripMenuItem";
			this.nouveauToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.nouveauToolStripMenuItem.Text = "Nouveau                                                        Ctrl + N ";
			this.nouveauToolStripMenuItem.Click += new System.EventHandler(this.nouveauToolStripMenuItem_Click);
			// 
			// ouvrirToolStripMenuItem
			// 
			this.ouvrirToolStripMenuItem.Name = "ouvrirToolStripMenuItem";
			this.ouvrirToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.ouvrirToolStripMenuItem.Text = "Ouvrir                                                             Ctrl + O";
			this.ouvrirToolStripMenuItem.Click += new System.EventHandler(this.ouvrirToolStripMenuItem_Click);
			// 
			// enregistrerToolStripMenuItem
			// 
			this.enregistrerToolStripMenuItem.Name = "enregistrerToolStripMenuItem";
			this.enregistrerToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.enregistrerToolStripMenuItem.Text = "Enregistrer                                                     Ctrl + S";
			this.enregistrerToolStripMenuItem.Click += new System.EventHandler(this.enregistrerToolStripMenuItem_Click);
			// 
			// enregistrerSousToolStripMenuItem
			// 
			this.enregistrerSousToolStripMenuItem.Name = "enregistrerSousToolStripMenuItem";
			this.enregistrerSousToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.enregistrerSousToolStripMenuItem.Text = "Enregistrer Sous";
			this.enregistrerSousToolStripMenuItem.Click += new System.EventHandler(this.enregistrerSousToolStripMenuItem_Click);
			// 
			// toolStripSeparator1
			// 
			this.toolStripSeparator1.Name = "toolStripSeparator1";
			this.toolStripSeparator1.Size = new System.Drawing.Size(449, 6);
			// 
			// exporterLeCodeVersUnFichierTexteToolStripMenuItem
			// 
			this.exporterLeCodeVersUnFichierTexteToolStripMenuItem.Name = "exporterLeCodeVersUnFichierTexteToolStripMenuItem";
			this.exporterLeCodeVersUnFichierTexteToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.exporterLeCodeVersUnFichierTexteToolStripMenuItem.Text = "Exporter le code vers un fichier texte";
			this.exporterLeCodeVersUnFichierTexteToolStripMenuItem.Click += new System.EventHandler(this.exporterLeCodeVersUnFichierTexteToolStripMenuItem_Click);
			// 
			// exporterEnFichierPDFToolStripMenuItem
			// 
			this.exporterEnFichierPDFToolStripMenuItem.Name = "exporterEnFichierPDFToolStripMenuItem";
			this.exporterEnFichierPDFToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.exporterEnFichierPDFToolStripMenuItem.Text = "Exporter en fichier PDF";
			this.exporterEnFichierPDFToolStripMenuItem.Click += new System.EventHandler(this.exporterEnFichierPDFToolStripMenuItem_Click);
			// 
			// toolStripSeparator2
			// 
			this.toolStripSeparator2.Name = "toolStripSeparator2";
			this.toolStripSeparator2.Size = new System.Drawing.Size(449, 6);
			// 
			// quitterToolStripMenuItem
			// 
			this.quitterToolStripMenuItem.Name = "quitterToolStripMenuItem";
			this.quitterToolStripMenuItem.Size = new System.Drawing.Size(452, 28);
			this.quitterToolStripMenuItem.Text = "Quitter";
			this.quitterToolStripMenuItem.Click += new System.EventHandler(this.quitterToolStripMenuItem_Click);
			// 
			// editionToolStripMenuItem
			// 
			this.editionToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.copierLigneCtrlCToolStripMenuItem,
            this.collerLigneCtrlVToolStripMenuItem,
            this.couperLigneCtrlXToolStripMenuItem,
            this.selctionnerToolStripMenuItem});
			this.editionToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.editionToolStripMenuItem.Name = "editionToolStripMenuItem";
			this.editionToolStripMenuItem.Size = new System.Drawing.Size(79, 27);
			this.editionToolStripMenuItem.Text = "Edition";
			// 
			// copierLigneCtrlCToolStripMenuItem
			// 
			this.copierLigneCtrlCToolStripMenuItem.Name = "copierLigneCtrlCToolStripMenuItem";
			this.copierLigneCtrlCToolStripMenuItem.Size = new System.Drawing.Size(294, 28);
			this.copierLigneCtrlCToolStripMenuItem.Text = "Copier ligne           Ctrl + C";
			this.copierLigneCtrlCToolStripMenuItem.Click += new System.EventHandler(this.copierLigneCtrlCToolStripMenuItem_Click);
			// 
			// collerLigneCtrlVToolStripMenuItem
			// 
			this.collerLigneCtrlVToolStripMenuItem.Name = "collerLigneCtrlVToolStripMenuItem";
			this.collerLigneCtrlVToolStripMenuItem.Size = new System.Drawing.Size(294, 28);
			this.collerLigneCtrlVToolStripMenuItem.Text = "Coller ligne            Ctrl + V";
			this.collerLigneCtrlVToolStripMenuItem.Click += new System.EventHandler(this.collerLigneCtrlVToolStripMenuItem_Click);
			// 
			// couperLigneCtrlXToolStripMenuItem
			// 
			this.couperLigneCtrlXToolStripMenuItem.Name = "couperLigneCtrlXToolStripMenuItem";
			this.couperLigneCtrlXToolStripMenuItem.Size = new System.Drawing.Size(294, 28);
			this.couperLigneCtrlXToolStripMenuItem.Text = "Couper ligne          Ctrl + X";
			this.couperLigneCtrlXToolStripMenuItem.Click += new System.EventHandler(this.couperLigneCtrlXToolStripMenuItem_Click);
			// 
			// selctionnerToolStripMenuItem
			// 
			this.selctionnerToolStripMenuItem.Name = "selctionnerToolStripMenuItem";
			this.selctionnerToolStripMenuItem.Size = new System.Drawing.Size(294, 28);
			this.selctionnerToolStripMenuItem.Text = "Selctionner tout     Ctrl + A";
			this.selctionnerToolStripMenuItem.Click += new System.EventHandler(this.selctionnerToolStripMenuItem_Click);
			// 
			// traductionToolStripMenuItem
			// 
			this.traductionToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.langageCToolStripMenuItem,
            this.langageCCToolStripMenuItem1,
            this.langagePythonToolStripMenuItem,
            this.langageJavaToolStripMenuItem,
            this.langageCToolStripMenuItem1,
            this.langageJavaScriptToolStripMenuItem});
			this.traductionToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.traductionToolStripMenuItem.Name = "traductionToolStripMenuItem";
			this.traductionToolStripMenuItem.Size = new System.Drawing.Size(109, 27);
			this.traductionToolStripMenuItem.Text = "Traduction";
			// 
			// langageCToolStripMenuItem
			// 
			this.langageCToolStripMenuItem.Name = "langageCToolStripMenuItem";
			this.langageCToolStripMenuItem.Size = new System.Drawing.Size(240, 28);
			this.langageCToolStripMenuItem.Text = "Langage C";
			this.langageCToolStripMenuItem.Click += new System.EventHandler(this.langageCToolStripMenuItem_Click);
			// 
			// langageCCToolStripMenuItem1
			// 
			this.langageCCToolStripMenuItem1.Name = "langageCCToolStripMenuItem1";
			this.langageCCToolStripMenuItem1.Size = new System.Drawing.Size(240, 28);
			this.langageCCToolStripMenuItem1.Text = "Langage C#";
			this.langageCCToolStripMenuItem1.Click += new System.EventHandler(this.langageCCToolStripMenuItem1_Click);
			// 
			// langagePythonToolStripMenuItem
			// 
			this.langagePythonToolStripMenuItem.Name = "langagePythonToolStripMenuItem";
			this.langagePythonToolStripMenuItem.Size = new System.Drawing.Size(240, 28);
			this.langagePythonToolStripMenuItem.Text = "Langage Python";
			this.langagePythonToolStripMenuItem.Click += new System.EventHandler(this.langagePythonToolStripMenuItem_Click);
			// 
			// langageJavaToolStripMenuItem
			// 
			this.langageJavaToolStripMenuItem.Name = "langageJavaToolStripMenuItem";
			this.langageJavaToolStripMenuItem.Size = new System.Drawing.Size(240, 28);
			this.langageJavaToolStripMenuItem.Text = "Langage Java";
			this.langageJavaToolStripMenuItem.Click += new System.EventHandler(this.langageJavaToolStripMenuItem_Click);
			// 
			// langageCToolStripMenuItem1
			// 
			this.langageCToolStripMenuItem1.Name = "langageCToolStripMenuItem1";
			this.langageCToolStripMenuItem1.Size = new System.Drawing.Size(240, 28);
			this.langageCToolStripMenuItem1.Text = "Langage C++";
			this.langageCToolStripMenuItem1.Click += new System.EventHandler(this.langageCToolStripMenuItem1_Click);
			// 
			// langageJavaScriptToolStripMenuItem
			// 
			this.langageJavaScriptToolStripMenuItem.Name = "langageJavaScriptToolStripMenuItem";
			this.langageJavaScriptToolStripMenuItem.Size = new System.Drawing.Size(240, 28);
			this.langageJavaScriptToolStripMenuItem.Text = "Langage JavaScript";
			this.langageJavaScriptToolStripMenuItem.Click += new System.EventHandler(this.langageJavaScriptToolStripMenuItem_Click);
			// 
			// activerLeModeSombreToolStripMenuItem
			// 
			this.activerLeModeSombreToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.BlackToolStripMenuItem,
            this.whiteToolStripMenuItem,
            this.blueNightToolStripMenuItem});
			this.activerLeModeSombreToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.activerLeModeSombreToolStripMenuItem.Name = "activerLeModeSombreToolStripMenuItem";
			this.activerLeModeSombreToolStripMenuItem.Size = new System.Drawing.Size(76, 27);
			this.activerLeModeSombreToolStripMenuItem.Text = "Thème";
			// 
			// BlackToolStripMenuItem
			// 
			this.BlackToolStripMenuItem.Name = "BlackToolStripMenuItem";
			this.BlackToolStripMenuItem.Size = new System.Drawing.Size(175, 28);
			this.BlackToolStripMenuItem.Text = "Black";
			this.BlackToolStripMenuItem.Click += new System.EventHandler(this.BlackToolStripMenuItem_Click);
			// 
			// whiteToolStripMenuItem
			// 
			this.whiteToolStripMenuItem.Name = "whiteToolStripMenuItem";
			this.whiteToolStripMenuItem.Size = new System.Drawing.Size(175, 28);
			this.whiteToolStripMenuItem.Text = "White";
			this.whiteToolStripMenuItem.Click += new System.EventHandler(this.whiteToolStripMenuItem_Click);
			// 
			// blueNightToolStripMenuItem
			// 
			this.blueNightToolStripMenuItem.Name = "blueNightToolStripMenuItem";
			this.blueNightToolStripMenuItem.Size = new System.Drawing.Size(175, 28);
			this.blueNightToolStripMenuItem.Text = "Blue Night";
			this.blueNightToolStripMenuItem.Click += new System.EventHandler(this.blueNightToolStripMenuItem_Click);
			// 
			// aideToolStripMenuItem
			// 
			this.aideToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.aideBToolStripMenuItem1,
            this.aProposAlgoCraftToolStripMenuItem});
			this.aideToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.aideToolStripMenuItem.Name = "aideToolStripMenuItem";
			this.aideToolStripMenuItem.Size = new System.Drawing.Size(60, 27);
			this.aideToolStripMenuItem.Text = "Aide";
			this.aideToolStripMenuItem.Click += new System.EventHandler(this.aideToolStripMenuItem_Click);
			// 
			// aideBToolStripMenuItem1
			// 
			this.aideBToolStripMenuItem1.Name = "aideBToolStripMenuItem1";
			this.aideBToolStripMenuItem1.Size = new System.Drawing.Size(243, 28);
			this.aideBToolStripMenuItem1.Text = "Aide";
			this.aideBToolStripMenuItem1.Click += new System.EventHandler(this.aideToolStripMenuItem1_Click);
			// 
			// aProposAlgoCraftToolStripMenuItem
			// 
			this.aProposAlgoCraftToolStripMenuItem.Name = "aProposAlgoCraftToolStripMenuItem";
			this.aProposAlgoCraftToolStripMenuItem.Size = new System.Drawing.Size(243, 28);
			this.aProposAlgoCraftToolStripMenuItem.Text = "A propos AlgoCraft";
			this.aProposAlgoCraftToolStripMenuItem.Click += new System.EventHandler(this.aProposAlgoCraftToolStripMenuItem_Click);
			// 
			// optionToolStripMenuItem
			// 
			this.optionToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.partageToolStripMenuItem,
            this.algorigrammeToolStripMenuItem,
            this.visualisationDesTableauxToolStripMenuItem});
			this.optionToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F);
			this.optionToolStripMenuItem.Name = "optionToolStripMenuItem";
			this.optionToolStripMenuItem.Size = new System.Drawing.Size(77, 27);
			this.optionToolStripMenuItem.Text = "Option";
			// 
			// partageToolStripMenuItem
			// 
			this.partageToolStripMenuItem.Name = "partageToolStripMenuItem";
			this.partageToolStripMenuItem.Size = new System.Drawing.Size(295, 28);
			this.partageToolStripMenuItem.Text = "Partage";
			this.partageToolStripMenuItem.Click += new System.EventHandler(this.partageToolStripMenuItem_Click);
			// 
			// algorigrammeToolStripMenuItem
			// 
			this.algorigrammeToolStripMenuItem.Name = "algorigrammeToolStripMenuItem";
			this.algorigrammeToolStripMenuItem.Size = new System.Drawing.Size(295, 28);
			this.algorigrammeToolStripMenuItem.Text = "Algorigramme";
			this.algorigrammeToolStripMenuItem.Click += new System.EventHandler(this.algorigrammeToolStripMenuItem_Click);
			// 
			// visualisationDesTableauxToolStripMenuItem
			// 
			this.visualisationDesTableauxToolStripMenuItem.Name = "visualisationDesTableauxToolStripMenuItem";
			this.visualisationDesTableauxToolStripMenuItem.Size = new System.Drawing.Size(295, 28);
			this.visualisationDesTableauxToolStripMenuItem.Text = "Visualisation des tableaux";
			this.visualisationDesTableauxToolStripMenuItem.Click += new System.EventHandler(this.visualisationDesTableauxToolStripMenuItem_Click);
			// 
			// langueToolStripMenuItem
			// 
			this.langueToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.françaisToolStripMenuItem,
            this.anglaisToolStripMenuItem});
			this.langueToolStripMenuItem.Font = new System.Drawing.Font("Palatino Linotype", 10.2F);
			this.langueToolStripMenuItem.Name = "langueToolStripMenuItem";
			this.langueToolStripMenuItem.Size = new System.Drawing.Size(80, 27);
			this.langueToolStripMenuItem.Text = "Langue";
			// 
			// françaisToolStripMenuItem
			// 
			this.françaisToolStripMenuItem.Name = "françaisToolStripMenuItem";
			this.françaisToolStripMenuItem.Size = new System.Drawing.Size(159, 28);
			this.françaisToolStripMenuItem.Text = "Français";
			this.françaisToolStripMenuItem.Click += new System.EventHandler(this.françaisToolStripMenuItem_Click);
			// 
			// anglaisToolStripMenuItem
			// 
			this.anglaisToolStripMenuItem.Name = "anglaisToolStripMenuItem";
			this.anglaisToolStripMenuItem.Size = new System.Drawing.Size(159, 28);
			this.anglaisToolStripMenuItem.Text = "Anglais";
			this.anglaisToolStripMenuItem.Click += new System.EventHandler(this.anglaisToolStripMenuItem_Click);
			// 
			// visualiserTableauxToolStripMenuItem
			// 
			this.visualiserTableauxToolStripMenuItem.Name = "visualiserTableauxToolStripMenuItem";
			this.visualiserTableauxToolStripMenuItem.Size = new System.Drawing.Size(32, 19);
			// 
			// MainForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackColor = System.Drawing.SystemColors.ActiveCaption;
			this.ClientSize = new System.Drawing.Size(1350, 771);
			this.Controls.Add(this.pnlAll1);
			this.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
			this.IsMdiContainer = true;
			this.Name = "MainForm";
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "AlgoTeach 3.0.0";
			this.Load += new System.EventHandler(this.Form1_Load);
			this.pnlAll1.ResumeLayout(false);
			this.pnlAll1.PerformLayout();
			this.pnlAll2.ResumeLayout(false);
			this.pnlAll2.PerformLayout();
			this.panel8.ResumeLayout(false);
			this.panel8.PerformLayout();
			this.pnl_Boucle_Prod_Fonc.ResumeLayout(false);
			this.panel1.ResumeLayout(false);
			this.pnlBoucles.ResumeLayout(false);
			this.gpbiteration.ResumeLayout(false);
			this.gpbBoucles.ResumeLayout(false);
			this.pnlProcedFonction.ResumeLayout(false);
			this.pnlFontionMath.ResumeLayout(false);
			this.menuStrip_onglets_1.ResumeLayout(false);
			this.menuStrip_onglets_1.PerformLayout();
			this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlAll1;
        private System.Windows.Forms.Panel pnlAll2;
        private System.Windows.Forms.Panel pnl_Boucle_Prod_Fonc;
        private System.Windows.Forms.Button btnTester;
        private System.Windows.Forms.Button btnBoucles;
        private System.Windows.Forms.RichTextBox rtbConsole;
        private System.Windows.Forms.Panel pnlNbLignes;
        public System.Windows.Forms.RichTextBox rtbCode;
        private System.Windows.Forms.TextBox txtApropos;
        private System.Windows.Forms.Label lblApropos;
        private System.Windows.Forms.MenuStrip menuStrip_onglets_1;
        private System.Windows.Forms.ToolStripMenuItem fichierToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editionToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem copierLigneCtrlCToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem collerLigneCtrlVToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem couperLigneCtrlXToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem selctionnerToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem traductionToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem langageCToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem langageCCToolStripMenuItem1;
        private System.Windows.Forms.ToolStripMenuItem langagePythonToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem activerLeModeSombreToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem BlackToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aideToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aideBToolStripMenuItem1;
        private System.Windows.Forms.ToolStripMenuItem aProposAlgoCraftToolStripMenuItem;
        private System.Windows.Forms.Button btnFontionMath;
        private System.Windows.Forms.Button btnProcedFonction;
        private System.Windows.Forms.RichTextBox rtbErreur;
        private System.Windows.Forms.Panel panel8;
        private System.Windows.Forms.Panel pnlBoucles;
        private System.Windows.Forms.Button btnNouveau;
        private System.Windows.Forms.Button btnUndo;
        private System.Windows.Forms.Button btnRedo;
        private System.Windows.Forms.Button button13;
        private System.Windows.Forms.Button btnEnregistrer;
        private System.Windows.Forms.Button btnOuvrirFichier;
        private System.Windows.Forms.ToolStripMenuItem whiteToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem blueNightToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem nouveauToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem ouvrirToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem enregistrerToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem enregistrerSousToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
        private System.Windows.Forms.ToolStripMenuItem exporterLeCodeVersUnFichierTexteToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem exporterEnFichierPDFToolStripMenuItem;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator2;
        private System.Windows.Forms.ToolStripMenuItem quitterToolStripMenuItem;
        private System.Windows.Forms.Button btnSi_Sinon;
        private System.Windows.Forms.Button btnAffectation;
        private System.Windows.Forms.Button btnEcrire;
        private System.Windows.Forms.Button btnSi;
        private System.Windows.Forms.Button btnLire;
        private System.Windows.Forms.Button btnCommentaire;
        private System.Windows.Forms.GroupBox gpbiteration;
        private System.Windows.Forms.Button btnPour;
        private System.Windows.Forms.Button btnTanque;
        private System.Windows.Forms.Button btnRepeter;
        private System.Windows.Forms.GroupBox gpbBoucles;
        private System.Windows.Forms.Panel pnlProcedFonction;
        private System.Windows.Forms.Button btnProcedure;
        private System.Windows.Forms.Button btnFonction;
        private System.Windows.Forms.Button btnCos;
        private System.Windows.Forms.Button btnSin;
        private System.Windows.Forms.Button btnMAx;
        private System.Windows.Forms.Button btnMin;
        private System.Windows.Forms.Button btnPow;
        private System.Windows.Forms.Button btnCaree;
        private System.Windows.Forms.Button btnAbsolu;
        private System.Windows.Forms.Panel pnlFontionMath;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button btnTan;
        public System.Windows.Forms.RichTextBox panelNomProjet;
        public System.Windows.Forms.Label label2;
        private System.Windows.Forms.ToolStripMenuItem optionToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem partageToolStripMenuItem;
        private ToolStripMenuItem visualiserTableauxToolStripMenuItem;
        private System.Windows.Forms.Label descriptionLabel;
        private System.Windows.Forms.Button btnProjets;
        private System.Windows.Forms.ToolStripMenuItem langueToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem françaisToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem anglaisToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem langageJavaToolStripMenuItem;
        private System.Windows.Forms.ListBox lstSuggestion;
        private System.Windows.Forms.ToolStripMenuItem langageCToolStripMenuItem1;
        private System.Windows.Forms.ToolStripMenuItem langageJavaScriptToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem algorigrammeToolStripMenuItem;
        private ToolStripMenuItem visualisationDesTableauxToolStripMenuItem;
    }
}

