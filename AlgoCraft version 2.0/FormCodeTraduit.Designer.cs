namespace AlgoCraft_version_2._0
{
    partial class FormCodeTraduit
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormCodeTraduit));
			this.rtbCodeTraduit = new System.Windows.Forms.RichTextBox();
			this.panelBoutons = new System.Windows.Forms.Panel();
			this.btnEnregistrer = new System.Windows.Forms.Button();
			this.btnCopier = new System.Windows.Forms.Button();
			this.panelBoutons.SuspendLayout();
			this.SuspendLayout();
			// 
			// rtbCodeTraduit
			// 
			this.rtbCodeTraduit.BackColor = System.Drawing.SystemColors.Info;
			this.rtbCodeTraduit.Font = new System.Drawing.Font("Consolas", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.rtbCodeTraduit.Location = new System.Drawing.Point(0, 1);
			this.rtbCodeTraduit.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
			this.rtbCodeTraduit.Name = "rtbCodeTraduit";
			this.rtbCodeTraduit.Size = new System.Drawing.Size(1196, 826);
			this.rtbCodeTraduit.TabIndex = 0;
			this.rtbCodeTraduit.Text = "";
			this.rtbCodeTraduit.WordWrap = false;
			this.rtbCodeTraduit.TextChanged += new System.EventHandler(this.rtbCodeTraduit_TextChanged);
			// 
			// panelBoutons
			// 
			this.panelBoutons.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(8)))), ((int)(((byte)(41)))));
			this.panelBoutons.Controls.Add(this.btnEnregistrer);
			this.panelBoutons.Controls.Add(this.btnCopier);
			this.panelBoutons.Dock = System.Windows.Forms.DockStyle.Bottom;
			this.panelBoutons.Location = new System.Drawing.Point(0, 424);
			this.panelBoutons.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
			this.panelBoutons.Name = "panelBoutons";
			this.panelBoutons.Size = new System.Drawing.Size(1228, 98);
			this.panelBoutons.TabIndex = 1;
			this.panelBoutons.Paint += new System.Windows.Forms.PaintEventHandler(this.panelBoutons_Paint);
			// 
			// btnEnregistrer
			// 
			this.btnEnregistrer.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.btnEnregistrer.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnEnregistrer.Location = new System.Drawing.Point(1025, 25);
			this.btnEnregistrer.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
			this.btnEnregistrer.Name = "btnEnregistrer";
			this.btnEnregistrer.Size = new System.Drawing.Size(188, 60);
			this.btnEnregistrer.TabIndex = 0;
			this.btnEnregistrer.Text = "Enregistrer";
			this.btnEnregistrer.UseVisualStyleBackColor = true;
			this.btnEnregistrer.Click += new System.EventHandler(this.btnEnregistrer_Click);
			// 
			// btnCopier
			// 
			this.btnCopier.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.btnCopier.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.btnCopier.Location = new System.Drawing.Point(859, 25);
			this.btnCopier.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
			this.btnCopier.Name = "btnCopier";
			this.btnCopier.Size = new System.Drawing.Size(159, 60);
			this.btnCopier.TabIndex = 0;
			this.btnCopier.Text = "Copier";
			this.btnCopier.UseVisualStyleBackColor = true;
			this.btnCopier.Click += new System.EventHandler(this.btnCopier_Click);
			// 
			// FormCodeTraduit
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(1228, 522);
			this.Controls.Add(this.panelBoutons);
			this.Controls.Add(this.rtbCodeTraduit);
			this.Font = new System.Drawing.Font("Montserrat SemiBold", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
			this.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
			this.MaximizeBox = false;
			this.Name = "FormCodeTraduit";
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			this.Text = "Code Traduit - AlgoTeach";
			this.panelBoutons.ResumeLayout(false);
			this.ResumeLayout(false);

        }


        #endregion

        private System.Windows.Forms.RichTextBox rtbCodeTraduit;
        private System.Windows.Forms.Panel panelBoutons;
        private System.Windows.Forms.Button btnEnregistrer;
        private System.Windows.Forms.Button btnCopier;
    }
}