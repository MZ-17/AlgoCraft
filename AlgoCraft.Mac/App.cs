using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace AlgoCraft.Mac
{
    /// <summary>Application Avalonia : thème Fluent (clair ou sombre) et styles de l'éditeur AvaloniaEdit.</summary>
    public sealed class App : Application
    {
        public override void Initialize()
        {
            Name = "AlgoCraft";
            Styles.Add(new FluentTheme());
            Styles.Add(new StyleInclude(new Uri("avares://AlgoCraft/"))
            {
                Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml")
            });
            RequestedThemeVariant = Reglages.Charger().Sombre ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime bureau)
            {
                // Fichier .agc passé en argument (ouverture depuis le terminal ou une association de fichiers)
                string fichier = bureau.Args?.FirstOrDefault(a => a.EndsWith(".agc", StringComparison.OrdinalIgnoreCase) && File.Exists(a));
                bureau.MainWindow = new FenetrePrincipale(fichier);
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
