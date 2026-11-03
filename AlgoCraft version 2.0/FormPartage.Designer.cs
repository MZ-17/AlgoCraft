namespace AlgoCraft_version_2._0
{
    partial class FormPartage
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormPartage));
            this.panel1 = new System.Windows.Forms.Panel();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.rbCodeActuel = new System.Windows.Forms.RadioButton();
            this.rbFichierExist = new System.Windows.Forms.RadioButton();
            this.pnlReseaux = new System.Windows.Forms.Panel();
            this.btnGmail = new System.Windows.Forms.Button();
            this.btnTelegram = new System.Windows.Forms.Button();
            this.btnWhatsApp = new System.Windows.Forms.Button();
            this.lblInstruction = new System.Windows.Forms.Label();
            this.btnAnnuler = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.pnlReseaux.SuspendLayout();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(18)))), ((int)(((byte)(18)))), ((int)(((byte)(32)))));
            this.panel1.Controls.Add(this.groupBox1);
            this.panel1.Controls.Add(this.pnlReseaux);
            this.panel1.Controls.Add(this.lblInstruction);
            this.panel1.Controls.Add(this.btnAnnuler);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel1.Location = new System.Drawing.Point(0, 0);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(664, 446);
            this.panel1.TabIndex = 0;
            this.panel1.Paint += new System.Windows.Forms.PaintEventHandler(this.panel1_Paint);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.rbCodeActuel);
            this.groupBox1.Controls.Add(this.rbFichierExist);
            this.groupBox1.ForeColor = System.Drawing.Color.White;
            this.groupBox1.Location = new System.Drawing.Point(43, 106);
            this.groupBox1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.groupBox1.Size = new System.Drawing.Size(225, 125);
            this.groupBox1.TabIndex = 7;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "choix du transferts";
            // 
            // rbCodeActuel
            // 
            this.rbCodeActuel.AutoSize = true;
            this.rbCodeActuel.ForeColor = System.Drawing.Color.White;
            this.rbCodeActuel.Location = new System.Drawing.Point(22, 26);
            this.rbCodeActuel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.rbCodeActuel.Name = "rbCodeActuel";
            this.rbCodeActuel.Size = new System.Drawing.Size(196, 24);
            this.rbCodeActuel.TabIndex = 0;
            this.rbCodeActuel.TabStop = true;
            this.rbCodeActuel.Text = "Exporter le code actuel";
            this.rbCodeActuel.UseVisualStyleBackColor = true;
            this.rbCodeActuel.Click += new System.EventHandler(this.btnPartagerRTB_Click);
            // 
            // rbFichierExist
            // 
            this.rbFichierExist.AutoSize = true;
            this.rbFichierExist.ForeColor = System.Drawing.Color.White;
            this.rbFichierExist.Location = new System.Drawing.Point(22, 75);
            this.rbFichierExist.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.rbFichierExist.Name = "rbFichierExist";
            this.rbFichierExist.Size = new System.Drawing.Size(150, 24);
            this.rbFichierExist.TabIndex = 1;
            this.rbFichierExist.TabStop = true;
            this.rbFichierExist.Text = "Choisir un fichier";
            this.rbFichierExist.UseVisualStyleBackColor = true;
            this.rbFichierExist.Click += new System.EventHandler(this.btnPartagerFichier_Click);
            // 
            // pnlReseaux
            // 
            this.pnlReseaux.Controls.Add(this.btnGmail);
            this.pnlReseaux.Controls.Add(this.btnTelegram);
            this.pnlReseaux.Controls.Add(this.btnWhatsApp);
            this.pnlReseaux.Location = new System.Drawing.Point(43, 276);
            this.pnlReseaux.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.pnlReseaux.Name = "pnlReseaux";
            this.pnlReseaux.Size = new System.Drawing.Size(371, 135);
            this.pnlReseaux.TabIndex = 6;
            // 
            // btnGmail
            // 
            this.btnGmail.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.email_icon;
            this.btnGmail.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnGmail.Location = new System.Drawing.Point(254, 15);
            this.btnGmail.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnGmail.Name = "btnGmail";
            this.btnGmail.Size = new System.Drawing.Size(90, 100);
            this.btnGmail.TabIndex = 3;
            this.btnGmail.UseVisualStyleBackColor = true;
            this.btnGmail.Click += new System.EventHandler(this.btnGmail_Click);
            // 
            // btnTelegram
            // 
            this.btnTelegram.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.telegram_icon;
            this.btnTelegram.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnTelegram.Location = new System.Drawing.Point(140, 15);
            this.btnTelegram.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnTelegram.Name = "btnTelegram";
            this.btnTelegram.Size = new System.Drawing.Size(90, 100);
            this.btnTelegram.TabIndex = 2;
            this.btnTelegram.UseVisualStyleBackColor = true;
            this.btnTelegram.Click += new System.EventHandler(this.btnTelegram_Click);
            // 
            // btnWhatsApp
            // 
            this.btnWhatsApp.BackgroundImage = global::AlgoCraft_version_2._0.Properties.Resources.whatsapp_icon;
            this.btnWhatsApp.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnWhatsApp.Location = new System.Drawing.Point(11, 15);
            this.btnWhatsApp.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnWhatsApp.Name = "btnWhatsApp";
            this.btnWhatsApp.Size = new System.Drawing.Size(90, 100);
            this.btnWhatsApp.TabIndex = 1;
            this.btnWhatsApp.UseVisualStyleBackColor = true;
            this.btnWhatsApp.Click += new System.EventHandler(this.btnWhatsApp_Click);
            // 
            // lblInstruction
            // 
            this.lblInstruction.AutoSize = true;
            this.lblInstruction.ForeColor = System.Drawing.Color.White;
            this.lblInstruction.Location = new System.Drawing.Point(39, 38);
            this.lblInstruction.Name = "lblInstruction";
            this.lblInstruction.Size = new System.Drawing.Size(344, 20);
            this.lblInstruction.TabIndex = 5;
            this.lblInstruction.Text = "Choisissez un fichier ou partagez le code actuel";
            // 
            // btnAnnuler
            // 
            this.btnAnnuler.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAnnuler.Location = new System.Drawing.Point(453, 380);
            this.btnAnnuler.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnAnnuler.Name = "btnAnnuler";
            this.btnAnnuler.Size = new System.Drawing.Size(118, 51);
            this.btnAnnuler.TabIndex = 0;
            this.btnAnnuler.Text = "Annuler";
            this.btnAnnuler.UseVisualStyleBackColor = true;
            this.btnAnnuler.Click += new System.EventHandler(this.btnAnnuler_Click);
            // 
            // FormPartage
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(664, 446);
            this.Controls.Add(this.panel1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.Name = "FormPartage";
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "FormPartage";
            this.TopMost = true;
            this.Load += new System.EventHandler(this.FormPartage_Load);
            this.Click += new System.EventHandler(this.FormPartage_Load);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.pnlReseaux.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.RadioButton rbFichierExist;
        private System.Windows.Forms.RadioButton rbCodeActuel;
        private System.Windows.Forms.Button btnTelegram;
        private System.Windows.Forms.Button btnWhatsApp;
        private System.Windows.Forms.Button btnAnnuler;
        private System.Windows.Forms.Panel pnlReseaux;
        private System.Windows.Forms.Label lblInstruction;
        private System.Windows.Forms.Button btnGmail;
        private System.Windows.Forms.GroupBox groupBox1;
    }
}