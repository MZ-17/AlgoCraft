using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using AlgoCraft.Core.Execution;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;

namespace AlgoCraft.Mac
{
    /// <summary>Commande simple pour les raccourcis clavier.</summary>
    public sealed class Commande : ICommand
    {
        private readonly Action _action;
        public Commande(Action action) { _action = action; }
        public event EventHandler CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _action();
    }

    /// <summary>
    /// Soulignés ondulés sous les erreurs (rouge) et avertissements (jaune) de l'analyse en direct,
    /// comme dans VS Code.
    /// </summary>
    public sealed class MarqueursErreurs : IBackgroundRenderer
    {
        public sealed class Marque
        {
            public int Debut, Longueur;
            public bool EstErreur;
        }

        public List<Marque> Marques { get; } = new List<Marque>();
        public Color CouleurErreur = Colors.Red, CouleurAvertissement = Colors.Orange;

        public KnownLayer Layer => KnownLayer.Selection;

        public void Draw(TextView textView, DrawingContext drawingContext)
        {
            if (!textView.VisualLinesValid || Marques.Count == 0 || textView.Document == null) return;
            int longueurDoc = textView.Document.TextLength;
            foreach (var m in Marques)
            {
                if (m.Debut < 0 || m.Debut >= longueurDoc) continue;
                var segment = new TextSegment { StartOffset = m.Debut, Length = Math.Max(1, Math.Min(m.Longueur, longueurDoc - m.Debut)) };
                var stylo = new Pen(new SolidColorBrush(m.EstErreur ? CouleurErreur : CouleurAvertissement), 1.2);
                foreach (var r in BackgroundGeometryBuilder.GetRectsForSegment(textView, segment))
                {
                    var geometrie = new StreamGeometry();
                    using (var ctx = geometrie.Open())
                    {
                        double y = r.Bottom - 1.5, x = r.Left;
                        ctx.BeginFigure(new Point(x, y), false);
                        bool haut = true;
                        while (x < r.Right)
                        {
                            x = Math.Min(r.Right, x + 2.5);
                            ctx.LineTo(new Point(x, haut ? y - 2 : y));
                            haut = !haut;
                        }
                        ctx.EndFigure(false);
                    }
                    drawingContext.DrawGeometry(null, stylo, geometrie);
                }
            }
        }
    }

    /// <summary>
    /// Entrées-sorties de l'algorithme : la console de la fenêtre. L'interpréteur tourne sur son propre fil
    /// d'exécution ; Lire attend que l'utilisateur valide sa saisie dans la console.
    /// </summary>
    public sealed class EntreeSortieFenetre : IEntreeSortie
    {
        private readonly FenetrePrincipale _fenetre;
        private readonly SemaphoreSlim _reponse = new SemaphoreSlim(0);
        private string _saisie;
        private volatile bool _arrete;

        public EntreeSortieFenetre(FenetrePrincipale fenetre) { _fenetre = fenetre; }

        public void Ecrire(string texte) => Dispatcher.UIThread.Post(() => _fenetre.AjouterSortie(texte));

        public string Lire(DemandeLecture demande)
        {
            if (_arrete) return null;
            Dispatcher.UIThread.Post(() => _fenetre.DemanderSaisie(demande));
            _reponse.Wait();
            return _arrete ? null : _saisie;
        }

        public void Pause()
        {
            if (_arrete) return;
            Dispatcher.UIThread.Post(() => _fenetre.DemanderPause());
            _reponse.Wait();
        }

        public void Dessiner(Trace trace) => Dispatcher.UIThread.Post(() => _fenetre.Dessiner(trace));

        /// <summary>Saisie validée par l'utilisateur.</summary>
        public void Repondre(string texte) { _saisie = texte; _reponse.Release(); }

        /// <summary>Arrêt demandé : débloque une lecture en attente.</summary>
        public void Arreter() { _arrete = true; _reponse.Release(); }
    }

    /// <summary>Petites boîtes de dialogue (Avalonia n'a pas de MessageBox intégrée).</summary>
    public static class Dialogues
    {
        /// <summary>Affiche un message avec des boutons ; renvoie l'indice du bouton choisi (-1 si la fenêtre est fermée).</summary>
        public static async Task<int> Demander(Window proprietaire, string titre, string message, params string[] boutons)
        {
            int choix = -1;
            var fenetre = new Window
            {
                Title = titre,
                Width = 440,
                SizeToContent = SizeToContent.Height,
                CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false
            };
            var panneau = new StackPanel { Margin = new Thickness(22), Spacing = 18 };
            panneau.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
            var ligne = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
            for (int i = 0; i < boutons.Length; i++)
            {
                int k = i;
                var b = new Button { Content = boutons[i], MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
                if (i == 0) b.Classes.Add("accent");
                b.Click += (s, e) => { choix = k; fenetre.Close(); };
                ligne.Children.Add(b);
            }
            panneau.Children.Add(ligne);
            fenetre.Content = panneau;
            await fenetre.ShowDialog(proprietaire);
            return choix;
        }
    }
}
