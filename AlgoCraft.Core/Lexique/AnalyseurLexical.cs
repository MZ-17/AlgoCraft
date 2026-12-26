using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core.Lexique
{
    public enum TypeJeton
    {
        Mot,            // identifiant ou mot-clé (le sens est décidé par l'analyseur syntaxique)
        Entier,
        Reel,
        Chaine,
        Symbole,        // opérateurs et ponctuation : <- = <> ( ) [ ] , : . + - * / ^ ...
        FinLigne,       // fin d'instruction (retour à la ligne ou « ; »)
        FinFichier
    }

    public sealed class Jeton
    {
        public TypeJeton Type { get; }
        /// <summary>Texte tel qu'écrit dans le code (pour les messages et les noms).</summary>
        public string Texte { get; }
        /// <summary>Pour un mot : minuscules sans accents (« Écrire » → « ecrire »). Pour un symbole : le symbole normalisé.</summary>
        public string Norme { get; }
        public object Valeur { get; }
        public Position Position { get; }

        public Jeton(TypeJeton type, string texte, string norme, object valeur, Position position)
        {
            Type = type; Texte = texte; Norme = norme; Valeur = valeur; Position = position;
        }

        public bool EstMot(string norme) => Type == TypeJeton.Mot && Norme == norme;
        public bool EstSymbole(string s) => Type == TypeJeton.Symbole && Norme == s;

        public override string ToString() => Type switch
        {
            TypeJeton.FinLigne => "fin de ligne",
            TypeJeton.FinFichier => "fin du fichier",
            TypeJeton.Chaine => "\"" + Texte + "\"",
            _ => "« " + Texte + " »"
        };
    }

    /// <summary>
    /// Découpe le pseudo-code en jetons. Gère : commentaires // # /* */, chaînes "…" (\" ou "" pour un guillemet),
    /// nombres entiers et réels, flèches d'affectation (&lt;- ← :=), opérateurs Unicode (≠ ≤ ≥),
    /// apostrophes de « Jusqu'à » et « d'entier ».
    /// </summary>
    public sealed class AnalyseurLexical
    {
        private readonly string _src;
        private int _pos;
        private int _ligne = 1;
        private int _debutLigne;   // index du premier caractère de la ligne courante
        private readonly List<Jeton> _jetons = new List<Jeton>();

        public AnalyseurLexical(string source)
        {
            _src = (source ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        }

        public static List<Jeton> Decouper(string source) => new AnalyseurLexical(source).Executer();

        private Position Ici => new Position(_ligne, _pos - _debutLigne + 1);
        private char Car(int decalage = 0) => _pos + decalage < _src.Length ? _src[_pos + decalage] : '\0';

        public List<Jeton> Executer()
        {
            while (_pos < _src.Length)
            {
                char c = Car();

                if (c == '\n') { AjouterFinLigne(Ici); _pos++; _ligne++; _debutLigne = _pos; continue; }
                if (char.IsWhiteSpace(c) || c == '﻿') { _pos++; continue; }

                // Commentaires
                if (c == '/' && Car(1) == '/' || c == '#')
                {
                    int debut = _pos + (c == '#' ? 1 : 2);
                    while (_pos < _src.Length && Car() != '\n') _pos++;
                    NoterCommentaire(_ligne, _src.Substring(debut, _pos - debut));
                    continue;
                }
                if (c == '/' && Car(1) == '*') { SauterCommentaireBloc(); continue; }

                if (c == ';') { AjouterFinLigne(Ici); _pos++; continue; }
                if (c == '"' || c == '“' || c == '”' || c == '«') { LireChaine(); continue; }
                if (char.IsDigit(c) || (c == '.' && char.IsDigit(Car(1)) && !DernierEstValeur())) { LireNombre(); continue; }
                if (char.IsLetter(c) || c == '_') { LireMot(); continue; }
                if (c == '\'' || c == '’')
                    throw new ErreurAlgo(Ici, "Apostrophe inattendue.", "Les textes s'écrivent entre guillemets doubles : \"Bonjour\".");

                LireSymbole();
            }
            AjouterFinLigne(Ici);
            _jetons.Add(new Jeton(TypeJeton.FinFichier, "", "", null, Ici));
            return _jetons;
        }

        private bool DernierEstValeur()
        {
            if (_jetons.Count == 0) return false;
            var j = _jetons[_jetons.Count - 1];
            return j.Type == TypeJeton.Mot || j.Type == TypeJeton.Entier || j.Type == TypeJeton.Reel || j.EstSymbole(")") || j.EstSymbole("]");
        }

        private void AjouterFinLigne(Position p)
        {
            // Plusieurs fins de ligne consécutives n'en font qu'une
            if (_jetons.Count == 0 || _jetons[_jetons.Count - 1].Type == TypeJeton.FinLigne) return;
            _jetons.Add(new Jeton(TypeJeton.FinLigne, "", "", null, p));
        }

        private void SauterCommentaireBloc()
        {
            var debut = Ici;
            _pos += 2;
            int debutTexte = _pos, ligneTexte = _ligne;
            while (_pos < _src.Length && !(Car() == '*' && Car(1) == '/'))
            {
                if (Car() == '\n')
                {
                    NoterCommentaire(ligneTexte, _src.Substring(debutTexte, _pos - debutTexte));
                    _ligne++; _debutLigne = _pos + 1;
                    debutTexte = _pos + 1; ligneTexte = _ligne;
                }
                _pos++;
            }
            if (_pos >= _src.Length) throw new ErreurAlgo(debut, "Commentaire /* jamais fermé.", "Ajoutez */ à la fin du commentaire.");
            NoterCommentaire(ligneTexte, _src.Substring(debutTexte, _pos - debutTexte));
            _pos += 2;
        }

        /// <summary>Commentaires lus, dans l'ordre du texte (repris par les traducteurs).</summary>
        public List<Commentaire> Commentaires { get; } = new List<Commentaire>();

        private void NoterCommentaire(int ligne, string texte)
        {
            texte = texte.Trim().TrimStart('*').Trim();
            if (texte.Length == 0) return;
            // Commentaire en fin de ligne : une instruction le précède sur la même ligne
            bool finDeLigne = _jetons.Count > 0 && _jetons[_jetons.Count - 1].Type != TypeJeton.FinLigne
                              && _jetons[_jetons.Count - 1].Position.Ligne == ligne;
            Commentaires.Add(new Commentaire { Ligne = ligne, Texte = texte, FinDeLigne = finDeLigne });
        }

        private void LireChaine()
        {
            var debut = Ici;
            char ouvrant = Car();
            char fermant = ouvrant == '«' ? '»' : ouvrant == '“' ? '”' : '"';
            _pos++;
            var sb = new StringBuilder();
            while (true)
            {
                if (_pos >= _src.Length || Car() == '\n')
                    throw new ErreurAlgo(debut, "Texte jamais fermé : il manque le guillemet final.", "Exemple : Ecrire(\"Bonjour\")");
                char c = Car();
                if (c == '\\' && (Car(1) == '"' || Car(1) == '\\')) { sb.Append(Car(1)); _pos += 2; continue; }
                if (c == '\\' && Car(1) == 'n') { sb.Append('\n'); _pos += 2; continue; }
                if (c == '\\' && Car(1) == 't') { sb.Append('\t'); _pos += 2; continue; }
                if (c == fermant || (fermant == '"' && c == '”'))
                {
                    if (fermant == '"' && Car(1) == '"') { sb.Append('"'); _pos += 2; continue; }   // "" = un guillemet
                    _pos++;
                    break;
                }
                sb.Append(c); _pos++;
            }
            string s = sb.ToString();
            _jetons.Add(new Jeton(TypeJeton.Chaine, s, s, s, debut));
        }

        private void LireNombre()
        {
            var debut = Ici;
            int d = _pos;
            while (char.IsDigit(Car())) _pos++;
            bool reel = false;
            if (Car() == '.' && char.IsDigit(Car(1))) { reel = true; _pos++; while (char.IsDigit(Car())) _pos++; }
            if ((Car() == 'e' || Car() == 'E') && (char.IsDigit(Car(1)) || ((Car(1) == '-' || Car(1) == '+') && char.IsDigit(Car(2)))))
            {
                reel = true; _pos += 2; while (char.IsDigit(Car())) _pos++;
            }
            if (char.IsLetter(Car()) || Car() == '_')
                throw new ErreurAlgo(Ici, $"Nombre mal écrit : « {_src.Substring(d, _pos - d)}{Car()}… ».",
                    "Un nom de variable ne peut pas commencer par un chiffre.");
            string texte = _src.Substring(d, _pos - d);
            if (reel)
            {
                _jetons.Add(new Jeton(TypeJeton.Reel, texte, texte, double.Parse(texte, CultureInfo.InvariantCulture), debut));
            }
            else
            {
                if (!long.TryParse(texte, NumberStyles.None, CultureInfo.InvariantCulture, out long v) || v > int.MaxValue)
                    throw new ErreurAlgo(debut, $"Le nombre {texte} est trop grand pour un entier (maximum 2147483647).",
                        "Écrivez-le avec une partie décimale (ex. 3000000000.0) pour en faire un réel.");
                _jetons.Add(new Jeton(TypeJeton.Entier, texte, texte, (int)v, debut));
            }
        }

        private void LireMot()
        {
            var debut = Ici;
            int d = _pos;
            while (char.IsLetterOrDigit(Car()) || Car() == '_') _pos++;
            string texte = _src.Substring(d, _pos - d);
            string norme = Normaliser(texte);

            // « Jusqu'à » / « jusqu’à » → un seul mot
            if ((norme == "jusqu" || norme == "lorsqu" || norme == "qu") && (Car() == '\'' || Car() == '’') && char.IsLetter(Car(1)))
            {
                _pos++;
                int d2 = _pos;
                while (char.IsLetter(Car())) _pos++;
                texte = _src.Substring(d, _pos - d);
                norme = norme + Normaliser(_src.Substring(d2, _pos - d2));   // jusqua
                _jetons.Add(new Jeton(TypeJeton.Mot, texte, norme, null, debut));
                return;
            }
            // « tableau[5] d'entier » → « de » puis « entier »
            if (norme == "d" && (Car() == '\'' || Car() == '’') && char.IsLetter(Car(1)))
            {
                _pos++;
                _jetons.Add(new Jeton(TypeJeton.Mot, "de", "de", null, debut));
                return;
            }
            _jetons.Add(new Jeton(TypeJeton.Mot, texte, norme, null, debut));
        }

        private static readonly string[] _symboles =
        {
            "<-", "←", ":=", "<>", "!=", "≠", "<=", "≤", ">=", "≥", "==", "**", "..",
            "=", "<", ">", "+", "-", "*", "×", "/", "÷", "^", "%", "&", "(", ")", "[", "]", "{", "}", ",", ":", "."
        };

        private void LireSymbole()
        {
            var debut = Ici;
            foreach (var s in _symboles)
            {
                if (string.CompareOrdinal(_src, _pos, s, 0, s.Length) == 0)
                {
                    _pos += s.Length;
                    string norme = s switch
                    {
                        "←" => "<-", ":=" => "<-", "!=" => "<>", "≠" => "<>", "≤" => "<=", "≥" => ">=",
                        "==" => "=", "**" => "^", "×" => "*", "÷" => "/", _ => s
                    };
                    _jetons.Add(new Jeton(TypeJeton.Symbole, s, norme, null, debut));
                    return;
                }
            }
            throw new ErreurAlgo(debut, $"Caractère inattendu « {Car()} ».");
        }

        /// <summary>Minuscules sans accents : « Écrire » → « ecrire », « Répéter » → « repeter ».</summary>
        public static string Normaliser(string mot)
        {
            var d = mot.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (char c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }
}
