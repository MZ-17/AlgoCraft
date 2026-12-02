using System;
using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Diagnostics;

namespace AlgoCraft.Core.Generation
{
    /// <summary>Résultat d'une traduction : le code produit, ou les erreurs qui l'empêchent.</summary>
    public sealed class ResultatTraduction
    {
        public string Langage { get; init; }
        public string Extension { get; init; }
        public string Code { get; init; }
        public IReadOnlyList<Diagnostic> Diagnostics { get; init; } = Array.Empty<Diagnostic>();
        public bool Reussi => Code != null;
    }

    /// <summary>
    /// Registre des générateurs : un générateur par langage cible, tous fondés sur le même arbre.
    /// Pour ajouter un langage : écrire une classe dérivée de <see cref="GenerateurCode"/> et l'enregistrer ici.
    /// </summary>
    public static class Traducteur
    {
        private static readonly List<Func<IGenerateurCode>> _fabriques = new List<Func<IGenerateurCode>>
        {
            () => new GenerateurPython(),
            () => new GenerateurC(),
            () => new GenerateurCpp(),
            () => new GenerateurCSharp(),
            () => new GenerateurJava(),
            () => new GenerateurJavaScript(),
        };

        public static void Enregistrer(Func<IGenerateurCode> fabrique) => _fabriques.Add(fabrique);

        public static IReadOnlyList<string> Langages => _fabriques.Select(f => f().Langage).ToList();

        public static IGenerateurCode Generateur(string langage)
        {
            string cle = Normaliser(langage);
            foreach (var f in _fabriques)
            {
                var g = f();
                if (Normaliser(g.Langage) == cle) return g;
            }
            throw new ArgumentException($"Langage « {langage} » non pris en charge. Langages disponibles : {string.Join(", ", Langages)}.");
        }

        private static string Normaliser(string l) => (l ?? "").Trim().ToLowerInvariant() switch
        {
            "js" or "javascript" or "node" => "javascript",
            "c#" or "csharp" or "cs" => "c#",
            "c++" or "cpp" => "c++",
            "py" or "python" or "python3" => "python",
            var x => x
        };

        /// <summary>Analyse le pseudo-code puis le traduit. En cas d'erreur, le code est null et les erreurs sont données.</summary>
        public static ResultatTraduction Traduire(string pseudoCode, string langage) => Traduire(pseudoCode, langage, null);

        /// <summary>Version 5 : <paramref name="cheminFichier"/> permet de résoudre « Importer "outils.agc" ».</summary>
        public static ResultatTraduction Traduire(string pseudoCode, string langage, string cheminFichier)
        {
            var g = Generateur(langage);
            var analyse = Compilateur.Analyser(pseudoCode, cheminFichier);
            if (!analyse.Reussi)
                return new ResultatTraduction { Langage = g.Langage, Extension = g.Extension, Diagnostics = analyse.Diagnostics };
            if (g is GenerateurCode gc && gc.NonPrisEnCharge(analyse.Programme) is string raison)
                return new ResultatTraduction
                {
                    Langage = g.Langage, Extension = g.Extension,
                    Diagnostics = analyse.Diagnostics.Append(new Diagnostic(Gravite.Erreur, Position.Inconnue, raison)).ToList()
                };
            return new ResultatTraduction { Langage = g.Langage, Extension = g.Extension, Code = g.Generer(analyse.Programme), Diagnostics = analyse.Diagnostics };
        }
    }
}
