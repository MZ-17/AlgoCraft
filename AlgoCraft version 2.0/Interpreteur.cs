using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Linq;
using Microsoft.VisualBasic;

namespace AlgoCraft_version_2._0
{
    // Exception interne pour propager un Retourner() à travers Si/Pour/TantQue
    internal class RetourException : Exception
    {
        public object Valeur { get; }
        public RetourException(object valeur) : base("Retour") { Valeur = valeur; }
    }

    public class Interpreteur
    {
        private Stack<object> _pileRetours = new Stack<object>();
        private Stack<Dictionary<string, Variable>> _pileContextes = new Stack<Dictionary<string, Variable>>();


        private Dictionary<string, Fonction> fonctions = new Dictionary<string, Fonction>();
        private Dictionary<string, Procedure> procedures = new Dictionary<string, Procedure>();
        private Dictionary<string, Structure> structures = new Dictionary<string, Structure>();
        private Dictionary<string, Variable> variables = new Dictionary<string, Variable>();
        // Tableaux dont l'initialisation est différée (déclarés dans la section Variables avec expressions)
        private Dictionary<string, Tuple<string, string>> _deferredTableaux1D = new Dictionary<string, Tuple<string, string>>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, Tuple<string, string, string>> _deferredTableaux2D = new Dictionary<string, Tuple<string, string, string>>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, Tuple<string, string, string, string>> _deferredTableaux3D = new Dictionary<string, Tuple<string, string, string, string>>(StringComparer.OrdinalIgnoreCase);
        // ÉVÉNEMENTS POUR NOTIFIER LES DÉCLARATIONS
        public event Action<string> VariableDeclaree;
        public event Action<string, Dictionary<string, string>> StructureDeclaree;
        // ÉVÉNEMENT : ligne en erreur (numéro de ligne, message)
        public event Action<int, string> LigneEnErreur;

        // ── MODE PAS-À-PAS ─────────────────────────────────────────────────────
        // Déclenché avant chaque instruction exécutable : (index, texte, état variables)
        public event Action<int, string, Dictionary<string, string>> AvantExecutionLigne;

        private readonly System.Threading.SemaphoreSlim _pauseEtape =
            new System.Threading.SemaphoreSlim(0, 1);
        private bool _modePasAPas = false;
        private volatile bool _continuerSansPause = false;
        private System.Threading.CancellationToken _tokenAnnulation =
            System.Threading.CancellationToken.None;

        public bool ModePasAPasActif => _modePasAPas;
        public bool EstEnAnglais      => _estEnAnglais;

        // Source des valeurs pour Lire : reçoit le nom de la variable, renvoie le texte saisi
        // (null = annulation). Par défaut, une boîte de saisie ; remplaçable pour les tests.
        public Func<string, string> LecteurEntree { get; set; }

        private string DemanderValeur(string varName)
        {
            _chronoCalcul.Stop();   // le temps de saisie ne compte pas comme du calcul
            try
            {
                if (LecteurEntree != null) return LecteurEntree(varName);
                string invite = _estEnAnglais ? $"Enter the value of {varName}:" : $"Entrez la valeur de {varName} :";
                return Interaction.InputBox(invite, _estEnAnglais ? "Read" : "Lire", "");
            }
            finally
            {
                _chronoCalcul.Start();
            }
        }

        public void ActiverModePasAPas(bool activer,
            System.Threading.CancellationToken token = default)
        {
            _modePasAPas = activer;
            _continuerSansPause = !activer;
            _tokenAnnulation = token;
            // Vider le semaphore pour repartir proprement
            while (_pauseEtape.CurrentCount > 0) _pauseEtape.Wait(0);
        }

        /// <summary>Débloque une étape (clic bouton "Étape suivante").</summary>
        public void EtapeSuivante()
        {
            if (_modePasAPas && !_continuerSansPause && _pauseEtape.CurrentCount == 0)
                _pauseEtape.Release();
        }

        /// <summary>Passe en mode "continuer jusqu'à la fin" (clic bouton "Continuer").</summary>
        public void ContinuerSansPause()
        {
            _continuerSansPause = true;
            if (_pauseEtape.CurrentCount == 0) _pauseEtape.Release();
        }

        /// <summary>Retourne l'état courant de toutes les variables (nom → [type] valeur).</summary>
        public Dictionary<string, string> GetEtatVariables()
        {
            var etat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in variables)
            {
                if (kv.Value == null) { etat[kv.Key] = "(null)"; continue; }
                string valStr;
                if (kv.Value.EstTableau)
                    valStr = "[tableau]";
                else if (kv.Value.EstTableau2D)
                    valStr = "[tableau 2D]";
                else
                    valStr = kv.Value.Valeur?.ToString() ?? "(non initialisé)";
                etat[kv.Key] = $"{kv.Value.Type} = {valStr}";
            }
            return etat;
        }

        // Appelé en interne avant chaque instruction réellement exécutable
        private void NotifierEtape(int index, string ligne)
        {
            // Toujours vérifier l'annulation en premier, même en mode "continuer"
            _tokenAnnulation.ThrowIfCancellationRequested();
            if (!_modePasAPas || _continuerSansPause) return;
            AvantExecutionLigne?.Invoke(index, ligne, GetEtatVariables());
            // Wait lève OperationCanceledException si le token est annulé pendant l'attente
            _chronoCalcul.Stop();
            try { _pauseEtape.Wait(_tokenAnnulation); }
            finally { _chronoCalcul.Start(); }
            _tokenAnnulation.ThrowIfCancellationRequested();
        }
        // ───────────────────────────────────────────────────────────────────────

        #region Champs pour l'internationalisation
        private Dictionary<string, string> _motsClesFrancais = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _motsClesAnglais = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private bool _estEnAnglais = false;
        #endregion

        #region Champs privés
        // Permet d'accepter des objets de test (MockConsole / MockErrors) ou de véritables RichTextBox
        private object _consoleObj;
        private object _errorObj;
        #endregion

        #region Constructeur avec initialisation des langues

        // Marshale une action vers le thread UI si le contrôle est un Control WinForms.
        // BeginInvoke (async) évite tout deadlock avec le thread d'exécution de l'interpréteur.
        private static void MarshalerSurUI(object ctrl, Action action)
        {
            if (ctrl == null) return;
            try
            {
                var tp = ctrl.GetType();
                var propIR = tp.GetProperty("InvokeRequired");
                if (propIR != null && (bool)propIR.GetValue(ctrl) == true)
                {
                    var mBI = tp.GetMethod("BeginInvoke", new Type[] { typeof(Delegate) });
                    if (mBI != null) { mBI.Invoke(ctrl, new object[] { action }); return; }
                }
            }
            catch { }
            try { action(); } catch { }
        }

        // Helpers pour écrire/effacer la console ou la zone d'erreur (thread-safe)
        private void AppendConsole(string text)
        {
            if (_consoleObj == null) return;
            var obj = _consoleObj;
            MarshalerSurUI(obj, () =>
            {
                var t = obj.GetType();
                var mAppend = t.GetMethod("AppendText");
                if (mAppend != null) { mAppend.Invoke(obj, new object[] { text }); return; }
                var mWrite = t.GetMethod("Write");
                if (mWrite != null) { mWrite.Invoke(obj, new object[] { text }); return; }
                var mWriteLine = t.GetMethod("WriteLine");
                if (mWriteLine != null) { mWriteLine.Invoke(obj, new object[] { text }); return; }
                var sbField = t.GetField("_sb", BindingFlags.NonPublic | BindingFlags.Instance);
                if (sbField != null && sbField.FieldType == typeof(StringBuilder))
                    ((StringBuilder)sbField.GetValue(obj)).Append(text);
            });
        }

        private void AppendError(string text)
        {
            if (_errorObj == null) return;
            var obj = _errorObj;
            MarshalerSurUI(obj, () =>
            {
                var t = obj.GetType();
                var mAdd = t.GetMethod("Add");
                if (mAdd != null) { mAdd.Invoke(obj, new object[] { text }); return; }
                var mWrite = t.GetMethod("Write");
                if (mWrite != null) { mWrite.Invoke(obj, new object[] { text }); return; }
                var sbField = t.GetField("_sb", BindingFlags.NonPublic | BindingFlags.Instance);
                if (sbField != null && sbField.FieldType == typeof(StringBuilder))
                    ((StringBuilder)sbField.GetValue(obj)).Append(text);
            });
        }

        private void ClearConsole()
        {
            if (_consoleObj == null) return;
            var obj = _consoleObj;
            MarshalerSurUI(obj, () =>
            {
                var t = obj.GetType();
                var mClear = t.GetMethod("Clear");
                if (mClear != null) { mClear.Invoke(obj, null); return; }
                var sbField = t.GetField("_sb", BindingFlags.NonPublic | BindingFlags.Instance);
                if (sbField != null && sbField.FieldType == typeof(StringBuilder))
                    ((StringBuilder)sbField.GetValue(obj)).Clear();
            });
        }

        private void ClearError()
        {
            if (_errorObj == null) return;
            var obj = _errorObj;
            MarshalerSurUI(obj, () =>
            {
                var t = obj.GetType();
                var mClear = t.GetMethod("Clear");
                if (mClear != null) { mClear.Invoke(obj, null); return; }
                var sbField = t.GetField("_sb", BindingFlags.NonPublic | BindingFlags.Instance);
                if (sbField != null && sbField.FieldType == typeof(StringBuilder))
                    ((StringBuilder)sbField.GetValue(obj)).Clear();
            });
        }

        // Constructeur alternatif pour les tests (ne dépend pas de System.Windows.Forms dans la signature)
        public Interpreteur(object console, object erreur, bool estEnAnglais = false)
        {
            _consoleObj = console;
            _errorObj = erreur;
            _estEnAnglais = estEnAnglais;

            InitialiserDictionnaires();
            _evaluateur = new EvaluateurExpression(TrouverVariable, AppelerFonctionDepuisExpression);
        }

        private readonly EvaluateurExpression _evaluateur;

        // Garde-fous : une erreur claire plutôt qu'un plantage ou un gel de l'interface
        private const int ProfondeurAppelsMax = 1000;
        private int _profondeurAppels;

        // Durée maximale de calcul (hors attente d'une saisie ou d'un clic en pas-à-pas)
        // avant d'arrêter une boucle qui ne se termine pas : l'interface est figée pendant ce temps.
        public double DureeMaxSecondes { get; set; } = 20;
        private readonly System.Diagnostics.Stopwatch _chronoCalcul = new System.Diagnostics.Stopwatch();

