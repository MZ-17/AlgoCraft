using System;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    public partial class FormIntro : Form
    {
        public FormIntro()
        {
            InitializeComponent();
            this.CenterToScreen();

            timer1.Interval = 3000;
            timer1.Start();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Stop();

            MainForm mainForm = new MainForm();
            mainForm.Show();
            this.Hide();
        }

        private void FormIntro_Load(object sender, EventArgs e)
        {

        }

        private void FormIntro_Load_1(object sender, EventArgs e)
        {

        }
    }
}
