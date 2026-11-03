namespace A_propos
{
    partial class Apropos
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
            this.panel1 = new System.Windows.Forms.Panel();
            this.rtbAuteur_Version = new System.Windows.Forms.RichTextBox();
            this.rtbLicence = new System.Windows.Forms.RichTextBox();
            this.richTextBox1 = new System.Windows.Forms.RichTextBox();
            this.FermerApropos = new System.Windows.Forms.Button();
            this.btnAuteur_Version = new System.Windows.Forms.Button();
            this.btnLicence = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.White;
            this.panel1.Controls.Add(this.rtbAuteur_Version);
            this.panel1.Controls.Add(this.rtbLicence);
            this.panel1.Controls.Add(this.richTextBox1);
            this.panel1.Location = new System.Drawing.Point(185, 62);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(699, 434);
            this.panel1.TabIndex = 0;
            // 
            // rtbAuteur_Version
            // 
            this.rtbAuteur_Version.BackColor = System.Drawing.Color.AliceBlue;
            this.rtbAuteur_Version.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbAuteur_Version.Location = new System.Drawing.Point(0, 0);
            this.rtbAuteur_Version.Name = "rtbAuteur_Version";
            this.rtbAuteur_Version.ReadOnly = true;
            this.rtbAuteur_Version.Size = new System.Drawing.Size(699, 434);
            this.rtbAuteur_Version.TabIndex = 46;
            this.rtbAuteur_Version.Text = "";
            // 
            // rtbLicence
            // 
            this.rtbLicence.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbLicence.Location = new System.Drawing.Point(0, 0);
            this.rtbLicence.Name = "rtbLicence";
            this.rtbLicence.Size = new System.Drawing.Size(699, 434);
            this.rtbLicence.TabIndex = 47;
            this.rtbLicence.Text = "";
            // 
            // richTextBox1
            // 
            this.richTextBox1.Location = new System.Drawing.Point(14, 21);
            this.richTextBox1.Name = "richTextBox1";
            this.richTextBox1.Size = new System.Drawing.Size(669, 401);
            this.richTextBox1.TabIndex = 45;
            this.richTextBox1.Text = "";
            // 
            // FermerApropos
            // 
            this.FermerApropos.BackColor = System.Drawing.Color.White;
            this.FermerApropos.FlatAppearance.BorderSize = 0;
            this.FermerApropos.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
            this.FermerApropos.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.FermerApropos.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.FermerApropos.ForeColor = System.Drawing.Color.Black;
            this.FermerApropos.Location = new System.Drawing.Point(772, 527);
            this.FermerApropos.Name = "FermerApropos";
            this.FermerApropos.Size = new System.Drawing.Size(112, 35);
            this.FermerApropos.TabIndex = 43;
            this.FermerApropos.Text = "OK";
            this.FermerApropos.UseVisualStyleBackColor = false;
            this.FermerApropos.Click += new System.EventHandler(this.FermerApropos_Click);
            // 
            // btnAuteur_Version
            // 
            this.btnAuteur_Version.BackColor = System.Drawing.Color.White;
            this.btnAuteur_Version.FlatAppearance.BorderSize = 0;
            this.btnAuteur_Version.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
            this.btnAuteur_Version.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAuteur_Version.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAuteur_Version.ForeColor = System.Drawing.Color.Black;
            this.btnAuteur_Version.Location = new System.Drawing.Point(185, 27);
            this.btnAuteur_Version.Name = "btnAuteur_Version";
            this.btnAuteur_Version.Size = new System.Drawing.Size(161, 35);
            this.btnAuteur_Version.TabIndex = 44;
            this.btnAuteur_Version.Text = "Auteur / Version";
            this.btnAuteur_Version.UseVisualStyleBackColor = false;
            this.btnAuteur_Version.Click += new System.EventHandler(this.btnAuteur_Version_Click);
            // 
            // btnLicence
            // 
            this.btnLicence.BackColor = System.Drawing.Color.White;
            this.btnLicence.FlatAppearance.BorderSize = 0;
            this.btnLicence.FlatAppearance.MouseOverBackColor = System.Drawing.Color.Silver;
            this.btnLicence.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLicence.Font = new System.Drawing.Font("Palatino Linotype", 10.2F, ((System.Drawing.FontStyle)((System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))), System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnLicence.ForeColor = System.Drawing.Color.Black;
            this.btnLicence.Location = new System.Drawing.Point(346, 27);
            this.btnLicence.Name = "btnLicence";
            this.btnLicence.Size = new System.Drawing.Size(112, 35);
            this.btnLicence.TabIndex = 44;
            this.btnLicence.Text = "Licence";
            this.btnLicence.UseVisualStyleBackColor = false;
            this.btnLicence.Click += new System.EventHandler(this.btnLicence_Click);
            // 
            // Apropos
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(3)))), ((int)(((byte)(9)))), ((int)(((byte)(39)))));
            this.ClientSize = new System.Drawing.Size(896, 584);
            this.Controls.Add(this.btnLicence);
            this.Controls.Add(this.btnAuteur_Version);
            this.Controls.Add(this.FermerApropos);
            this.Controls.Add(this.panel1);
            this.Name = "Apropos";
            this.Text = "A propos d\'AlgoTeach";
            this.Load += new System.EventHandler(this.Apropos_Load);
            this.panel1.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button FermerApropos;
        private System.Windows.Forms.Button btnAuteur_Version;
        private System.Windows.Forms.Button btnLicence;
        private System.Windows.Forms.RichTextBox rtbLicence;
        private System.Windows.Forms.RichTextBox rtbAuteur_Version;
        private System.Windows.Forms.RichTextBox richTextBox1;
    }
}