        private Variable TrouverVariable(string nom)
        {
            if (variables.TryGetValue(nom, out var v)) return v;
            foreach (var kv in variables)
                if (string.Equals(kv.Key, nom, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            return null;
        }

        private string TrouverNomFonction(string nom)
        {
            if (fonctions.ContainsKey(nom)) return nom;
            return fonctions.Keys.FirstOrDefault(k => string.Equals(k, nom, StringComparison.OrdinalIgnoreCase));
        }

        private Tuple<bool, object> AppelerFonctionDepuisExpression(string nom, object[] valeurs)
        {
            string nomReel = TrouverNomFonction(nom);
            if (nomReel == null) return Tuple.Create(false, (object)null);
            return Tuple.Create(true, AppelerFonctionAvecValeurs(nomReel, valeurs));
        }

        // Un dépassement de pile .NET tue le processus sans pouvoir être intercepté :
        // on s'arrête avant, avec un message compréhensible.
        private void VerifierProfondeur(string nom)
        {
            bool pileSuffisante = true;
            try { System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack(); }
            catch (InsufficientExecutionStackException) { pileSuffisante = false; }

            if (!pileSuffisante || _profondeurAppels >= ProfondeurAppelsMax)
                throw new Exception($"Trop d'appels imbriqués de '{nom}' ({_profondeurAppels}) : récursivité sans condition d'arrêt ?");
        }

        // "Variable 'compteurr' non déclarée" → " Vouliez-vous dire « compteur » ?"
        private string SuggererCorrection(string message)
        {
            var m = Regex.Match(message, @"^(?:Variable|Fonction ou procédure|Fonction) '([^']+)' non (?:déclarée|définie)");
            if (!m.Success) return "";
            string inconnu = m.Groups[1].Value;

            var candidats = new List<string> { "Ecrire", "Lire", "Retourne" };
            candidats.AddRange(variables.Keys);
            candidats.AddRange(fonctions.Keys);
            candidats.AddRange(procedures.Keys);

            string meilleur = null;
            int meilleureDistance = int.MaxValue;
            foreach (string c in candidats.Distinct())
            {
                int d = DistanceEdition(inconnu.ToLowerInvariant(), c.ToLowerInvariant());
                if (d < meilleureDistance) { meilleureDistance = d; meilleur = c; }
            }
            // Au plus 2 fautes, et pas plus du tiers du mot
            return meilleur != null && meilleureDistance > 0 && meilleureDistance <= Math.Min(2, Math.Max(1, inconnu.Length / 3))
                ? $" Vouliez-vous dire « {meilleur} » ?"
                : "";
        }

        private static int DistanceEdition(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }

        private void VerifierIterations(ref int compteur, string boucle)
        {
            if (++compteur % 1000 == 0 && _chronoCalcul.Elapsed.TotalSeconds > DureeMaxSecondes)
                throw new Exception($"Boucle {boucle} arrêtée après {compteur:N0} tours et {DureeMaxSecondes:0} s de calcul : boucle infinie probable (la condition ne change jamais ?).");
        }

        private void InitialiserDictionnaires()
        {
            // Mots-clés français → anglais
            _motsClesFrancais = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                // Structures
                { "Algorithme", "Algorithm" },
                { "Variables", "Variables" },
                { "Debut", "Begin" },
                { "Fin", "End" },
                { "Structure", "Struct" },
                { "FinStructure", "EndStruct" },
                
                // Entrées/Sorties
                { "Ecrire", "Print" },
                { "Lire", "Read" },
                
                // Contrôle
                { "Si", "If" },
                { "Alors", "Then" },
                { "Sinon", "Else" },
                { "FinSi", "EndIf" },
                
                // Boucles
                { "Pour", "For" },
                { "Faire", "Do" },
                { "FinPour", "EndFor" },
                { "Tant", "While" },
                { "FinTantQue", "EndWhile" },
                { "Repeter", "Repeat" },
                { "Jusqua", "Until" },
                
                // Fonctions/Procédures
                { "Procedure", "Procedure" },
                { "Fonction", "Function" },
                { "DebutProcedure", "BeginProcedure" },
                { "FinProcedure", "EndProcedure" },
                { "DebutFonction", "BeginFunction" },
                { "FinFonction", "EndFunction" },
                { "Retourne", "Return" },
                
                // Types
                { "entier", "integer" },
                { "reel", "real" },
                { "chaine", "string" },
                { "booleen", "boolean" },
                
                // Fonctions mathématiques
                { "Absolu", "Abs" },
                { "Racine", "Sqrt" },
                { "Cos", "Cos" },
                { "Sin", "Sin" },
                { "Tan", "Tan" },
                { "Maximum", "Max" },
                { "Minimum", "Min" },
                { "Puissance", "Pow" },
                { "Arrondi", "Round" },
                { "Logarithme", "Log" },
                { "Exponentielle", "Exp" },
                { "Alea", "Random" },
                { "Modulo", "Mod" }
            };

            _motsClesAnglais = _motsClesFrancais.ToDictionary(x => x.Value, x => x.Key, StringComparer.OrdinalIgnoreCase);
        }
        #endregion

        public void ChangerLangue(bool estEnAnglais)
        {
            _estEnAnglais = estEnAnglais;
        }

        // Expressions anglaises de plusieurs mots, traitées avant le dictionnaire mot à mot
        private static readonly Tuple<string, string>[] _expressionsAnglaises =
        {
            Tuple.Create(@"^(\s*)Else\s*If\b", "$1SinonSi"),
            Tuple.Create(@"^(\s*)End\s*While\b", "$1FinTantQue"),
            Tuple.Create(@"^(\s*)While\b", "$1TantQue"),
            Tuple.Create(@"^(\s*)End\s*If\b", "$1FinSi"),
            Tuple.Create(@"^(\s*)End\s*For\b", "$1FinPour"),
            Tuple.Create(@"^(\s*)End\s*Function\b", "$1FinFonction"),
            Tuple.Create(@"^(\s*)End\s*Procedure\b", "$1FinProcedure"),
            Tuple.Create(@"^(\s*)End\s*Struct\b", "$1FinStructure"),
            Tuple.Create(@"^(\s*For\s+\w+\s+)from\b", "$1allant de"),
            Tuple.Create(@"^(\s*For\b.*\s)to(\s)", "$1à$2"),
            Tuple.Create(@"^(\s*For\b.*\s)step(\s)", "$1pas$2"),
            Tuple.Create(@"\bAND\b", "ET"),
            Tuple.Create(@"\bOR\b", "OU"),
            Tuple.Create(@"\bNOT\b", "NON"),
            Tuple.Create(@"\bTrue\b", "Vrai"),
            Tuple.Create(@"\bFalse\b", "Faux"),
        };

        public string TraduireVersFrancais(string codeAnglais)
        {
            var lignes = codeAnglais.Split('\n');
            for (int n = 0; n < lignes.Length; n++)
            {
                // Les textes entre guillemets ne sont jamais traduits : Print("Begin") affiche "Begin"
                var morceaux = Regex.Split(lignes[n], "(\"[^\"]*\")");
                for (int m = 0; m < morceaux.Length; m += 2)
                {
                    string code = morceaux[m];
                    foreach (var e in _expressionsAnglaises)
                    {
                        // Les motifs ancrés en début de ligne ne s'appliquent qu'au premier morceau
                        if (m > 0 && e.Item1.StartsWith("^")) continue;
                        code = Regex.Replace(code, e.Item1, e.Item2, RegexOptions.IgnoreCase);
                    }
                    foreach (var traduction in _motsClesAnglais)
                        code = Regex.Replace(code, $@"\b{Regex.Escape(traduction.Key)}\b", traduction.Value, RegexOptions.IgnoreCase);
                    morceaux[m] = code;
                }
                lignes[n] = string.Concat(morceaux);
            }
            return string.Join("\n", lignes);
        }

        public string TraduireVersAnglais(string codeFrancais)
        {
            foreach (var traduction in _motsClesFrancais)
            {
                codeFrancais = Regex.Replace(codeFrancais, $@"\b{Regex.Escape(traduction.Key)}\b", traduction.Value, RegexOptions.IgnoreCase);
            }
            return codeFrancais;
        }

        // Pré-scan : enregistre toutes les fonctions et procédures avant l'exécution du corps principal.
        // Indispensable quand les déclarations se trouvent après le bloc Debut...Fin.
        private void PreScannerFonctionsEtProcedures(string[] lignes)
        {
            for (int i = 0; i < lignes.Length; i++)
            {
                string l = lignes[i].Trim();

                if (l.StartsWith("Fonction ", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        int finIndex = TrouverFinFonction(lignes, i);
                        string signature = l.Substring(8).Trim();
                        var m = Regex.Match(signature, @"(\w+)\s*\((.*?)\)\s*:\s*(\w+)", RegexOptions.IgnoreCase);
                        if (!m.Success) continue;

                        string nom = m.Groups[1].Value;
                        string retourType = m.Groups[3].Value.Trim();
                        string[] paramParts = m.Groups[2].Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        string[] paramNames = new string[paramParts.Length];
                        string[] paramTypes = new string[paramParts.Length];
                        for (int k = 0; k < paramParts.Length; k++)
                        {
                            var pp = paramParts[k].Split(':');
                            paramNames[k] = pp[0].Trim();
                            paramTypes[k] = pp.Length > 1 ? pp[1].Trim().ToLower() : "entier";
                        }
                        string[] corps = lignes.Skip(i + 1).Take(finIndex - i - 1).ToArray();
                        fonctions[nom] = new Fonction(nom, retourType, paramNames, paramTypes, corps);
                        i = finIndex; // sauter le corps
                    }
                    catch { /* ignorer erreur de syntaxe au pré-scan */ }
                }
                else if (l.StartsWith("Procedure ", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        int finIndex = TrouverFinProcedure(lignes, i);
                        string signature = l.Substring(9).Trim();
                        var m = Regex.Match(signature, @"(\w+)\s*\((.*?)\)", RegexOptions.IgnoreCase);
                        if (!m.Success) continue;

                        string nom = m.Groups[1].Value;
                        string[] paramParts = m.Groups[2].Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        string[] paramNames = new string[paramParts.Length];
                        string[] paramTypes = new string[paramParts.Length];
                        for (int k = 0; k < paramParts.Length; k++)
                        {
                            var pp = paramParts[k].Split(':');
                            paramNames[k] = pp[0].Trim();
                            paramTypes[k] = pp.Length > 1 ? pp[1].Trim().ToLower() : "entier";
                        }
                        var corps = lignes.Skip(i + 1).Take(finIndex - i - 1).ToArray();
                        procedures[nom] = new Procedure(nom, paramNames, paramTypes, corps);
                        i = finIndex;
                    }
                    catch { }
                }
            }
        }

        public void Executer(string code)
        {
            ClearConsole();
            ClearError();
            variables.Clear();
            structures.Clear();
            fonctions.Clear();
            procedures.Clear();
            _pileContextes.Clear();
            _profondeurAppels = 0;
            _chronoCalcul.Restart();

            string codeATraiter = code;
            if (_estEnAnglais)
            {
                codeATraiter = TraduireVersFrancais(code);
            }

            string[] rawLines = codeATraiter.Split(new[] { '\r', '\n' }, StringSplitOptions.None);
            var lignesList = new List<string>();

            foreach (var raw in rawLines)
            {
                string l = raw.Trim();
                if (string.IsNullOrEmpty(l)) continue;
                l = RemoveTrailingSemicolonsOutsideStrings(l);
                if (string.IsNullOrEmpty(l)) continue;
                lignesList.Add(l);
            }

            string[] lignes = lignesList.ToArray();

            // Pré-scan : enregistrer toutes les fonctions et procédures avant d'exécuter le corps.
            PreScannerFonctionsEtProcedures(lignes);

            int index = 0;
            while (index < lignes.Length)
            {
                string ligne = lignes[index].Trim();
                if (string.IsNullOrWhiteSpace(ligne) || ligne.StartsWith("//"))
                {
                    index++;
                    continue;
                }

                try
                {
                    index = ExecuterLigne(ligne, lignes, index);
                }
                catch (OperationCanceledException)
                {
                    AjouterMessageErreur("Lecture annulée par l'utilisateur.");
                    break;
                }
                catch (RetourException)
                {
                    AjouterMessageErreur($"Erreur ligne {index + 1} : 'Retourne' n'est autorisé que dans une fonction.");
                    LigneEnErreur?.Invoke(index, "'Retourne' en dehors d'une fonction");
                    break;
                }
                catch (Exception ex)
                {
                    AjouterMessageErreur($"Erreur ligne {index + 1} : {ex.Message}{SuggererCorrection(ex.Message)}");
                    // Notifier l'UI pour surligner la ligne en erreur (index est 0-based)
                    LigneEnErreur?.Invoke(index, ex.Message);
                    break;
                }
            }
        }


        // NOUVELLE MÉTHODE POUR APPELER LES FONCTIONS
        // 🔥 CORRECTION : Évaluer les arguments dans le contexte GLOBAL, pas local
        private object AppelerFonction(string nomFonction, string[] arguments)
        {
            string nomReel = TrouverNomFonction(nomFonction);
            if (nomReel == null)
                throw new Exception($"Fonction '{nomFonction}' non trouvée");

            // Les arguments sont évalués dans le contexte de l'appelant
            object[] valeurs = arguments.Select(a => EvaluerExpressionAvecStructures(a)).ToArray();
            return AppelerFonctionAvecValeurs(nomReel, valeurs);
        }

        private object AppelerFonctionAvecValeurs(string nomFonction, object[] arguments)
        {
            var fonction = fonctions[nomFonction];

            if (arguments.Length != fonction.Parametres.Length)
                throw new Exception($"Nombre d'arguments incorrect pour {nomFonction}. Attendu: {fonction.Parametres.Length}, Reçu: {arguments.Length}");

            VerifierProfondeur(nomFonction);

            // 🔥 SAUVEGARDE DU CONTEXTE ACTUEL
            var contexteSauvegarde = new Dictionary<string, Variable>(variables);
            _pileContextes.Push(contexteSauvegarde);
            _profondeurAppels++;

            try
            {
                // 🔥 NOUVEAU CONTEXTE LOCAL pour la fonction
                variables = new Dictionary<string, Variable>();

                for (int i = 0; i < fonction.Parametres.Length; i++)
                {
                    object valeurParam = ConvertirType(arguments[i], fonction.ParamTypes[i]);

                    variables[fonction.Parametres[i]] = new Variable(
                        fonction.Parametres[i],
                        fonction.ParamTypes[i],
                        valeurParam
                    );
                }

                // Exécution du corps de la fonction...
                int indexCorps = 0;
                object resultat = null;
                bool aRetourne = false;

                while (indexCorps < fonction.Corps.Length)
                {
                    string ligne = fonction.Corps[indexCorps].Trim();

                    if (string.IsNullOrEmpty(ligne) || ligne.StartsWith("//"))
                    {
                        indexCorps++;
                        continue;
                    }

                    try
                    {
                        indexCorps = ExecuterLigne(ligne, fonction.Corps, indexCorps);
                    }
                    catch (RetourException retour)
                    {
                        resultat = retour.Valeur;
                        aRetourne = true;
                        break;
                    }
                }

                if (!aRetourne)
                    throw new Exception($"La fonction '{nomFonction}' s'est terminée sans 'Retourne'.");

                return ConvertirType(resultat, fonction.RetourType.ToLowerInvariant());
            }
            finally
            {
                _profondeurAppels--;
                if (_pileContextes.Count > 0)
                    variables = _pileContextes.Pop();
            }
        }

        // 🔥 NOUVELLE MÉTHODE : Évaluer une expression dans un contexte spécifique
        private object EvaluerExpressionDansContexte(string expression, Dictionary<string, Variable> contexte)
        {
            // Sauvegarder le contexte actuel
            var contexteActuel = new Dictionary<string, Variable>(variables);

            try
            {
                // Utiliser le contexte fourni
                variables = new Dictionary<string, Variable>(contexte);
                return EvaluerExpressionAvecStructures(expression);
            }
            finally
            {
                // Restaurer le contexte actuel
                variables = contexteActuel;
            }
        }

        // Tenter d'initialiser les tableaux différés après que certaines variables aient été définies
        private void InitialiserTableauxDifferesPourVariable(string varModifiee)
        {
            // 1D
            var keys1 = _deferredTableaux1D.Keys.ToList();
            foreach (var nom in keys1)
            {
                var tpl = _deferredTableaux1D[nom];
                try
                {
                    int taille = Convert.ToInt32(EvaluerExpressionAvecStructures(tpl.Item1));
                    if (taille <= 0) throw new Exception();
                    variables[nom] = new Variable(nom, tpl.Item2, null, taille);
                    _deferredTableaux1D.Remove(nom);
                }
                catch { /* attendre que d'autres lectures se produisent */ }
            }

            // 2D
            var keys2 = _deferredTableaux2D.Keys.ToList();
            foreach (var nom in keys2)
            {
                var tpl = _deferredTableaux2D[nom];
                try
                {
                    int t1 = Convert.ToInt32(EvaluerExpressionAvecStructures(tpl.Item1));
                    int t2 = Convert.ToInt32(EvaluerExpressionAvecStructures(tpl.Item2));
                    if (t1 <= 0 || t2 <= 0) throw new Exception();
                    variables[nom] = new Variable(nom, tpl.Item3, null, t1, t2);
                    _deferredTableaux2D.Remove(nom);
                }
                catch { }
            }

            // 3D
            var keys3 = _deferredTableaux3D.Keys.ToList();
            foreach (var nom in keys3)
            {
                var tpl = _deferredTableaux3D[nom];
                try
                {
                    int t1 = Convert.ToInt32(EvaluerExpressionAvecStructures(tpl.Item1));
                    int t2 = Convert.ToInt32(EvaluerExpressionAvecStructures(tpl.Item2));
                    int t3 = Convert.ToInt32(EvaluerExpressionAvecStructures(tpl.Item3));
                    if (t1 <= 0 || t2 <= 0 || t3 <= 0) throw new Exception();
                    variables[nom] = new Variable(nom, tpl.Item4, null, t1, t2, t3);
                    _deferredTableaux3D.Remove(nom);
                }
                catch { }
            }
        }

        private void AjouterMessageErreur(string message)
        {
            if (_estEnAnglais)
            {
                var traductionsErreurs = new Dictionary<string, string>
                {
                    { "Lecture annulée par l'utilisateur.", "Reading canceled by user." },
                    { "Variable '", "Variable '" },
                    { "' non déclarée.", "' not declared." },
                    { "Syntaxe invalide", "Invalid syntax" },
                    { "Erreur ligne", "Error line" },
                    { "Impossible de convertir", "Cannot convert" },
                    { "Structure '", "Struct '" },
                    { "' déjà déclarée.", "' already declared." },
                    { "FinStructure manquant.", "EndStruct missing." },
                    { "Champ '", "Field '" },
                    { "' non trouvé dans la structure.", "' not found in struct." }
                };

                foreach (var traduction in traductionsErreurs)
                {
                    message = message.Replace(traduction.Key, traduction.Value);
                }
            }
            AppendError(message + "\n");
        }

        #region Gestion des Structures
        private int TrouverFinStructure(string[] lignes, int start)
        {
            for (int i = start + 1; i < lignes.Length; i++)
            {
                if (lignes[i].Trim().Equals("FinStructure", StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            throw new Exception("FinStructure manquant.");
        }

        private int DeclarerStructure(string ligne, string[] lignes, int index)
        {
            var match = Regex.Match(ligne, @"Structure\s+(\w+)", RegexOptions.IgnoreCase);
            if (!match.Success)
                throw new Exception("Syntaxe Structure invalide. Utilisez: Structure NomStructure");

            string nomStructure = match.Groups[1].Value;

            if (structures.ContainsKey(nomStructure))
                throw new Exception($"Structure '{nomStructure}' déjà déclarée.");

            var structure = new Structure(nomStructure);
            int finIndex = TrouverFinStructure(lignes, index);

            for (int i = index + 1; i < finIndex; i++)
            {
                string ligneChamp = lignes[i].Trim();

                if (string.IsNullOrEmpty(ligneChamp) || ligneChamp.StartsWith("//"))
                    continue;

                var matchChamp = Regex.Match(ligneChamp, @"(\w+)\s*:\s*(\w+)");
                if (matchChamp.Success)
                {
                    string nomChamp = matchChamp.Groups[1].Value;
                    string typeChamp = matchChamp.Groups[2].Value.ToLower();

                    if (!EstTypeValide(typeChamp))
                        throw new Exception($"Type invalide '{typeChamp}' pour le champ '{nomChamp}'");

                    structure.AjouterChamp(nomChamp, typeChamp);
                }
                else
                {
                    throw new Exception($"Syntaxe de champ invalide: {ligneChamp}");
                }
            }

            structures[nomStructure] = structure;

            // 🔥 NOTIFIER LA CRÉATION DE LA STRUCTURE
            StructureDeclaree?.Invoke(nomStructure, structure.Champs);

            return finIndex + 1;
        }

        private bool EstTypeValide(string type)
        {
            var typesValides = new[] { "entier", "reel", "chaine", "booleen" };
            return typesValides.Contains(type) || structures.ContainsKey(type);
        }

        private Variable CreerInstanceStructure(string nomVariable, string nomStructure)
        {
            if (!structures.ContainsKey(nomStructure))
                throw new Exception($"Structure '{nomStructure}' non déclarée.");

            var variable = new Variable(nomVariable, nomStructure);
            var structure = structures[nomStructure];

            foreach (var champ in structure.Champs)
            {
                object valeurParDefaut = GetValeurParDefaut(champ.Value);
                variable.ChampsStructure[champ.Key] = valeurParDefaut;
            }

            return variable;
        }


        private object EvaluerExpressionAvecPoints(string expr)
        {
            expr = expr.Trim();
            double nombre;
            // 1. Vérifier si c'est un nombre
            if (double.TryParse(expr, NumberStyles.Any, CultureInfo.InvariantCulture, out nombre))
            {
                return nombre;
            }

            // 2. Vérifier si c'est une chaîne
            if (expr.StartsWith("\"") && expr.EndsWith("\""))
            {
                return expr.Substring(1, expr.Length - 2);
            }

            // 3. Vérifier si c'est un accès à un champ de structure (avec point)
            if (expr.Contains("."))
            {
                var parts = expr.Split('.');
                if (parts.Length == 2)
                {
                    string nomVariable = parts[0].Trim();
                    string nomChamp = parts[1].Trim();

                    if (!variables.ContainsKey(nomVariable))
                        throw new Exception($"Variable '{nomVariable}' non déclarée.");

                    if (!variables[nomVariable].EstStructure)
                        throw new Exception($"'{nomVariable}' n'est pas une structure.");

                    var valeur = variables[nomVariable].ObtenirValeurChamp(nomChamp);
                    if (valeur == null)
                        throw new Exception($"Champ '{nomChamp}' non trouvé dans la structure '{nomVariable}'");

                    return valeur;
                }
                throw new Exception($"Syntaxe d'accès à la structure invalide: {expr}");
            }

            // 4. Vérifier si c'est une variable simple
            if (variables.ContainsKey(expr))
            {
                return variables[expr].Valeur;
            }

            // 5. Essayer d'évaluer comme expression mathématique
            try
            {
                // Remplacer d'abord toutes les variables dans l'expression
                string exprAvecValeurs = RemplacerVariables(expr);
                exprAvecValeurs = TraiterFonctionsMathematiques(exprAvecValeurs);
                exprAvecValeurs = exprAvecValeurs.Replace(",", ".");

                var result = new DataTable().Compute(exprAvecValeurs, "");
                return Convert.ToDouble(result, CultureInfo.InvariantCulture);
            }
            catch
            {
                throw new Exception($"Variable ou expression invalide: {expr}");
            }
        }

        private string GetTypeStructure(string nomVariable)
        {
            return variables[nomVariable].Type;
        }
        #endregion

        private int TrouverFinFonction(string[] lignes, int start)
        {
            for (int i = start + 1; i < lignes.Length; i++)
                if (lignes[i].Trim().Equals("FinFonction", StringComparison.OrdinalIgnoreCase))
                    return i;
            throw new Exception("FinFonction manquant.");
        }

        private int TrouverFinProcedure(string[] lignes, int start)
        {
            for (int i = start + 1; i < lignes.Length; i++)
                if (lignes[i].Trim().Equals("FinProcedure", StringComparison.OrdinalIgnoreCase))
                    return i;
            throw new Exception("FinProcedure manquant.");
        }

        // Mots-clés structurels non exécutables (pas besoin de notifier en mode pas-à-pas)
        private static readonly System.Text.RegularExpressions.Regex _regexStructurel =
            new System.Text.RegularExpressions.Regex(
                @"^(Variables|Algorithme|Debut|Fin|FinSi|FinPour|FinTantQue|FinStructure|DebutFonction|FinFonction|DebutProcedure|FinProcedure|Sinon|Alors|Faire|Structure\s+\w+|Fonction\s+|Procedure\s+)\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        #region Cibles d'affectation et de lecture

        // Emplacement modifiable : une variable, une case de tableau ou un champ de structure
        private sealed class Cible
        {
            public Variable Variable;
            public List<int> Indices = new List<int>();
            public string Champ;
            public string Type;          // type de la valeur stockée à cet emplacement
            public string NomAffiche;    // ex. t[3] ou p.x, pour les messages
        }

        private static readonly Regex _regexCible = new Regex(
            @"^[\p{L}_][\p{L}\d_]*\s*(\[.*\]\s*)*(\.\s*[\p{L}_][\p{L}\d_]*)?$", RegexOptions.Compiled);

        private static readonly Regex _regexMotCleDebutLigne = new Regex(
            @"^(Pour|For|Si|If|Tant|TantQue|While|Ecrire|Lire|Print|Read|Jusqu\w*|Until)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Sépare "cible <- expression" ; accepte aussi la flèche ← et :=
        private bool DecouperAffectation(string ligne, out string gauche, out string droite)
        {
            gauche = droite = null;
            bool dansChaine = false;
            for (int i = 0; i < ligne.Length; i++)
            {
                char c = ligne[i];
                if (c == '"') dansChaine = !dansChaine;
                if (dansChaine) continue;

                int longueur = 0;
                if (c == '←') longueur = 1;
                else if (i + 1 < ligne.Length && ((c == '<' && ligne[i + 1] == '-') || (c == ':' && ligne[i + 1] == '='))) longueur = 2;
                if (longueur == 0) continue;

                gauche = ligne.Substring(0, i).Trim();
                droite = ligne.Substring(i + longueur).Trim();
                if (gauche.Length == 0 || _regexMotCleDebutLigne.IsMatch(gauche) || !_regexCible.IsMatch(gauche))
                    return false;
                if (droite.Length == 0)
                    throw new Exception($"Affectation incomplète : il manque une valeur après '<-' pour '{gauche}'.");
                return true;
            }
            return false;
        }

        private Cible ResoudreCible(string texte)
        {
            texte = texte.Trim();
            var mNom = Regex.Match(texte, @"^([\p{L}_][\p{L}\d_]*)\s*");
            if (!mNom.Success) throw new Exception($"Cible invalide : '{texte}'.");

            string nom = mNom.Groups[1].Value;
            var variable = TrouverVariable(nom);
            if (variable == null) throw new Exception($"Variable '{nom}' non déclarée.");

            var cible = new Cible { Variable = variable, Type = variable.Type, NomAffiche = variable.Nom };
            int pos = mNom.Length;

            // Indices : [i], [i, j], [i][j]...
            while (pos < texte.Length && texte[pos] == '[')
            {
                int fin = TrouverCrochetFermant(texte, pos);
                foreach (string partie in SplitTopLevel(texte.Substring(pos + 1, fin - pos - 1), ','))
                {
                    double d = EvaluateurExpression.EnNombre(EvaluerExpressionAvecStructures(partie.Trim()));
                    if (Math.Abs(d - Math.Round(d)) > 1e-9)
                        throw new Exception($"Indice de tableau non entier : {EvaluateurExpression.Formater(d)}.");
                    cible.Indices.Add((int)Math.Round(d));
                }
                pos = fin + 1;
                while (pos < texte.Length && char.IsWhiteSpace(texte[pos])) pos++;
            }
            if (cible.Indices.Count > 0)
            {
                EvaluateurExpression.LireCase(variable, cible.Indices);   // vérifie dimensions et bornes
                cible.NomAffiche += "[" + string.Join(", ", cible.Indices) + "]";
            }

            // Champ de structure : .champ
            if (pos < texte.Length && texte[pos] == '.')
            {
                if (cible.Indices.Count > 0)
                    throw new Exception("Les tableaux de structures ne sont pas pris en charge.");
                string champ = texte.Substring(pos + 1).Trim();
                if (!structures.TryGetValue(variable.Type, out var structure) &&
                    !structures.TryGetValue(structures.Keys.FirstOrDefault(k => string.Equals(k, variable.Type, StringComparison.OrdinalIgnoreCase)) ?? "", out structure))
                    throw new Exception($"'{variable.Nom}' n'est pas une structure.");
                if (!structure.Champs.ContainsKey(champ))
                    throw new Exception($"Champ '{champ}' inexistant dans la structure '{structure.Nom}'.");
                cible.Champ = champ;
                cible.Type = structure.Champs[champ].ToLowerInvariant();
                cible.NomAffiche += "." + champ;
            }
            else if (pos < texte.Length)
            {
                throw new Exception($"Cible invalide : '{texte}'.");
            }
            else if (cible.Indices.Count == 0 && (variable.TableauValeurs != null || variable.Tableau2DValeurs != null || variable.Tableau3DValeurs != null))
            {
                throw new Exception($"'{variable.Nom}' est un tableau : précisez un indice, par exemple {variable.Nom}[0].");
            }
            return cible;
        }

        // Demande une valeur jusqu'à ce qu'elle corresponde au type attendu (vide ou Annuler = arrêt)
        private void LireDansCible(Cible cible)
        {
            string invite = cible.NomAffiche;
            for (int essai = 1; ; essai++)
            {
                string saisie = DemanderValeur(invite);
                if (saisie == null || (saisie.Length == 0 && cible.Type != "chaine"))
                    throw new OperationCanceledException();

                if (EssayerConvertirSaisie(saisie, cible.Type, out object valeur, out string probleme))
                {
                    AffecterCible(cible, valeur);
                    AppendConsole(EvaluateurExpression.Formater(valeur, _estEnAnglais) + "\n");
                    return;
                }
                if (essai >= 5)
                    throw new Exception($"Saisie invalide pour {cible.NomAffiche} : {probleme}.");
                invite = $"{cible.NomAffiche} — « {saisie} » refusé : {probleme}. Réessayez";
            }
        }

        private static int TrouverCrochetFermant(string texte, int ouvrant)
        {
            int profondeur = 0;
            bool dansChaine = false;
            for (int i = ouvrant; i < texte.Length; i++)
            {
                char c = texte[i];
                if (c == '"') dansChaine = !dansChaine;
                if (dansChaine) continue;
                if (c == '[') profondeur++;
                else if (c == ']' && --profondeur == 0) return i;
            }
            throw new Exception($"Crochet ']' manquant dans '{texte}'.");
        }

        private void AffecterCible(Cible cible, object valeur)
        {
            object converti = ConvertirType(valeur, cible.Type);
            var v = cible.Variable;
            var ix = cible.Indices;

            if (cible.Champ != null)
                v.DefinirValeurChamp(cible.Champ, converti);
            else if (ix.Count == 3)
                v.SetValeurTableau3D(ix[0], ix[1], ix[2], converti);
            else if (ix.Count == 2)
                v.SetValeurTableau2D(ix[0], ix[1], converti);
            else if (ix.Count == 1)
                v.SetValeurTableau(ix[0], converti);
            else
            {
                v.Valeur = converti;
                // Une taille de tableau peut dépendre de cette variable (tableau déclaré avec N)
                InitialiserTableauxDifferesPourVariable(v.Nom);
            }
        }

        #endregion

        private int ExecuterLigne(string ligne, string[] lignes, int index)
        {
            if (string.IsNullOrWhiteSpace(ligne) || ligne.StartsWith("//"))
                return index + 1;

            // Notifier l'interface en mode pas-à-pas pour les instructions exécutables
            if (!_regexStructurel.IsMatch(ligne))
                NotifierEtape(index, ligne);

            // RETOUR : "Retourne expr", "Retourner(expr)", "Retour <- expr"
            var mRetour = Regex.Match(ligne, @"^(?:Retourner|Retourne|Retour|Renvoyer|Renvoie|Return)\b\s*(?:<-|←)?\s*(.*)$", RegexOptions.IgnoreCase);
            if (mRetour.Success)
            {
                string exprRetour = mRetour.Groups[1].Value.Trim();
                if (exprRetour.Length == 0)
                    throw new RetourException(null);   // fin anticipée d'une procédure
                throw new RetourException(EvaluerExpressionAvecStructures(exprRetour));
            }

            // AFFECTATION : x <- expr, t[i+1] <- expr, m[i, j] <- expr, p.champ <- expr
            if (DecouperAffectation(ligne, out string cibleAffectation, out string exprAffectation))
            {
                var cible = ResoudreCible(cibleAffectation);
                AffecterCible(cible, EvaluerExpressionAvecStructures(exprAffectation));
                return index + 1;
            }

            // ÉCRIRE : Ecrire("x = ", x) affiche "x = 5" ; Ecrire(a, b) affiche "5 3"
            var mEcrire = Regex.Match(ligne, @"^(?:Ecrire|Écrire)\s*\((.*)\)\s*$", RegexOptions.IgnoreCase);
            if (mEcrire.Success)
            {
                string contenu = mEcrire.Groups[1].Value;
                var sortie = new StringBuilder();

                // Pas d'espace ajouté à côté d'un texte entre guillemets ; un espace entre deux valeurs calculées
                bool precedentEstTexte = true;
                bool premier = true;
                foreach (string brut in string.IsNullOrWhiteSpace(contenu) ? new string[0] : SplitTopLevel(contenu, ','))
                {
                    string element = brut.Trim();
                    bool estTexte = element.StartsWith("\"") && element.EndsWith("\"");
                    if (!premier && !estTexte && !precedentEstTexte) sortie.Append(' ');
                    sortie.Append(EvaluateurExpression.Formater(EvaluerExpressionAvecStructures(element), _estEnAnglais));
                    precedentEstTexte = estTexte;
                    premier = false;
                }
                AppendConsole(sortie.Append('\n').ToString());
                return index + 1;
            }

            // LIRE : Lire(x), Lire(a, b), Lire(t[i+1]), Lire(p.nom)
            var mLire = Regex.Match(ligne, @"^Lire\s*\((.*)\)\s*$", RegexOptions.IgnoreCase);
            if (mLire.Success)
            {
                if (string.IsNullOrWhiteSpace(mLire.Groups[1].Value))
                    throw new Exception("Lire attend au moins une variable : Lire(x).");
                foreach (string brut in SplitTopLevel(mLire.Groups[1].Value, ','))
                    LireDansCible(ResoudreCible(brut.Trim()));
                return index + 1;
            }

            // DÉCLARATION TABLEAU 2D
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*tableau\s*\[\s*([^,\]]+)\s*,\s*([^\]]+)\s*\]\s*(?:de|d')\s*(\w+)$", RegexOptions.IgnoreCase))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*([^,\]]+)\s*,\s*([^\]]+)\s*\]\s*(?:de|d')\s*(\w+)$", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string nom = match.Groups[1].Value;
                    string taille1Expr = match.Groups[2].Value.Trim();
                    string taille2Expr = match.Groups[3].Value.Trim();
                    string type = match.Groups[4].Value;

                    if (variables.ContainsKey(nom))
                        throw new Exception($"Variable '{nom}' déjà déclarée.");

                    try
                    {
                        int taille1 = Convert.ToInt32(EvaluerExpressionAvecStructures(taille1Expr));
                        int taille2 = Convert.ToInt32(EvaluerExpressionAvecStructures(taille2Expr));

                        if (taille1 <= 0 || taille2 <= 0)
                            throw new Exception($"Tailles de tableau invalides pour '{nom}'. Doivent être > 0.");

                        variables[nom] = new Variable(nom, type.ToLower(), null, taille1, taille2);
                        VariableDeclaree?.Invoke(nom);
                        return index + 1;
                    }
                    catch
                    {
                        // Déclaration différée : les expressions de taille seront évaluées plus tard (ex: N lu dans Debut)
                        _deferredTableaux2D[nom] = Tuple.Create(taille1Expr, taille2Expr, type.ToLower());
                        // Marquer la variable comme déclarée (placeholder)
                        variables[nom] = new Variable(nom, type.ToLower());
                        VariableDeclaree?.Invoke(nom);
                        return index + 1;
                    }
                }
            }



            // DÉCLARATION TABLEAU 1D
            if (Regex.IsMatch(ligne, @"^\w+\s*:\s*tableau\s*\[\s*([^\]]+)\s*\]\s*(?:de|d')\s*(\w+)$", RegexOptions.IgnoreCase))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*:\s*tableau\s*\[\s*([^\]]+)\s*\]\s*(?:de|d')\s*(\w+)$", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string nom = match.Groups[1].Value;
                    string tailleExpr = match.Groups[2].Value.Trim();
                    string type = match.Groups[3].Value;

                    if (variables.ContainsKey(nom))
                        throw new Exception($"Variable '{nom}' déjà déclarée.");

                    try
                    {
                        int taille = Convert.ToInt32(EvaluerExpressionAvecStructures(tailleExpr));

                        if (taille <= 0)
                            throw new Exception($"Taille de tableau invalide pour '{nom}'. Doit être > 0.");

                        variables[nom] = new Variable(nom, type.ToLower(), null, taille);
                        VariableDeclaree?.Invoke(nom);
                        return index + 1;
                    }
                    catch
                    {
                        // Déclaration différée
                        _deferredTableaux1D[nom] = Tuple.Create(tailleExpr, type.ToLower());
                        variables[nom] = new Variable(nom, type.ToLower());
                        VariableDeclaree?.Invoke(nom);
                        return index + 1;
                    }
                }
            }


            // AFFECTATION TABLEAU 2D
            if (Regex.IsMatch(ligne, @"^\w+\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*<-\s*.+$"))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*<-\s*(.+)$");
                if (match.Success)
                {
                    string nomTableau = match.Groups[1].Value;
                    string index1Str = match.Groups[2].Value;
                    string index2Str = match.Groups[3].Value;
                    string expression = match.Groups[4].Value;

                    if (!variables.ContainsKey(nomTableau))
                        throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                    var variable = variables[nomTableau];
                    if (!variable.EstTableau2D)
                        throw new Exception($"'{nomTableau}' n'est pas un tableau 2D.");

                    // Évaluer les indices
                    int index1 = Convert.ToInt32(EvaluerExpressionAvecStructures(index1Str));
                    int index2 = Convert.ToInt32(EvaluerExpressionAvecStructures(index2Str));

                    // Évaluer la valeur
                    object valeur = EvaluerExpressionAvecStructures(expression);

                    // Convertir au type du tableau
                    valeur = ConvertirType(valeur, variable.Type);

                    variable.SetValeurTableau2D(index1, index2, valeur);

                    return index + 1;
                }
            }


