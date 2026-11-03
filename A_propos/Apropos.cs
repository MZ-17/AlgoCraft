using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace A_propos
{
    public partial class Apropos : Form
    {
        public Apropos()
        {
            InitializeComponent();
            string code = "AlgoCraft 2.0.0 \n\nAlgoCraft: logiciel libre et multi-plateforme d'aide à l'élaboration et à l'exécution d'algorithmes.(interface graphique de création de pseudo-code algorithmique et d'interprétation du code ) \n\nCopyright(c) 2025/2026 par un  groupe  d'étudiants \n\n(Merci à M. NDJE MAN pour sa précieuse collaboration et aux utilisateurs pour leurs remarques et suggestions) \n\nSite internet : https://www.xm1math.net/algobox/";
            rtbAuteur_Version.SelectedText = code;
        }

        private void FermerApropos_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnAuteur_Version_Click(object sender, EventArgs e)
        {
            rtbAuteur_Version.Visible = true;
            rtbLicence.Visible = false;
        }

        private void btnLicence_Click(object sender, EventArgs e)
        {
            rtbAuteur_Version.Visible = false;
            rtbLicence.Visible = true;
        }

        private void Apropos_Load(object sender, EventArgs e)
        {

        }
    }
}
