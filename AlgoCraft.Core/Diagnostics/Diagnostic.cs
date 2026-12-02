using System;
using System.Collections.Generic;

namespace AlgoCraft.Core.Diagnostics
{
    /// <summary>Position dans le code source (ligne et colonne comptées à partir de 1).</summary>
    public readonly struct Position
    {
        public int Ligne { get; }
        public int Colonne { get; }

        public Position(int ligne, int colonne) { Ligne = ligne; Colonne = colonne; }

        public static readonly Position Inconnue = new Position(0, 0);
        public bool EstConnue => Ligne > 0;
        public override string ToString() => EstConnue ? $"ligne {Ligne}, colonne {Colonne}" : "position inconnue";
    }

    public enum Gravite { Erreur, Avertissement }

    /// <summary>Message destiné à l'élève : où, quoi, et si possible comment corriger.</summary>
    public sealed class Diagnostic
    {
        /// <summary>
        /// Langue des messages affichés : en anglais, <see cref="Message"/>, <see cref="Conseil"/> et <see cref="ToString"/>
        /// sont traduits (voir <see cref="TraductionMessages"/>). Réglé par l'interface au changement de langue.
        /// </summary>
        public static bool Anglais { get; set; }

        public Gravite Gravite { get; }
        public Position Position { get; }
        public string Message => Anglais ? TraductionMessages.VersAnglais(MessageFrancais) : MessageFrancais;
        /// <summary>Conseil facultatif (« Vouliez-vous dire … ? », exemple de syntaxe…).</summary>
        public string Conseil => Anglais ? TraductionMessages.VersAnglais(ConseilFrancais) : ConseilFrancais;
        /// <summary>Texte d'origine, en français.</summary>
        public string MessageFrancais { get; }
        public string ConseilFrancais { get; }

        public Diagnostic(Gravite gravite, Position position, string message, string conseil = null)
        {
            Gravite = gravite; Position = position; MessageFrancais = message; ConseilFrancais = conseil;
        }

        public int Ligne => Position.Ligne;
        public int Colonne => Position.Colonne;

        /// <summary>Corrections automatiques proposées (bouton « Corriger », Ctrl+.).</summary>
        public List<Correctif> Correctifs { get; } = new List<Correctif>();

        /// <summary>Ajoute un ou plusieurs correctifs (les valeurs nulles sont ignorées) et renvoie ce diagnostic.</summary>
        public Diagnostic Avec(params Correctif[] correctifs)
        {
            foreach (var c in correctifs) if (c != null) Correctifs.Add(c);
            return this;
        }

        /// <summary>Texte complet : « Ligne 4, colonne 9 : … Conseil. »</summary>
        public override string ToString()
        {
            if (Anglais)
            {
                string place = Position.EstConnue ? $"Line {Position.Ligne}, column {Position.Colonne}" : "Error";
                return $"{(Gravite == Gravite.Avertissement ? "Warning — " : "")}{place}: {Message}" + (string.IsNullOrEmpty(Conseil) ? "" : " " + Conseil);
            }
            string lieu = Position.EstConnue ? $"Ligne {Position.Ligne}, colonne {Position.Colonne}" : "Erreur";
            string prefixe = Gravite == Gravite.Avertissement ? "Avertissement — " : "";
            return $"{prefixe}{lieu} : {Message}" + (string.IsNullOrEmpty(Conseil) ? "" : " " + Conseil);
        }
    }

    /// <summary>Erreur de syntaxe ou de sens détectée avant l'exécution.</summary>
    public class ErreurAlgo : Exception
    {
        public Diagnostic Diagnostic { get; }
        public ErreurAlgo(Position position, string message, string conseil = null)
            : this(new Diagnostic(Gravite.Erreur, position, message, conseil)) { }
        public ErreurAlgo(Diagnostic d) : base(d.ToString()) { Diagnostic = d; }
        public Position Position => Diagnostic.Position;

        /// <summary>Ajoute des correctifs au diagnostic de l'erreur : <c>throw Erreur(…).Avec(…)</c>.</summary>
        public ErreurAlgo Avec(params Correctif[] correctifs) { Diagnostic.Avec(correctifs); return this; }
    }

    /// <summary>Erreur survenue pendant l'exécution (division par zéro, indice hors limites…).</summary>
    public sealed class ErreurExecution : ErreurAlgo
    {
        public ErreurExecution(Position position, string message, string conseil = null) : base(position, message, conseil) { }
    }

    /// <summary>Suggestion orthographique : « Vouliez-vous dire « compteur » ? ».</summary>
    public static class Suggestions
    {
        public static string Proposer(string inconnu, IEnumerable<string> candidats)
        {
            string meilleur = Meilleur(inconnu, candidats);
            return meilleur != null ? $"Vouliez-vous dire « {meilleur} » ?" : null;
        }

        /// <summary>Nom le plus proche de <paramref name="inconnu"/> (faute de frappe), ou null.</summary>
        public static string Meilleur(string inconnu, IEnumerable<string> candidats)
        {
            if (string.IsNullOrEmpty(inconnu)) return null;
            string cible = inconnu.ToLowerInvariant();
            string meilleur = null; int meilleure = int.MaxValue;
            foreach (var c in candidats)
            {
                if (string.IsNullOrEmpty(c)) continue;
                int d = Distance(cible, c.ToLowerInvariant());
                if (d < meilleure) { meilleure = d; meilleur = c; }
            }
            int tolerance = Math.Min(2, Math.Max(1, inconnu.Length / 3));
            return meilleur != null && meilleure > 0 && meilleure <= tolerance ? meilleur : null;
        }

        private static int Distance(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }
    }
}