            // AFFECTATION TABLEAU 3D
            if (Regex.IsMatch(ligne, @"^\w+\s*\[\s*(\w+)\s*,\s*(\w+)\s*,\s*(\w+)\s*\]\s*<-\s*.+$"))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*,\s*(\w+)\s*\]\s*<-\s*(.+)$");
                if (match.Success)
                {
                    string nomTableau = match.Groups[1].Value;
                    string index1Str = match.Groups[2].Value;
                    string index2Str = match.Groups[3].Value;
                    string index3Str = match.Groups[4].Value;
                    string expression = match.Groups[5].Value;

                    if (!variables.ContainsKey(nomTableau))
                        throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                    var variable = variables[nomTableau];
                    if (!variable.EstTableau3D)
                        throw new Exception($"'{nomTableau}' n'est pas un tableau 3D.");

                    int index1 = Convert.ToInt32(EvaluerExpressionAvecStructures(index1Str));
                    int index2 = Convert.ToInt32(EvaluerExpressionAvecStructures(index2Str));
                    int index3 = Convert.ToInt32(EvaluerExpressionAvecStructures(index3Str));

                    object valeur = EvaluerExpressionAvecStructures(expression);
                    valeur = ConvertirType(valeur, variable.Type);

                    variable.SetValeurTableau3D(index1, index2, index3, valeur);

                    return index + 1;
                }
            }



            // AFFECTATION TABLEAU 1D
            if (Regex.IsMatch(ligne, @"^\w+\s*\[\s*\w+\s*\]\s*<-\s*.+$"))
            {
                var match = Regex.Match(ligne, @"^(\w+)\s*\[\s*(\w+)\s*\]\s*<-\s*(.+)$");
                if (match.Success)
                {
                    string nomTableau = match.Groups[1].Value;
                    string indexStr = match.Groups[2].Value;
                    string expression = match.Groups[3].Value;

                    if (!variables.ContainsKey(nomTableau))
                        throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                    var variable = variables[nomTableau];
                    if (!variable.EstTableau)
                        throw new Exception($"'{nomTableau}' n'est pas un tableau.");

                    // Évaluer l'index
                    int indexTableau = Convert.ToInt32(EvaluerExpressionAvecStructures(indexStr));

                    // Évaluer la valeur
                    object valeur = EvaluerExpressionAvecStructures(expression);

                    // Convertir au type du tableau
                    valeur = ConvertirType(valeur, variable.Type);

                    variable.SetValeurTableau(indexTableau, valeur);

                    return index + 1;
                }
            }



            // LIRE TABLEAU
            if (ligne.StartsWith("Lire") && ligne.Contains("["))
            {
                int p1 = ligne.IndexOf('(');
                int p2 = ligne.LastIndexOf(')');
                string varName = ligne.Substring(p1 + 1, p2 - p1 - 1).Trim();

                // LIRE TABLEAU 3D
                var match3D = Regex.Match(varName, @"^\s*(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*,\s*(\w+)\s*\]\s*$");
                if (match3D.Success)
                {
                    string nomTableau = match3D.Groups[1].Value.Trim();
                    string index1Str = match3D.Groups[2].Value.Trim();
                    string index2Str = match3D.Groups[3].Value.Trim();
                    string index3Str = match3D.Groups[4].Value.Trim();

                    if (!variables.ContainsKey(nomTableau))
                        throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                    var variable = variables[nomTableau];
                    if (!variable.EstTableau3D)
                        throw new Exception($"'{nomTableau}' n'est pas un tableau 3D.");

                    int index1 = Convert.ToInt32(EvaluerExpressionAvecStructures(index1Str));
                    int index2 = Convert.ToInt32(EvaluerExpressionAvecStructures(index2Str));
                    int index3 = Convert.ToInt32(EvaluerExpressionAvecStructures(index3Str));

                    string inputValue = DemanderValeur(varName);
                    if (string.IsNullOrWhiteSpace(inputValue)) throw new OperationCanceledException();

                    object valeur = ConvertirType(inputValue, variable.Type);
                    variable.SetValeurTableau3D(index1, index2, index3, valeur);
                    AppendConsole($"Entrez la valeur de {varName} : {ConvertirValeurEnString(valeur)}\n");
                    return index + 1;
                }

                // LIRE TABLEAU 2D
                if (varName.Contains("[") && varName.Contains(","))
                {
                    var match2 = Regex.Match(varName, @"^\s*(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]\s*$");
                    if (match2.Success)
                    {
                        string nomTableau = match2.Groups[1].Value.Trim();
                        string index1Str = match2.Groups[2].Value.Trim();
                        string index2Str = match2.Groups[3].Value.Trim();

                        if (!variables.ContainsKey(nomTableau))
                            throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                        var variable = variables[nomTableau];
                        if (!variable.EstTableau2D)
                            throw new Exception($"'{nomTableau}' n'est pas un tableau 2D.");

                        int index1 = Convert.ToInt32(EvaluerExpressionAvecStructures(index1Str));
                        int index2 = Convert.ToInt32(EvaluerExpressionAvecStructures(index2Str));

                        string inputValue = DemanderValeur(varName);
                        if (string.IsNullOrWhiteSpace(inputValue)) throw new OperationCanceledException();

                        object valeur = ConvertirType(inputValue, variable.Type);
                        variable.SetValeurTableau2D(index1, index2, valeur);
                        // Echo : afficher le prompt et la valeur sur la même ligne
                        AppendConsole($"Entrez la valeur de {varName} : {ConvertirValeurEnString(valeur)}\n");
                        return index + 1;
                    }
                }

                // LIRE TABLEAU 1D
                var match1 = Regex.Match(varName, @"^(\w+)\s*\[\s*(\w+)\s*\]$");
                if (match1.Success)
                {
                    string nomTableau = match1.Groups[1].Value;
                    string indexStr = match1.Groups[2].Value;

                    if (!variables.ContainsKey(nomTableau))
                        throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                    var variable = variables[nomTableau];
                    if (!variable.EstTableau)
                        throw new Exception($"'{nomTableau}' n'est pas un tableau.");

                    // Évaluer l'index
                    int indexTableau = Convert.ToInt32(EvaluerExpressionAvecStructures(indexStr));

                    string inputValue = DemanderValeur(varName);
                    if (string.IsNullOrWhiteSpace(inputValue)) throw new OperationCanceledException();

                    object valeur = ConvertirType(inputValue, variable.Type);
                    variable.SetValeurTableau(indexTableau, valeur);
                    // Echo : afficher le prompt et la valeur sur la même ligne
                    AppendConsole($"Entrez la valeur de {varName} : {ConvertirValeurEnString(valeur)}\n");
                    return index + 1;
                }
            }



            // STRUCTURE
            if (ligne.StartsWith("Structure ", StringComparison.OrdinalIgnoreCase))
            {
                return DeclarerStructure(ligne, lignes, index);
            }

            // DÉCLARATION VARIABLE — supporte "nom : type" ET "n1, n2, n3 : type"
            if (Regex.IsMatch(ligne, @"^[\w]+[\w\s,]*\s*:\s*\w+$"))
            {
                int colonPos = ligne.LastIndexOf(':');
                string nomsStr = ligne.Substring(0, colonPos).Trim();
                string type    = ligne.Substring(colonPos + 1).Trim();

                string[] noms = nomsStr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string nomRaw in noms)
                {
                    string nom = nomRaw.Trim();
                    if (string.IsNullOrWhiteSpace(nom)) continue;
                    if (variables.ContainsKey(nom)) continue;   // déjà déclarée : on passe

                    if (structures.ContainsKey(type))
                        variables[nom] = CreerInstanceStructure(nom, type);
                    else
                        variables[nom] = new Variable(nom, type.ToLower(), GetValeurParDefaut(type));

                    VariableDeclaree?.Invoke(nom);
                }
                return index + 1;
            }





            // FONCTION
            if (ligne.StartsWith("Fonction ", StringComparison.OrdinalIgnoreCase))
            {
                int finIndex = TrouverFinFonction(lignes, index);
                string signature = ligne.Substring(8).Trim();
                var match = Regex.Match(signature, @"(\w+)\s*\((.*?)\)\s*:\s*(\w+)", RegexOptions.IgnoreCase);
                if (!match.Success) throw new Exception("Syntaxe de fonction invalide.");

                string nom = match.Groups[1].Value;
                string retourType = match.Groups[3].Value.Trim();

                string rawParams = match.Groups[2].Value.Trim();
                string[] paramParts = rawParams.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                string[] paramNames = new string[paramParts.Length];
                string[] paramTypes = new string[paramParts.Length];

                for (int i = 0; i < paramParts.Length; i++)
                {
                    var pp = paramParts[i].Split(':');
                    paramNames[i] = pp[0].Trim();
                    paramTypes[i] = pp.Length > 1 ? pp[1].Trim().ToLower() : "entier";
                }

                string[] corps = lignes.Skip(index + 1).Take(finIndex - index - 1).ToArray();
                fonctions[nom] = new Fonction(nom, retourType, paramNames, paramTypes, corps);
                return finIndex + 1;
            }

            // PROCÉDURE
            if (ligne.StartsWith("Procedure ", StringComparison.OrdinalIgnoreCase))
            {
                int finIndex = TrouverFinProcedure(lignes, index);
                string signature = ligne.Substring(9).Trim();

                var match = Regex.Match(signature, @"(\w+)\s*\((.*?)\)", RegexOptions.IgnoreCase);
                if (!match.Success) throw new Exception("Syntaxe de procédure invalide.");

                string nom = match.Groups[1].Value;

                string[] paramParts = match.Groups[2].Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                string[] paramNames = new string[paramParts.Length];
                string[] paramTypes = new string[paramParts.Length];

                for (int i = 0; i < paramParts.Length; i++)
                {
                    var pp = paramParts[i].Split(':');
                    paramNames[i] = pp[0].Trim();
                    paramTypes[i] = pp.Length > 1 ? pp[1].Trim().ToLower() : "entier";
                }

                var corps = lignes.Skip(index + 1).Take(finIndex - index - 1).ToArray();
                procedures[nom] = new Procedure(nom, paramNames, paramTypes, corps);
                return finIndex + 1;
            }

            // AFFECTATION STRUCTURE (champ de structure à gauche)
            if (ligne.Contains(".") && ligne.Contains("<-"))
            {
                var parties = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                string gauche = parties[0].Trim();
                string droite = parties[1].Trim();

                var parts = gauche.Split('.');
                if (parts.Length == 2)
                {
                    string nomVariable = parts[0].Trim();
                    string nomChamp = parts[1].Trim();

                    if (!variables.ContainsKey(nomVariable))
                        throw new Exception($"Variable '{nomVariable}' non déclarée.");

                    if (!variables[nomVariable].EstStructure)
                        throw new Exception($"'{nomVariable}' n'est pas une structure.");

                    var structureType = GetTypeStructure(nomVariable);
                    if (!structures[structureType].Champs.ContainsKey(nomChamp))
                        throw new Exception($"Champ '{nomChamp}' non trouvé dans la structure '{nomVariable}'");

                    string typeChamp = structures[structureType].Champs[nomChamp];

                    // Évaluer l'expression de droite
                    object valeur = EvaluerExpressionAvecStructures(droite);

                    // Convertir au type final
                    valeur = ConvertirType(valeur, typeChamp);

                    variables[nomVariable].DefinirValeurChamp(nomChamp, valeur);
                    return index + 1;
                }
                throw new Exception($"Syntaxe d'affectation de structure invalide: {ligne}");
            }

            // SI
            if (Regex.IsMatch(ligne, @"^\s*Si\b", RegexOptions.IgnoreCase))
            {
                var match = Regex.Match(ligne, @"^\s*Si\s+(.+?)\s+Alors\s*$", RegexOptions.IgnoreCase);
                if (!match.Success)
                    throw new Exception("Syntaxe invalide pour Si. Utilisez : Si condition Alors");

                int finSiIndex = TrouverFinSi(lignes, index);

                // Branches du même niveau : Si, puis SinonSi..., puis Sinon
                var branches = new List<Tuple<int, string>> { Tuple.Create(index, match.Groups[1].Value) };
                int profondeur = 0;
                for (int k = index + 1; k < finSiIndex; k++)
                {
                    string l = lignes[k].Trim();
                    if (EstDebutSi(l)) { profondeur++; continue; }
                    if (EstFinSi(l)) { profondeur--; continue; }
                    if (profondeur != 0) continue;

                    var mSinonSi = Regex.Match(l, @"^Sinon\s*Si\s+(.+?)\s+Alors\s*$", RegexOptions.IgnoreCase);
                    if (mSinonSi.Success)
                        branches.Add(Tuple.Create(k, mSinonSi.Groups[1].Value));
                    else if (Regex.IsMatch(l, @"^Sinon\s*$", RegexOptions.IgnoreCase))
                        branches.Add(Tuple.Create(k, (string)null));
                }

                for (int b = 0; b < branches.Count; b++)
                {
                    string condition = branches[b].Item2;
                    if (condition != null && !EvaluerCondition(condition)) continue;

                    int finBranche = b + 1 < branches.Count ? branches[b + 1].Item1 : finSiIndex;
                    int i = branches[b].Item1 + 1;
                    while (i < finBranche)
                        i = ExecuterLigne(lignes[i].Trim(), lignes, i);
                    break;
                }

                return finSiIndex + 1;
            }

            // POUR
            if (Regex.IsMatch(ligne, "^\\s*Pour\\b", RegexOptions.IgnoreCase))
            {
                // Syntaxes acceptées :
                //   Pour i allant de 1 à N [pas 2] Faire
                //   Pour i <- 1 à N [pas -1] Faire      Pour i de 1 à N Faire
                var match = Regex.Match(ligne,
                    @"^\s*Pour\s+([\p{L}_][\p{L}\d_]*)\s*(?:allant\s+de|de|<-|←|=)\s*(.+?)\s+(?:à|a|jusqu'à|jusqu’à)\s+(.+?)(?:\s+pas\s+(?:de\s+)?(.+?))?\s+Faire\s*$",
                    RegexOptions.IgnoreCase);
                if (!match.Success)
                    throw new Exception("Syntaxe Pour invalide. Exemple : Pour i allant de 1 à 10 Faire   (ou : ... à 0 pas -1 Faire)");

                string varNom = match.Groups[1].Value;
                var compteur = TrouverVariable(varNom);
                if (compteur == null)
                    throw new Exception($"La variable '{varNom}' doit être déclarée avant le Pour.");

                double debut = EvaluateurExpression.EnNombre(EvaluerExpressionAvecStructures(match.Groups[2].Value));
                double fin = EvaluateurExpression.EnNombre(EvaluerExpressionAvecStructures(match.Groups[3].Value));
                // Sans « pas », on compte vers le bas si début > fin (Pour i allant de N-1 à 0)
                double pas = match.Groups[4].Success
                    ? EvaluateurExpression.EnNombre(EvaluerExpressionAvecStructures(match.Groups[4].Value))
                    : (debut <= fin ? 1 : -1);
                if (pas == 0)
                    throw new Exception("Le pas d'une boucle Pour ne peut pas valoir 0.");

                int finPourIndex = TrouverFinPour(lignes, index);
                for (double val = debut; pas > 0 ? val <= fin + 1e-9 : val >= fin - 1e-9; val += pas)
                {
                    compteur.Valeur = ConvertirType(val, compteur.Type);
                    int i = index + 1;
                    while (i < finPourIndex)
                    {
                        i = ExecuterLigne(lignes[i].Trim(), lignes, i);
                    }
                }
                return finPourIndex + 1;
            }

            // TANT QUE
            if (Regex.IsMatch(ligne, @"^\s*Tant\s*que\b", RegexOptions.IgnoreCase))
            {
                var match = Regex.Match(ligne, @"^\s*Tant\s*que\s+(.+?)\s+Faire\s*$", RegexOptions.IgnoreCase);
                if (!match.Success) throw new Exception("Syntaxe TantQue invalide. Exemple : Tant que x < 5 Faire");

                string condition = match.Groups[1].Value;
                int finTantqueIndex = TrouverFinTantQue(lignes, index);

                int tours = 0;
                while (EvaluerCondition(condition))
                {
                    VerifierIterations(ref tours, "TantQue");
                    int i = index + 1;
                    while (i < finTantqueIndex)
                    {
                        i = ExecuterLigne(lignes[i].Trim(), lignes, i);
                    }
                }

                return finTantqueIndex + 1;
            }

            // RÉPÉTER
            if (Regex.IsMatch(ligne, @"^R[ée]p[ée]ter\s*$", RegexOptions.IgnoreCase))
            {
                int ligneJusqua = TrouverJusqua(lignes, index);

                // "Jusqua x > 5", "Jusqu'à x > 5", "Jusqu'a (x > 5)"
                string condition = Regex.Replace(lignes[ligneJusqua].Trim(), @"^Jusqu(?:'|’)?\s*(?:à|a)?\s*", "", RegexOptions.IgnoreCase).Trim();
                if (condition.Length == 0)
                    throw new Exception("Condition manquante après 'Jusqua'.");

                bool conditionVraie = false;
                int tours = 0;
                while (!conditionVraie)
                {
                    VerifierIterations(ref tours, "Repeter");
                    int i = index + 1;
                    while (i < ligneJusqua)
                    {
                        i = ExecuterLigne(lignes[i].Trim(), lignes, i);
                    }

                    conditionVraie = EvaluerCondition(condition);
                }

                return ligneJusqua + 1;
            }

            // 🔥 CORRECTION : AFFECTATION NORMALE (peut contenir des références à des structures dans l'expression de droite)
            if (ligne.Contains("<-"))
            {
                string[] parts = ligne.Split(new string[] { "<-" }, StringSplitOptions.None);
                if (parts.Length < 2) throw new Exception("Affectation invalide.");
                string gauche = parts[0].Trim();
                string droite = parts[1].Trim();

                // AFFECTATION AVEC APPEL DE FONCTION : variable <- Fonction(args)
                var matchFuncCall = Regex.Match(droite, @"^(\w+)\s*\((.*?)\)$");
                if (matchFuncCall.Success)
                {
                    string fname = matchFuncCall.Groups[1].Value;
                    string[] fargs = matchFuncCall.Groups[2].Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                                           .Select(a => a.Trim())
                                                                           .ToArray();

                    if (fonctions.ContainsKey(fname))
                    {
                        // UTILISER LA NOUVELLE MÉTHODE AppelerFonction
                        object funcResult = AppelerFonction(fname, fargs);

                        if (!variables.ContainsKey(gauche))
                            throw new Exception($"Variable '{gauche}' non déclarée.");

                        variables[gauche].Valeur = ConvertirType(funcResult, variables[gauche].Type);
                        return index + 1;
                    }
                }
                // CORRECTION : Vérifier si la variable de gauche existe
                if (!variables.ContainsKey(gauche))
                    throw new Exception($"Variable '{gauche}' non déclarée.");

                // CORRECTION : Utiliser EvaluerExpressionAvecStructures pour l'expression de droite
                object computed = EvaluerExpressionAvecStructures(droite);
                variables[gauche].Valeur = ConvertirType(computed, variables[gauche].Type);

                // Tenter d'initialiser les tableaux différés en cas de modification d'une variable utilisée comme taille
                InitialiserTableauxDifferesPourVariable(gauche);

                return index + 1;
            }

            // ÉCRIRE
            if (ligne.StartsWith("Ecrire"))
            {
                int p1 = ligne.IndexOf('(');
                int p2 = ligne.LastIndexOf(')');
                string contenu = ligne.Substring(p1 + 1, p2 - p1 - 1);

                string[] elements = SplitTopLevel(contenu, ',');

                for (int i = 0; i < elements.Length; i++)
                {
                    string texte = elements[i].Trim();

                    // Vérifier si c'est un accès à un tableau
                    var matchTableau1 = Regex.Match(texte, @"^(\w+)\s*\[\s*(\d+)\s*\]$");
                    var matchTableau2 = Regex.Match(texte, @"^(\w+)\s*\[\s*(\d+)\s*,\s*(\d+)\s*\]$");
                    var matchTableau3 = Regex.Match(texte, @"^(\w+)\s*\[\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\]$");

                    if (matchTableau3.Success)
                    {
                        string nomTableau = matchTableau3.Groups[1].Value;
                        int i1 = int.Parse(matchTableau3.Groups[2].Value);
                        int i2 = int.Parse(matchTableau3.Groups[3].Value);
                        int i3 = int.Parse(matchTableau3.Groups[4].Value);

                        if (variables.ContainsKey(nomTableau) && variables[nomTableau].EstTableau3D)
                        {
                            object valeur = variables[nomTableau].GetValeurTableau3D(i1, i2, i3);
                            texte = valeur?.ToString() ?? "";
                        }
                    }
                    else if (matchTableau2.Success)
                    {
                        string nomTableau = matchTableau2.Groups[1].Value;
                        int idex = int.Parse(matchTableau2.Groups[2].Value);
                        int idex2 = int.Parse(matchTableau2.Groups[3].Value);

                        if (variables.ContainsKey(nomTableau) && variables[nomTableau].EstTableau2D)
                        {
                            object valeur = variables[nomTableau].GetValeurTableau2D(idex, idex2);
                            texte = valeur?.ToString() ?? "";
                        }
                    }
                    else if (matchTableau1.Success)
                    {
                        string nomTableau = matchTableau1.Groups[1].Value;
                        int idex = int.Parse(matchTableau1.Groups[2].Value);

                        if (variables.ContainsKey(nomTableau) && variables[nomTableau].EstTableau)
                        {
                            object valeur = variables[nomTableau].GetValeurTableau(idex);
                            texte = valeur?.ToString() ?? "";
                        }
                    }
                    else
                    {
                        // Évaluer normalement
                        object valeur = EvaluerExpressionAvecStructures(texte);
                        texte = valeur?.ToString() ?? "";
                    }

                    AppendConsole(texte);
                    if (i < elements.Length - 1)
                        AppendConsole(" ");
                }
                AppendConsole("\n");
                return index + 1;
            }

            // LIRE
            if (ligne.StartsWith("Lire"))
            {
                int p1 = ligne.IndexOf('(');
                int p2 = ligne.LastIndexOf(')');
                string varName = ligne.Substring(p1 + 1, p2 - p1 - 1).Trim();

                // LIRE TABLEAU
                if (varName.Contains("[") && varName.Contains("]"))
                {
                    var match = Regex.Match(varName, @"^(\w+)\s*\[\s*(\d+)\s*\]$");
                    if (match.Success)
                    {
                        string nomTableau = match.Groups[1].Value;
                        int idex = int.Parse(match.Groups[2].Value);

                        if (!variables.ContainsKey(nomTableau))
                            throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                        var variable = variables[nomTableau];
                        if (!variable.EstTableau)
                            throw new Exception($"'{nomTableau}' n'est pas un tableau.");

                        string inputValue = DemanderValeur(varName);
                        if (string.IsNullOrWhiteSpace(inputValue)) throw new OperationCanceledException();

                        object valeur = ConvertirType(inputValue, variable.Type);
                        variable.SetValeurTableau(idex, valeur);
                        return index + 1;
                    }
                }

                // LIRE STRUCTURE
                if (varName.Contains("."))
                {
                    var parts = varName.Split('.');
                    if (parts.Length == 2)
                    {
                        string nomVariable = parts[0].Trim();
                        string nomChamp = parts[1].Trim();

                        if (!variables.ContainsKey(nomVariable))
                            throw new Exception($"Variable '{nomVariable}' non déclarée.");

                        if (!variables[nomVariable].EstStructure)
                            throw new Exception($"'{nomVariable}' n'est pas une structure.");

                        var structureType = GetTypeStructure(nomVariable);
                        if (!structures[structureType].Champs.ContainsKey(nomChamp))
                            throw new Exception($"Champ '{nomChamp}' non trouvé dans la structure.");

                        string inputValue = DemanderValeur(varName);
                        if (string.IsNullOrWhiteSpace(inputValue)) throw new OperationCanceledException();
                        string typeChamp = structures[structureType].Champs[nomChamp];
                        object valeur = ConvertirType(inputValue, typeChamp);

                        variables[nomVariable].DefinirValeurChamp(nomChamp, valeur);
                        // Echo : afficher le prompt et la valeur sur la même ligne
                        AppendConsole($"Entrez la valeur de {varName} : {ConvertirValeurEnString(valeur)}\n");
                        return index + 1;
                    }
                }
                else
                {
                    // LIRE VARIABLE NORMALE
                    string inputValue = DemanderValeur(varName);
                    if (string.IsNullOrWhiteSpace(inputValue)) throw new OperationCanceledException();
                    if (!variables.ContainsKey(varName)) throw new Exception($"Variable '{varName}' non déclarée.");
                    var converted = ConvertirType(inputValue, variables[varName].Type);
                    variables[varName].Valeur = converted;

                    // Après la lecture d'une variable, tenter d'initialiser les tableaux différés qui dépendent de cette variable
                    InitialiserTableauxDifferesPourVariable(varName);

                    // Echo de la valeur entrée
                    AppendConsole(ConvertirValeurEnString(variables[varName].Valeur) + "\n");
                    return index + 1;
                }
            }

            // APPEL FONCTION/PROCÉDURE
            // APPEL FONCTION/PROCÉDURE
            var matchCall = Regex.Match(ligne, @"^(\w+)\s*\((.*?)\)$");
            if (matchCall.Success)
            {
                string nom = matchCall.Groups[1].Value;
                string contenuArgs = matchCall.Groups[2].Value;
                string[] args = string.IsNullOrWhiteSpace(contenuArgs)
                    ? new string[0]
                    : SplitTopLevel(contenuArgs, ',').Select(a => a.Trim()).ToArray();

                if (!fonctions.ContainsKey(nom) && TrouverNomFonction(nom) != null) nom = TrouverNomFonction(nom);
                if (!procedures.ContainsKey(nom))
                    nom = procedures.Keys.FirstOrDefault(k => string.Equals(k, nom, StringComparison.OrdinalIgnoreCase)) ?? nom;

                // 🔥 APPEL DE FONCTION
                if (fonctions.ContainsKey(nom))
                {
                    object resultat = AppelerFonction(nom, args);

                    // Si l'appel est dans une affectation : variable <- Fonction()
                    if (ligne.Contains("<-"))
                    {
                        string[] parts = ligne.Split(new[] { "<-" }, 2, StringSplitOptions.None);
                        string variableCible = parts[0].Trim();

                        if (!variables.ContainsKey(variableCible))
                            throw new Exception($"Variable '{variableCible}' non déclarée");

                        variables[variableCible].Valeur = ConvertirType(resultat, variables[variableCible].Type);
                    }

                    return index + 1;
                }

                // 🔥 APPEL DE PROCÉDURE (gestion existante)
                if (procedures.ContainsKey(nom))
                {
                    var p = procedures[nom];
                    if (args.Length != p.Parametres.Length)
                        throw new Exception($"Nombre de paramètres incorrect pour la procédure '{nom}'.");

                    // Sauvegarder le contexte appelant
                    var oldVars = new Dictionary<string, Variable>(variables);

                    // Déterminer si chaque argument est une simple variable (nom) afin
                    // de permettre le passage par référence implicite pour les procédures.
                    string[] argVarNames = new string[args.Length];
                    for (int i = 0; i < args.Length; i++)
                    {
                        var a = args[i];
                        // considérer comme variable par référence si c'est un identifiant simple
                        if (Regex.IsMatch(a, "^[A-Za-z_]\\w*$") && oldVars.ContainsKey(a))
                            argVarNames[i] = a;
                        else
                            argVarNames[i] = null;
                    }

                    // Initialiser un nouveau contexte local pour la procédure
                    var localVars = new Dictionary<string, Variable>();
                    for (int i = 0; i < args.Length; i++)
                    {
                        string typeParam = p.ParamTypes[i];
                        object val = EvaluerExpressionAvecStructures(args[i]);
                        val = ConvertirType(val, typeParam);
                        localVars[p.Parametres[i]] = new Variable(p.Parametres[i], typeParam, val);
                    }

                    VerifierProfondeur(nom);

                    // Remplacer le contexte courant par le contexte local
                    variables = localVars;
                    _profondeurAppels++;
                    try
                    {
                        int idx = 0;
                        while (idx < p.Corps.Length)
                        {
                            idx = ExecuterLigne(p.Corps[idx].Trim(), p.Corps, idx);
                        }
                    }
                    catch (RetourException)
                    {
                        // "Retourne" sans valeur : sortie anticipée de la procédure
                    }
                    catch
                    {
                        variables = oldVars;
                        throw;
                    }
                    finally
                    {
                        _profondeurAppels--;
                    }

                    // Après exécution, copier les paramètres passés par nom (référence) dans le contexte appelant
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(argVarNames[i]))
                        {
                            string callerVarName = argVarNames[i];
                            string localParamName = p.Parametres[i];
                            if (variables.ContainsKey(localParamName))
                            {
                                var newVal = variables[localParamName].Valeur;
                                if (oldVars.ContainsKey(callerVarName))
                                {
                                    oldVars[callerVarName].Valeur = ConvertirType(newVal, oldVars[callerVarName].Type);
                                }
                            }
                        }
                    }

                    // Restaurer le contexte appelant (avec éventuelles modifications copiées)
                    variables = oldVars;
                    return index + 1;
                }

                throw new Exception($"Fonction ou procédure '{nom}' non définie");
            }

            // Lignes de structure sans effet à l'exécution (Debut, Fin, FinSi, Variables...)
            if (_regexStructurel.IsMatch(ligne) || Regex.IsMatch(ligne, @"^(Jusqu|Constantes?\b|Const\b)", RegexOptions.IgnoreCase))
                return index + 1;

            // Toute autre ligne est une faute : mieux vaut la signaler que l'ignorer en silence
            throw new Exception($"Instruction non reconnue : « {ligne} ». Vérifiez l'orthographe (Ecrire, Lire, Si ... Alors, Pour ... Faire) et l'affectation avec <-.");
        }


        //  CORRECTION COMPLÈTE : Évalue les expressions avec support des structures
        // Évaluation d'expression avec support des structures ET concaténation de chaînes
        private object EvaluerExpressionAvecStructures(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return null;
            return _evaluateur.Evaluer(expression);
        }

        // Ancien évaluateur (remplacements de texte + DataTable.Compute), conservé pour référence
        private object EvaluerExpressionHeritee(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return null;

            expression = expression.Trim();


            // ACCÈS TABLEAU 2D : variable[indice1, indice2]
            var matchTableau2D = Regex.Match(expression, @"^(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]$");
            if (matchTableau2D.Success)
            {
                string nomTableau = matchTableau2D.Groups[1].Value;
                string index1Str = matchTableau2D.Groups[2].Value;
                string index2Str = matchTableau2D.Groups[3].Value;

                if (!variables.ContainsKey(nomTableau))
                    throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                var variable = variables[nomTableau];
                if (!variable.EstTableau2D)
                    throw new Exception($"'{nomTableau}' n'est pas un tableau 2D.");

                // Évaluer les indices
                int index1 = Convert.ToInt32(EvaluerExpressionAvecStructures(index1Str));
                int index2 = Convert.ToInt32(EvaluerExpressionAvecStructures(index2Str));

                object valeur = variable.GetValeurTableau2D(index1, index2);
                return valeur ?? 0;
            }



            // 1) Si c'est une chaîne littérale
            if (expression.StartsWith("\"") && expression.EndsWith("\""))
                return expression.Substring(1, expression.Length - 2);

            // 2) Si c'est un nombre
            double nombre;
            if (double.TryParse(expression, NumberStyles.Any, CultureInfo.InvariantCulture, out nombre))
                return nombre;

            // 3) ACCÈS TABLEAU 1D: variable[indice]
            var matchTableau = Regex.Match(expression, @"^(\w+)\s*\[\s*(\w+)\s*\]");
            if (matchTableau.Success)
            {
                string nomTableau = matchTableau.Groups[1].Value;
                string indexStr = matchTableau.Groups[2].Value;

                if (!variables.ContainsKey(nomTableau))
                    throw new Exception($"Tableau '{nomTableau}' non déclaré.");

                var variable = variables[nomTableau];
                if (!variable.EstTableau)
                    throw new Exception($"'{nomTableau}' n'est pas un tableau.");

                // Évaluer l'index (peut être une variable ou une expression)
                int index = Convert.ToInt32(EvaluerExpressionAvecStructures(indexStr));

                object valeur = variable.GetValeurTableau(index);
                if (valeur == null)
                    return 0; // Valeur par défaut si non initialisé

                return valeur;
            }



            // 4) Si c'est une variable simple
            if (variables.ContainsKey(expression) && !expression.Contains(".") && !expression.Contains("["))
                return variables[expression].Valeur;

            // 4b) Appel de fonction utilisateur seul : factorielle(n)
            {
                var mFuncAlone = Regex.Match(expression, @"^(\w+)\s*\((.*)?\)$", RegexOptions.Singleline);
                if (mFuncAlone.Success && fonctions.ContainsKey(mFuncAlone.Groups[1].Value))
                {
                    string fname = mFuncAlone.Groups[1].Value;
                    string argsContent = mFuncAlone.Groups[2].Value.Trim();
                    string[] fargs = string.IsNullOrEmpty(argsContent)
                        ? new string[0]
                        : SplitTopLevel(argsContent, ',').Select(a => a.Trim()).ToArray();
                    return AppelerFonction(fname, fargs);
                }
            }

            // 5) Essayer d'évaluer comme expression mathématique
            try
            {
                // 🔥 CORRECTION : Remplacer d'abord TOUTES les références aux tableaux
                string exprAvecTableaux = RemplacerReferencesTableaux(expression);

                // Ensuite remplacer les appels de fonctions utilisateur dans l'expression
                string exprSansFonc = RemplacerAppelsFonctionsUtilisateur(exprAvecTableaux);

                // Ensuite remplacer les variables simples
                string exprAvecValeurs = RemplacerVariablesSimples(exprSansFonc);

                exprAvecValeurs = TraiterFonctionsMathematiques(exprAvecValeurs);
                exprAvecValeurs = exprAvecValeurs.Replace(",", ".");

                var result = new DataTable().Compute(exprAvecValeurs, "");

                if (result is bool)
                    return (bool)result ? 1.0 : 0.0;

                return Convert.ToDouble(result, CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erreur dans l'expression '{expression}': {ex.Message}");
            }
        }

        // Remplace les appels de fonctions utilisateur dans une expression arithmétique
        // Ex: "x * factorielle(x - 1)" → "3 * 2"
        private string RemplacerAppelsFonctionsUtilisateur(string expression)
        {
            foreach (var f in fonctions)
            {
                string nom = f.Key;
                string pattern = @"\b" + Regex.Escape(nom) + @"\s*\(";
                var m = Regex.Match(expression, pattern, RegexOptions.IgnoreCase);
                while (m.Success)
                {
                    int start = m.Index;
                    int parenStart = expression.IndexOf('(', start);
                    if (parenStart < 0) break;
                    int depth = 0, end = -1;
                    for (int i = parenStart; i < expression.Length; i++)
                    {
                        if (expression[i] == '(') depth++;
                        else if (expression[i] == ')') { depth--; if (depth == 0) { end = i; break; } }
                    }
                    if (end < 0) break;

                    string argsStr = expression.Substring(parenStart + 1, end - parenStart - 1);
                    string[] args = string.IsNullOrWhiteSpace(argsStr)
                        ? new string[0]
                        : SplitTopLevel(argsStr, ',').Select(a => a.Trim()).ToArray();

                    object res = AppelerFonction(nom, args);
                    string resStr = res is double ? ((double)res).ToString(CultureInfo.InvariantCulture)
                                  : res is int    ? ((int)res).ToString()
                                  : res?.ToString() ?? "0";

                    expression = expression.Substring(0, start) + resStr + expression.Substring(end + 1);
                    m = Regex.Match(expression, pattern, RegexOptions.IgnoreCase);
                }
            }
            return expression;
        }


        private string RemplacerReferencesTableaux(string expression)
        {
            // Recherche tous les motifs "variable[indice1, indice2]" (2D)
            var regex2D = new Regex(@"(\w+)\s*\[\s*(\w+)\s*,\s*(\w+)\s*\]");
            var matches2D = regex2D.Matches(expression);

            foreach (Match match in matches2D)
            {
                string nomTableau = match.Groups[1].Value;
                string index1Str = match.Groups[2].Value;
                string index2Str = match.Groups[3].Value;

                if (variables.ContainsKey(nomTableau) && variables[nomTableau].EstTableau2D)
                {
                    int index1 = Convert.ToInt32(EvaluerExpressionAvecStructures(index1Str));
                    int index2 = Convert.ToInt32(EvaluerExpressionAvecStructures(index2Str));

                    var valeur = variables[nomTableau].GetValeurTableau2D(index1, index2);
                    string valeurStr = ConvertirValeurEnString(valeur);
                    expression = expression.Replace(match.Value, valeurStr);
                }
            }

            // Recherche tous les motifs "variable[indice]" dans l'expression
            var regex = new Regex(@"(\w+)\s*\[\s*(\w+)\s*\]");
            var matches = regex.Matches(expression);

            // Crée une copie de l'expression pour la modifier
            string resultat = expression;

            foreach (Match match in matches)
            {
                string nomTableau = match.Groups[1].Value;
                string indexStr = match.Groups[2].Value;

                if (variables.ContainsKey(nomTableau) && variables[nomTableau].EstTableau)
                {
                    // Évaluer l'index
                    int index = Convert.ToInt32(EvaluerExpressionAvecStructures(indexStr));

                    var valeur = variables[nomTableau].GetValeurTableau(index);
                    if (valeur != null)
                    {
                        string valeurStr = ConvertirValeurEnString(valeur);
                        // Remplacer l'occurrence dans l'expression
                        resultat = resultat.Replace(match.Value, valeurStr);
                    }
                    else
                    {
                        resultat = resultat.Replace(match.Value, "0"); // Valeur par défaut
                    }
                }
                else
                {
                    throw new Exception($"Tableau '{nomTableau}' non déclaré");
                }
            }

            return resultat;
        }



        // 🔥 NOUVELLE MÉTHODE : Remplacer TOUTES les références aux structures
        private string RemplacerToutesReferencesStructures(string expression)
        {
            // Recherche tous les motifs "variable.champ" dans l'expression
            var regex = new Regex(@"(\w+)\.(\w+)");
            var matches = regex.Matches(expression);

            // Crée une copie de l'expression pour la modifier
            string resultat = expression;

            foreach (Match match in matches)
            {
                string nomVariable = match.Groups[1].Value;
                string nomChamp = match.Groups[2].Value;

                if (variables.ContainsKey(nomVariable) && variables[nomVariable].EstStructure)
                {
                    var valeurChamp = variables[nomVariable].ObtenirValeurChamp(nomChamp);
                    if (valeurChamp != null)
                    {
                        string valeurStr = ConvertirValeurEnString(valeurChamp);
                        // Remplacer l'occurrence dans l'expression
                        resultat = resultat.Replace(match.Value, valeurStr);
                    }
                    else
                    {
                        throw new Exception($"Champ '{nomChamp}' non trouvé dans la structure '{nomVariable}'");
                    }
                }
                else
                {
                    throw new Exception($"Variable '{nomVariable}' non déclarée ou n'est pas une structure");
                }
            }

            return resultat;
        }

        // 🔥 NOUVELLE MÉTHODE : Remplacer les variables simples (sans structures)
        private string RemplacerVariablesSimples(string expression)
        {
            // Créer une liste des variables qui sont des tableaux pour les éviter
            var nomsTableaux = variables.Where(v => v.Value.EstTableau).Select(v => v.Key).ToList();

            foreach (var kv in variables)
            {
                // Ne pas remplacer les tableaux (déjà gérés par RemplacerReferencesTableaux)
                if (!kv.Value.EstTableau && !nomsTableaux.Contains(kv.Key) && kv.Value.Valeur != null)
                {
                    string valeurStr = ConvertirValeurEnString(kv.Value.Valeur);
                    // Remplacer seulement les occurrences complètes du nom de variable
                    expression = Regex.Replace(expression, $@"\b{Regex.Escape(kv.Key)}\b", valeurStr);
                }
            }
            return expression;
        }

        // 🔥 NOUVELLE MÉTHODE : Convertir une valeur en string pour l'évaluation
        private string ConvertirValeurEnString(object valeur)
        {
            if (valeur == null) return "0";

            if (valeur is double)
                return ((double)valeur).ToString(CultureInfo.InvariantCulture);
            else if (valeur is int)
                return ((int)valeur).ToString();
            else if (valeur is float)
                return ((float)valeur).ToString(CultureInfo.InvariantCulture);
            else if (valeur is bool)
                return (bool)valeur ? "1" : "0";
            else
                return valeur.ToString();
        }

        // 🔥 MÉTHODE UTILITAIRE : Remplacer les références aux structures dans les expressions
        private string RemplacerReferencesStructures(string expression)
        {
            var regex = new Regex(@"(\w+)\.(\w+)");
            var matches = regex.Matches(expression);

            foreach (Match match in matches)
            {
                string nomVariable = match.Groups[1].Value;
                string nomChamp = match.Groups[2].Value;

                if (variables.ContainsKey(nomVariable) && variables[nomVariable].EstStructure)
                {
                    var valeurChamp = variables[nomVariable].ObtenirValeurChamp(nomChamp);
                    if (valeurChamp != null)
                    {
                        string valeurStr = valeurChamp.ToString();
                        if (valeurChamp is double)
                            valeurStr = ((double)valeurChamp).ToString(CultureInfo.InvariantCulture);
                        else if (valeurChamp is int)
                            valeurStr = ((int)valeurChamp).ToString();

                        expression = expression.Replace(match.Value, valeurStr);
                    }
                }
            }

            return expression;
        }

        // 🔥 MÉTHODE UTILITAIRE : Obtenir une valeur par défaut pour un type
        private object GetValeurParDefaut(string type)
        {
            type = type.ToLower();

            if (type == "entier")
                return 0;
            else if (type == "reel")
                return 0.0;
            else if (type == "chaine")
                return "";
            else if (type == "booleen")
                return false;
            else
                return null;
        }


        private int TrouverSinon(string[] lignes, int start, int finSi)
        {
            for (int i = start + 1; i < finSi; i++)
            {
                if (Regex.IsMatch(lignes[i].Trim(), @"^\s*Sinon\b", RegexOptions.IgnoreCase))
                    return i;
            }
            return -1;
        }

        private static bool EstDebutSi(string l) => Regex.IsMatch(l, @"^Si\b", RegexOptions.IgnoreCase);
        private static bool EstFinSi(string l) => Regex.IsMatch(l, @"^Fin\s*Si\b", RegexOptions.IgnoreCase);

        private int TrouverFinBloc(string[] lignes, int start, string debut, string fin, string nomFin)
        {
            int profondeur = 1;
            for (int i = start + 1; i < lignes.Length; i++)
            {
                string l = lignes[i].Trim();
                if (Regex.IsMatch(l, debut, RegexOptions.IgnoreCase)) profondeur++;
                else if (Regex.IsMatch(l, fin, RegexOptions.IgnoreCase)) profondeur--;
                if (profondeur == 0) return i;
            }
            throw new Exception($"{nomFin} manquant pour le bloc ouvert ligne {start + 1}.");
        }

        private int TrouverFinSi(string[] lignes, int start) =>
            TrouverFinBloc(lignes, start, @"^Si\b", @"^Fin\s*Si\b", "FinSi");

        private int TrouverFinPour(string[] lignes, int start) =>
            TrouverFinBloc(lignes, start, @"^Pour\b", @"^Fin\s*Pour\b", "FinPour");

        private int TrouverFinTantQue(string[] lignes, int start) =>
            TrouverFinBloc(lignes, start, @"^Tant\s*que\b", @"^Fin\s*Tant\s*que\b", "FinTantQue");

        private int TrouverJusqua(string[] lignes, int start) =>
            TrouverFinBloc(lignes, start, @"^R[ée]p[ée]ter\s*$", @"^Jusqu", "Jusqua");

        // Une erreur dans une condition est signalée : la traiter comme « faux » cachait les fautes de frappe
        private bool EvaluerCondition(string cond)
        {
            return EvaluateurExpression.EnBooleen(EvaluerExpressionAvecStructures(cond));
        }

        private string RemoveTrailingSemicolonsOutsideStrings(string line)
        {
            while (line.EndsWith(";"))
            {
                if (IsPositionInsideQuotes(line, line.Length - 1)) break;
                line = line.Substring(0, line.Length - 1).TrimEnd();
            }
            return line;
        }

        private bool IsPositionInsideQuotes(string s, int pos)
        {
            int quoteCount = 0;
            for (int i = 0; i < pos; i++)
                if (s[i] == '"') quoteCount++;
            return (quoteCount % 2) == 1;
        }

        // 🔥 CORRECTION : Remplacer seulement les variables simples (garder les structures pour RemplacerToutesReferencesStructures)
        private string RemplacerVariables(string expr)
        {
            // Remplacer d'abord les variables simples
            foreach (var kv in variables)
            {
                if (!kv.Value.EstStructure && kv.Value.Valeur != null)
                {
                    string valeurStr;
                    if (kv.Value.Valeur.GetType() == typeof(double))
                        valeurStr = ((double)kv.Value.Valeur).ToString(CultureInfo.InvariantCulture);
                    else if (kv.Value.Valeur.GetType() == typeof(float))
                        valeurStr = ((float)kv.Value.Valeur).ToString(CultureInfo.InvariantCulture);
                    else if (kv.Value.Valeur.GetType() == typeof(int))
                        valeurStr = ((int)kv.Value.Valeur).ToString();
                    else
                        valeurStr = kv.Value.Valeur.ToString();

                    // Remplacer seulement les occurrences complètes du nom de variable
                    expr = Regex.Replace(expr, $@"\b{Regex.Escape(kv.Key)}\b", valeurStr);
                }
            }
            return expr;
        }

        private string TraiterFonctionsMathematiques(string expr)
        {
            expr = Regex.Replace(expr, @"Absolu\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Abs(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Racine\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Sqrt(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Cos\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Cos(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Sin\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Sin(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Tan\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Tan(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Maximum\s*\(([^)]+)\)", m =>
            {
                string[] parts = Regex.Split(m.Groups[1].Value, @"[\s,]+").Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
                if (parts.Length >= 2)
                    return Math.Max(EvaluerExpression(parts[0]), EvaluerExpression(parts[1])).ToString(CultureInfo.InvariantCulture);
                return m.Value;
            });
            expr = Regex.Replace(expr, @"Minimum\s*\(([^)]+)\)", m =>
            {
                string[] parts = Regex.Split(m.Groups[1].Value, @"[\s,]+").Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
                if (parts.Length >= 2)
                    return Math.Min(EvaluerExpression(parts[0]), EvaluerExpression(parts[1])).ToString(CultureInfo.InvariantCulture);
                return m.Value;
            });
            expr = Regex.Replace(expr, @"Puissance\s*\(([^)]+)\)", m =>
            {
                string[] parts = Regex.Split(m.Groups[1].Value, @"[\s,]+").Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
                if (parts.Length >= 2)
                    return Math.Pow(EvaluerExpression(parts[0]), EvaluerExpression(parts[1])).ToString(CultureInfo.InvariantCulture);
                return m.Value;
            });
            expr = Regex.Replace(expr, @"Arrondi\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Round(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Logarithme\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Log(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Log10\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Log10(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Exponentielle\s*\(\s*([^)]+)\s*\)", m =>
            {
                double val = EvaluerExpression(m.Groups[1].Value);
                return Math.Exp(val).ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"Alea\s*\(\s*\)", m =>
            {
                Random rand = new Random();
                return rand.NextDouble().ToString(CultureInfo.InvariantCulture);
            });
            expr = Regex.Replace(expr, @"AleaEntre\s*\(([^)]+)\)", m =>
            {
                string[] parts = Regex.Split(m.Groups[1].Value, @"[\s,]+").Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
                if (parts.Length >= 2)
                {
                    Random rand = new Random();
                    int min = (int)EvaluerExpression(parts[0]);
                    int max = (int)EvaluerExpression(parts[1]);
                    return rand.Next(min, max + 1).ToString(CultureInfo.InvariantCulture);
                }
                return m.Value;
            });
            expr = Regex.Replace(expr, @"Modulo\s*\(([^)]+)\)", m =>
            {
                string[] parts = Regex.Split(m.Groups[1].Value, @"[\s,]+").Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
                if (parts.Length >= 2)
                {
                    double a = EvaluerExpression(parts[0]);
                    double b = EvaluerExpression(parts[1]);
                    return (a % b).ToString(CultureInfo.InvariantCulture);
                }
                return m.Value;
            });

            return expr;
        }


        private double ExecuterFonction(string nom, string[] args)
        {
            if (!fonctions.ContainsKey(nom))
                throw new Exception("Fonction inconnue : " + nom);

            Fonction f = fonctions[nom];

            if (args.Length != f.Parametres.Length)
                throw new Exception("Nombre d'arguments incorrect pour la fonction : " + nom);

            // Sauvegarde des variables globales
            var sauvegarde = new Dictionary<string, Variable>(variables);

            // Vérifier cas particulier : fonction factorielle appelée avec un argument négatif -> renvoyer 0
            if ((string.Equals(nom, "fact", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(nom, "factoriel", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(nom, "factorial", StringComparison.OrdinalIgnoreCase))
                && args.Length > 0)
            {
                try
                {
                    var firstValObj = EvaluerExpressionDansContexte(args[0].Trim(), sauvegarde);
                    double firstVal;
                    if (firstValObj != null && double.TryParse(firstValObj.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out firstVal))
                    {
                        if (firstVal < 0)
                        {
                            // Restaurer l'environnement et retourner 0
                            variables = sauvegarde;
                            return 0;
                        }
                    }
                }
                catch
                {
                    // Ignorer les erreurs d'évaluation ici et laisser la fonction s'exécuter normalement
                }
            }

            // Nouvel environnement local
            variables = new Dictionary<string, Variable>();

            // Charger paramètres
            for (int i = 0; i < args.Length; i++)
            {
                object valeurObj = EvaluerExpressionAvecStructures(args[i].Trim());
                // convertir selon le type déclaré du paramètre
                valeurObj = ConvertirType(valeurObj, f.ParamTypes[i]);
                variables[f.Parametres[i]] = new Variable(f.Parametres[i], f.ParamTypes[i], valeurObj);
            }

            double retour = 0;
            bool aRetour = false;

            // Exécution du corps en utilisant l'index retourné par ExecuterLigne
            int idx = 0;
            while (idx < f.Corps.Length)
            {
                string l = f.Corps[idx].Trim();

                if (string.IsNullOrEmpty(l) || l.StartsWith("//"))
                {
                    idx++;
                    continue;
                }

                try
                {
                    idx = ExecuterLigne(l, f.Corps, idx);
                }
                catch (RetourException retourEx)
                {
                    var valConverti = ConvertirType(retourEx.Valeur, f.RetourType);
                    if (valConverti is double) retour = (double)valConverti;
                    else if (valConverti is int) retour = Convert.ToDouble((int)valConverti);
                    else
                        double.TryParse(valConverti?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out retour);
                    aRetour = true;
                    break;
                }
            }

            // Restaurer variables globales
            variables = sauvegarde;

            if (!aRetour)
                throw new Exception("La fonction " + nom + " n’a pas de Retour.");

            return retour;
        }


        private double EvaluerExpression(string expr)
        {
            try
            {
                // Vérifier si expr est un appel de fonction
                foreach (var f in fonctions)
                {
                    string nom = f.Key;

                    if (expr.StartsWith(nom + "(", StringComparison.OrdinalIgnoreCase) && expr.EndsWith(")"))
                    {
                        string contenu = expr.Substring(nom.Length + 1, expr.Length - nom.Length - 2);
                        string[] args = contenu.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                        return ExecuterFonction(nom, args);
                    }
                }




                expr = expr.Trim();
                foreach (var kv in variables)
                {
                    if (kv.Value.Valeur != null && !kv.Value.EstTableau)
                    {
                        string valeurStr;
                        if (kv.Value.Valeur.GetType() == typeof(double))
                            valeurStr = ((double)kv.Value.Valeur).ToString(CultureInfo.InvariantCulture);
                        else if (kv.Value.Valeur.GetType() == typeof(float))
                            valeurStr = ((float)kv.Value.Valeur).ToString(CultureInfo.InvariantCulture);
                        else if (kv.Value.Valeur.GetType() == typeof(int))
                            valeurStr = ((int)kv.Value.Valeur).ToString();
                        else
                            valeurStr = kv.Value.Valeur.ToString();

                        expr = Regex.Replace(expr, $@"\b{Regex.Escape(kv.Key)}\b", valeurStr);
                    }
                }
                expr = expr.Replace(",", ".");
                var result = new DataTable().Compute(expr, "");
                return Convert.ToDouble(result, CultureInfo.InvariantCulture);
            }
            catch
            {
                return 0;
            }
        }

        private object ConvertirType(object val, string type)
        {
            if (val is DBNull) return null;
            switch (type?.ToLowerInvariant())
            {
                case "entier": case "integer": case "int":
                    if (val is string || val is bool)
                        throw new Exception($"Impossible de mettre {DecrireValeur(val)} dans une variable de type entier.");
                    // Comme en C : la partie décimale est tronquée (7 / 2 → 3)
                    return (int)Math.Truncate(EvaluateurExpression.EnNombre(val));
                case "reel": case "real": case "double":
                    if (val is string || val is bool)
                        throw new Exception($"Impossible de mettre {DecrireValeur(val)} dans une variable de type reel.");
                    return EvaluateurExpression.EnNombre(val);
                case "chaine": case "string":
                    return EvaluateurExpression.Formater(val, _estEnAnglais);
                case "booleen": case "boolean": case "bool":
                    return EvaluateurExpression.EnBooleen(val);
                default:
                    return val;
            }
        }

        private static string DecrireValeur(object val) =>
            val is string s ? $"le texte \"{s}\"" : $"la valeur {EvaluateurExpression.Formater(val)}";

        // Convertit le texte saisi pour Lire ; renvoie false si la saisie ne correspond pas au type
        private bool EssayerConvertirSaisie(string saisie, string type, out object valeur, out string probleme)
        {
            valeur = null; probleme = null;
            string s = saisie.Trim();
            switch (type?.ToLowerInvariant())
            {
                case "entier":
                    if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) { valeur = i; return true; }
                    probleme = "un nombre entier est attendu (ex. 12)";
                    return false;
                case "reel":
                    if (double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) { valeur = d; return true; }
                    probleme = "un nombre est attendu (ex. 3.5)";
                    return false;
                case "booleen":
                    try { valeur = EvaluateurExpression.EnBooleen(s); return true; }
                    catch { probleme = "Vrai ou Faux est attendu"; return false; }
                default:
                    valeur = saisie;
                    return true;
            }
        }

        private string[] SplitTopLevel(string text, char sep)
        {
            var parts = new List<string>();
            bool inQuotes = false;
            int parenthesesLevel = 0;
            int start = 0;

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '"') inQuotes = !inQuotes;
                else if (!inQuotes && (text[i] == '(' || text[i] == '[')) parenthesesLevel++;
                else if (!inQuotes && (text[i] == ')' || text[i] == ']')) parenthesesLevel--;
                else if (text[i] == sep && !inQuotes && parenthesesLevel == 0)
                {
                    parts.Add(text.Substring(start, i - start));
                    start = i + 1;
                }
            }
            parts.Add(text.Substring(start));
            return parts.ToArray();
        }
    }

    public static class VariableExtensions
    {
        public static object[] ValeurAsArray(this Variable var)
        {
            return var.Valeur as object[];
        }

        public static string ElementType(this Variable var)
        {
            if (var.Type == "tableau" && var.ValeurAsArray()?.Length >= 0)
            {
                return var.Nom.Contains("[") ? "entier" : "entier";
            }
            return var.Type;
        }
    }
}