using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlgoCraft_version_2._0
{
    public static class ThemeManager
    {
        public static Color BackColor { get; set; } = Color.White;
        public static Color ForeColor { get; set; } = Color.Black;
        public static Color PanelColor { get; set; } = Color.FromArgb(153, 180, 209);
        public static Color ButtonColor { get; set; } = Color.FromArgb(153, 180, 209);

        // Événement pour notifier les changements de thème
        public static event Action ThemeChanged;

        public static void AppliquerTheme(Color backColor, Color foreColor, Color panelColor, Color buttonColor)
        {
            BackColor = backColor;
            ForeColor = foreColor;
            PanelColor = panelColor;
            ButtonColor = buttonColor;

            ThemeChanged?.Invoke();
        }

        public static void AppliquerThemeWhite()
        {
            AppliquerTheme(
                Color.White,
                Color.Black,
                Color.FromArgb(153, 180, 209),
                Color.FromArgb(153, 180, 209)
            );
        }

        public static void AppliquerThemeDark()
        {
            AppliquerTheme(
                Color.FromArgb(36, 41, 46),
                Color.White,
                Color.FromArgb(46, 51, 56),
                Color.FromArgb(46, 51, 56)
            );
        }

        public static void AppliquerThemeBlueNight()
        {
            AppliquerTheme(
                Color.FromArgb(3, 9, 39),
                Color.White,
                Color.FromArgb(13, 19, 49),
                Color.FromArgb(13, 19, 49)
            );
        }

        // 🔥 INITIALISATION AU DÉMARRAGE
        static ThemeManager()
        {
            AppliquerThemeWhite(); // Thème par défaut
        }
    }
}