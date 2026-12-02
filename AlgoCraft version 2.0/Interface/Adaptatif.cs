using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Affichage adaptatif (version 4.12) : les fenêtres construites dans le code donnent leurs tailles en pixels
    /// « à 96 ppp » (zoom Windows 100 %). Sans mise à l'échelle, à 125 % ou 150 % le texte grossit mais pas les
    /// emplacements, et les contrôles se chevauchent ; et une fenêtre de 1100 × 760 dépasse l'écran d'un portable.
    /// <see cref="Activer"/> règle les deux problèmes :
    ///   1. mise à l'échelle automatique selon le zoom (comme les fenêtres du concepteur Visual Studio) ;
    ///   2. au chargement et à chaque changement d'écran, la fenêtre (et sa taille minimale) est ramenée dans la zone
    ///      de travail de l'écran, recentrée, et peut défiler si son contenu est plus grand que la place disponible.
    /// </summary>
    internal static class Adaptatif
    {
        /// <summary>Marge laissée autour d'une fenêtre ramenée dans l'écran.</summary>
        private const int Marge = 16;

        /// <summary>
        /// À appeler à la fin du constructeur d'une fenêtre construite dans le code (tailles données à 96 ppp).
        /// <paramref name="mettreALEchelle"/> = faux pour une fenêtre déjà mise à l'échelle (concepteur, ou calculs
        /// faits avec LogicalToDeviceUnits) : seule la limite à l'écran est alors appliquée.
        /// </summary>
        public static void Activer(Form f, bool mettreALEchelle = true)
        {
            if (f == null) return;
            if (mettreALEchelle)
            {
                f.AutoScaleDimensions = new SizeF(96F, 96F);
                f.AutoScaleMode = AutoScaleMode.Dpi;
            }
            // Load : la mise à l'échelle automatique est déjà faite ; Shown : la position finale est connue.
            f.Load += (s, e) => TenirDansEcran(f, centrer: true);
            f.DpiChanged += (s, e) => f.BeginInvoke(new Action(() => TenirDansEcran(f, centrer: false)));
        }

        /// <summary>Zone de travail (sans la barre des tâches) de l'écran où s'affiche la fenêtre.</summary>
        public static Rectangle ZoneEcran(Form f)
        {
            try
            {
                Control reference = f.Owner != null && f.Owner.Visible ? f.Owner : (Control)f;
                if (!reference.IsHandleCreated && Form.ActiveForm != null) reference = Form.ActiveForm;
                return Screen.FromControl(reference).WorkingArea;
            }
            catch { return Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720); }
        }

        /// <summary>Ramène la fenêtre (taille, taille minimale, position) dans l'écran.</summary>
        public static void TenirDansEcran(Form f, bool centrer)
        {
            if (f == null || f.IsDisposed || f.WindowState != FormWindowState.Normal) return;
            var zone = ZoneEcran(f);
            int maxL = Math.Max(320, zone.Width - 2 * Marge), maxH = Math.Max(240, zone.Height - 2 * Marge);

            // La taille minimale ne doit jamais dépasser l'écran (sinon la fenêtre déborde, sans moyen de la réduire)
            var min = f.MinimumSize;
            if (min.Width > maxL || min.Height > maxH)
                f.MinimumSize = new Size(Math.Min(min.Width, maxL), Math.Min(min.Height, maxH));

            int l = Math.Min(f.Width, maxL), h = Math.Min(f.Height, maxH);
            bool reduite = l < f.Width || h < f.Height;
            if (reduite)
            {
                f.Size = new Size(l, h);
                // Fenêtre de taille fixe trop grande pour l'écran : son contenu défile au lieu d'être coupé
                if (f.FormBorderStyle == FormBorderStyle.FixedDialog || f.FormBorderStyle == FormBorderStyle.FixedSingle) f.AutoScroll = true;
            }

            var r = f.Bounds;
            if (centrer)
            {
                var centre = f.StartPosition == FormStartPosition.CenterParent && f.Owner != null && f.Owner.WindowState != FormWindowState.Minimized
                    ? new Point(f.Owner.Left + f.Owner.Width / 2, f.Owner.Top + f.Owner.Height / 2)
                    : new Point(zone.Left + zone.Width / 2, zone.Top + zone.Height / 2);
                if (f.StartPosition == FormStartPosition.CenterParent || f.StartPosition == FormStartPosition.CenterScreen || reduite)
                    r.Location = new Point(centre.X - r.Width / 2, centre.Y - r.Height / 2);
            }
            // Entièrement visible
            r.X = Math.Max(zone.Left, Math.Min(r.X, zone.Right - r.Width));
            r.Y = Math.Max(zone.Top, Math.Min(r.Y, zone.Bottom - r.Height));
            if (r.Location != f.Location) f.Location = r.Location;
        }

        /// <summary>Valeur en pixels à 96 ppp convertie pour l'écran du contrôle (zoom Windows).</summary>
        public static int D(Control c, int valeur) => c == null ? valeur : (int)Math.Round(valeur * (c.DeviceDpi / 96f));
    }
}
