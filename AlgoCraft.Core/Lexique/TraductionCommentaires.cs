using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AlgoCraft.Core.Lexique
{
    /// <summary>
    /// Traduction des commentaires lors de la conversion des mots-clés (français ↔ anglais).
    /// Un commentaire libre de l'élève ne peut pas être traduit de façon fiable : on traduit les commentaires
    /// connus (ceux des exemples intégrés, des modèles insérés par la palette et l'autocomplétion, des modèles
    /// de projet) et les commentaires courts les plus fréquents ; les autres restent tels quels.
    /// </summary>
    public static partial class TraductionCommentaires
    {
        private static readonly Lazy<(Dictionary<string, string> FrEn, Dictionary<string, string> EnFr)> _dicos = new(() =>
        {
            var frEn = new Dictionary<string, string>();
            var enFr = new Dictionary<string, string>();
            foreach (var (fr, en) in Paires().Concat(Courants))
            {
                frEn.TryAdd(Cle(fr), en);
                enFr.TryAdd(Cle(en), fr);
            }
            return (frEn, enFr);
        });

        /// <summary>Clé de recherche : minuscules, sans accents, espaces et ponctuation finale normalisés.</summary>
        private static string Cle(string s)
        {
            s = AnalyseurLexical.Normaliser(s.Trim());
            s = Regex.Replace(s, @"\s+", " ");
            return s.TrimEnd('.', ':', ';', ' ', '!');
        }

        /// <summary>Traduction d'un texte de commentaire (sans les marques // ou #), ou null s'il est inconnu.</summary>
        public static string Traduire(string texte, bool versAnglais)
        {
            if (string.IsNullOrWhiteSpace(texte)) return null;
            var dico = versAnglais ? _dicos.Value.FrEn : _dicos.Value.EnFr;
            string t = texte.Trim();
            if (dico.TryGetValue(Cle(t), out var r)) return GarderFin(t, r);
            // Commentaire fait de plusieurs phrases connues : « Initialisation. Lecture des données. »
            var phrases = Regex.Split(t, @"(?<=[.!?])\s+").Where(p => p.Length > 0).ToList();
            if (phrases.Count > 1)
            {
                var traduites = phrases.Select(p => dico.TryGetValue(Cle(p), out var x) ? GarderFin(p, x) : null).ToList();
                if (traduites.All(x => x != null)) return string.Join(" ", traduites);
            }
            return null;
        }

        // Garde la ponctuation finale d'origine si la traduction n'en a pas
        private static string GarderFin(string origine, string traduction)
        {
            char fin = origine.Length > 0 ? origine[^1] : ' ';
            if ((fin == '.' || fin == ':') && traduction.Length > 0 && !char.IsPunctuation(traduction[^1])) return traduction + fin;
            return traduction;
        }

        /// <summary>Commentaires courts fréquents dans les algorithmes d'élèves.</summary>
        private static readonly (string fr, string en)[] Courants =
        {
            ("Déclaration des variables", "Variable declarations"),
            ("Déclarations", "Declarations"),
            ("Variables", "Variables"),
            ("Constantes", "Constants"),
            ("Initialisation", "Initialisation"),
            ("Initialisation des variables", "Variable initialisation"),
            ("Lecture des données", "Reading the data"),
            ("Saisie des données", "Data input"),
            ("Saisie", "Input"),
            ("Lecture", "Reading"),
            ("Calcul", "Calculation"),
            ("Calculs", "Calculations"),
            ("Traitement", "Processing"),
            ("Affichage", "Display"),
            ("Affichage du résultat", "Display the result"),
            ("Affichage des résultats", "Display the results"),
            ("Résultat", "Result"),
            ("Programme principal", "Main program"),
            ("Début du programme", "Start of the program"),
            ("Fin du programme", "End of the program"),
            ("Boucle principale", "Main loop"),
            ("Fonctions", "Functions"),
            ("Procédures", "Procedures"),
            ("Fonction principale", "Main function"),
            ("Parcours du tableau", "Going through the array"),
            ("Remplissage du tableau", "Filling the array"),
            ("Affichage du tableau", "Display the array"),
            ("Tri du tableau", "Sorting the array"),
            ("Recherche", "Search"),
            ("Échange", "Swap"),
            ("Compteur", "Counter"),
            ("Accumulateur", "Accumulator"),
            ("Somme", "Sum"),
            ("Moyenne", "Average"),
            ("Maximum", "Maximum"),
            ("Minimum", "Minimum"),
            ("Cas de base", "Base case"),
            ("Appel récursif", "Recursive call"),
            ("Contrôle de saisie", "Input check"),
            ("Vérification", "Check"),
            ("À compléter", "To be completed"),
            ("Écrivez vos instructions ici", "Write your instructions here"),
            ("Instructions", "Instructions"),
            ("Mon premier algorithme", "My first algorithm"),
        };
    }
}
