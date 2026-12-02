using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using AlgoCraft.Core;
using AlgoCraft.Core.Lexique;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Syntaxe;
using Microsoft.VisualBasic;

namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Interpréteur utilisé par l'interface (fenêtre principale, pas-à-pas).
    /// Depuis la version 3, il délègue l'analyse et l'exécution au cœur AlgoCraft.Core
    /// (lexer → parser → arbre → analyse sémantique → MoteurExecution). Son interface publique
    /// est inchangée : mêmes événements, même mode pas-à-pas, mêmes méthodes.
    /// </summary>
    public class Interpreteur
    {
        // ── Événements (inchangés) ───────────────────────────────────────────

        /// <summary>Une variable globale est déclarée (nom).</summary>
        public event Action<string> VariableDeclaree;
        /// <summary>Une structure est déclarée (nom, champ → type).</summary>
        public event Action<string, Dictionary<string, string>> StructureDeclaree;
        /// <summary>Erreur : numéro de ligne dans l'éditeur (compté à partir de 0) et explication.</summary>
        public event Action<int, string> LigneEnErreur;
        /// <summary>Pause (pas-à-pas ou point d'arrêt) : ligne à partir de 0, texte de la ligne, état des variables.</summary>
        public event Action<int, string, Dictionary<string, string>> AvantExecutionLigne;
        /// <summary>
        /// Tableau de suivi : avant chaque instruction exécutée, même sans pause (ligne à partir de 0, texte, état des variables).
        /// Limité à <see cref="MaxTrace"/> instructions par exécution.
        /// </summary>
        public event Action<int, string, Dictionary<string, string>> InstructionTracee;
        public int MaxTrace { get; set; } = 5000;
        /// <summary>Vrai quand le tableau de suivi a atteint <see cref="MaxTrace"/> (les instructions suivantes ne sont plus notées).</summary>
        public bool TraceTronquee { get; private set; }

        // ── Mode pas-à-pas ───────────────────────────────────────────────────

        private readonly SemaphoreSlim _pauseEtape = new SemaphoreSlim(0, 1);
        private bool _modePasAPas;
        private volatile bool _continuerSansPause;
        private volatile bool _enPause;
        private CancellationToken _tokenAnnulation = CancellationToken.None;

        // Points d'arrêt (numéros de ligne à partir de 1) : remplacés en bloc, lus par le thread d'exécution
        private volatile HashSet<int> _pointsArret = new HashSet<int>();
        private Position _dernierePosition = Position.Inconnue;
        private int _nbTrace;

        public bool ModePasAPasActif => _modePasAPas;
        /// <summary>Vrai quand l'exécution attend « Continuer » ou « Ligne suivante ».</summary>
        public bool EnPause => _enPause;

        /// <summary>
        /// Suivre chaque instruction même hors pas-à-pas (fenêtre principale) : nécessaire pour s'arrêter
        /// sur les points d'arrêt et pour « Ligne suivante ».
        /// </summary>
        public bool SuivreLignes { get; set; }

        /// <summary>Remplace les points d'arrêt (lignes à partir de 1) ; possible pendant l'exécution.</summary>
        public void DefinirPointsArret(IEnumerable<int> lignes) =>
            _pointsArret = new HashSet<int>(lignes ?? Enumerable.Empty<int>());
        public bool EstEnAnglais => _estEnAnglais;

        /// <summary>
        /// Source des valeurs pour Lire : reçoit ce qu'il faut saisir (« age », « t[2] », ou un message de refus),
        /// renvoie le texte saisi (null = annulation). Par défaut, une boîte de saisie ; remplaçable pour les tests.
        /// </summary>
        public Func<string, string> LecteurEntree { get; set; }

        /// <summary>Procédure « Pause » : appelée sur le fil d'exécution, elle bloque jusqu'à ce que l'utilisateur continue.</summary>
        public Action AttentePause { get; set; }

        /// <summary>Procédures de dessin (TracerPoint, TracerSegment, EffacerDessin) : appelée sur le fil d'exécution.</summary>
        public Action<AlgoCraft.Core.Execution.Trace> DessinDemande { get; set; }

        /// <summary>
        /// Recopier dans la console la valeur saisie par Lire (vrai par défaut : utile avec une boîte de saisie).
        /// La fenêtre principale (saisie dans la console intégrée) affiche elle-même la saisie et le désactive.
        /// </summary>
        public bool RecopierSaisies { get; set; } = true;

        /// <summary>Temps de calcul maximal (hors saisies et pauses) avant d'arrêter une boucle sans fin. 0 = illimité.</summary>
        public double DureeMaxSecondes { get; set; } = 20;

        // ── Version 5 : fichier de l'algorithme, observation, retour en arrière ─────────

        /// <summary>
        /// Fichier .agc de l'algorithme (null s'il n'est pas encore enregistré) : « Importer » cherche ses fichiers
        /// dans ce dossier, et LireFichier / EcrireFichier y travaillent.
        /// </summary>
        public string CheminFichier { get; set; }

        /// <summary>Construire l'arbre des appels pendant l'exécution (onglet « Appels » du pas-à-pas).</summary>
        public bool ObserverAppels { get; set; }

        /// <summary>Lecture / écriture d'une case de tableau (onglet « Tableaux ») : appelée sur le fil d'exécution.</summary>
        public Action<AccesTableau> AccesTableau { get; set; }

        /// <summary>
        /// Retour en arrière : saisies déjà faites (rejouées dans l'ordre) et graine du hasard. Le pas-à-pas relance
        /// l'algorithme avec les mêmes saisies et le même hasard, et s'arrête une instruction plus tôt.
        /// </summary>
        public List<string> Saisies { get; set; } = new List<string>();

        /// <summary>
        /// Numéros des instructions où le pas-à-pas s'est arrêté, dans l'ordre : le retour en arrière rejoue
        /// jusqu'à l'avant-dernier. (Pendant un rejeu, les arrêts « qui auraient eu lieu » sont aussi notés.)
        /// </summary>
        public List<long> Pauses { get; set; } = new List<long>();
        public int Graine { get; set; } = Rejeu.NouvelleGraine();
        /// <summary>Pendant un rejeu : ne pas s'arrêter avant cette instruction (numéro à partir de 1). 0 = pas de rejeu.</summary>
        public long RejouerJusqua { get; set; }
        /// <summary>Numéro de l'instruction en cours (pour revenir à la précédente).</summary>
        public long InstructionCourante => _moteur?.CompteurInstructions ?? 0;
        /// <summary>Le dernier programme exécuté (pour savoir si le retour en arrière est possible).</summary>
        public Programme DernierProgramme { get; private set; }

        /// <summary>Pile d'appels courante, du programme principal à la routine en cours.</summary>
        public IReadOnlyList<CadreObserve> PileAppels() => _moteur?.PileAppels() ?? Array.Empty<CadreObserve>();
        /// <summary>Arbre des appels de l'exécution en cours (null si <see cref="ObserverAppels"/> est faux).</summary>
        public NoeudAppel ArbreAppels => _moteur?.ArbreAppels;

        /// <summary>Messages d'erreur et avertissements de la dernière analyse ou exécution.</summary>
        public IReadOnlyList<Diagnostic> DerniersDiagnostics { get; private set; } = Array.Empty<Diagnostic>();

        public void ActiverModePasAPas(bool activer, CancellationToken token = default)
        {
            _modePasAPas = activer;
            _continuerSansPause = !activer;
            _tokenAnnulation = token;
            while (_pauseEtape.CurrentCount > 0) _pauseEtape.Wait(0);
        }

        /// <summary>Exécute l'instruction en attente puis s'arrête sur la suivante (« Étape suivante », F10).</summary>
        public void EtapeSuivante()
        {
            _continuerSansPause = false;
            Debloquer();
        }

        /// <summary>Continue sans pause jusqu'au prochain point d'arrêt ou à la fin (« Continuer », F5).</summary>
        public void ContinuerSansPause()
        {
            _continuerSansPause = true;
            Debloquer();
        }

        private void Debloquer()
        {
            if (_enPause && _pauseEtape.CurrentCount == 0) _pauseEtape.Release();
        }

        /// <summary>État courant des variables visibles (nom → « type = valeur »).</summary>
        public Dictionary<string, string> GetEtatVariables() =>
            _moteur?.EtatVariables() ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Valeurs des variables globales après exécution (tableaux compris).</summary>
        public IReadOnlyDictionary<string, object> GetValeursGlobales() =>
            _moteur?.ValeursGlobales() ?? new Dictionary<string, object>();

        // ── Construction ─────────────────────────────────────────────────────

        // Objets de sortie : RichTextBox de l'application, ou objets de test (MockConsole, MockErrors)
        private readonly object _consoleObj;
        private readonly object _errorObj;
        private bool _estEnAnglais;
        private MoteurExecution _moteur;
        private EntreeSortieRejeu _rejeu;
        private string[] _lignesSource = Array.Empty<string>();

        public Interpreteur(object console, object erreur, bool estEnAnglais = false)
        {
            _consoleObj = console;
            _errorObj = erreur;
            _estEnAnglais = estEnAnglais;
        }

        public void ChangerLangue(bool estEnAnglais) => _estEnAnglais = estEnAnglais;

        // ── Exécution ────────────────────────────────────────────────────────

        /// <summary>
        /// Analyse puis exécute l'algorithme. Les erreurs sont écrites dans la zone d'erreurs avec leur ligne et
        /// leur colonne, et signalées par <see cref="LigneEnErreur"/> (ligne de l'éditeur, comptée à partir de 0).
        /// Les mots-clés anglais (Print, If, EndFor…) sont reconnus directement.
        /// </summary>
        public void Executer(string code)
        {
            ClearConsole();
            ClearError();
            _moteur = null;
            _dernierePosition = Position.Inconnue;
            _nbTrace = 0;
            TraceTronquee = false;
            _lignesSource = (code ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            var analyse = Compilateur.Analyser(code ?? "", CheminFichier);
            DerniersDiagnostics = analyse.Diagnostics;
            DernierProgramme = analyse.Programme;

            foreach (var a in analyse.Avertissements) AppendError(a + "\n");
            if (!analyse.Reussi)
            {
                foreach (var e in analyse.Erreurs) AppendError(e + "\n");
                var premiere = analyse.Erreurs.First();
                LigneEnErreur?.Invoke(Math.Max(0, premiere.Ligne - 1), TexteCourt(premiere));
                return;
            }

            var prog = analyse.Programme;
            foreach (var s in prog.Structures)
                StructureDeclaree?.Invoke(s.Nom, s.Champs.ToDictionary(c => c.Nom, c => c.Type.ToString()));
            foreach (var g in prog.Globales) VariableDeclaree?.Invoke(g.Nom);

            // Saisies : rejouées si un retour en arrière est en cours, sinon notées pour un futur retour en arrière
            if (RejouerJusqua <= 0) { Saisies = new List<string>(); Pauses = new List<long>(); }
            else Pauses = new List<long>();   // reconstruite pendant le rejeu
            _rejeu = new EntreeSortieRejeu(new EntreesSorties(this), RejouerJusqua > 0 ? Saisies : (Saisies = new List<string>()));
            _moteur = new MoteurExecution(prog, _rejeu)
            {
                DossierFichiers = string.IsNullOrEmpty(CheminFichier) ? null : System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(CheminFichier)),
                Hasard = new Random(Graine),
                ObserverAppels = ObserverAppels,
                SurAccesTableau = AccesTableau == null ? null : (Action<AccesTableau>)(a => { if (RejouerJusqua <= 0 || _moteur.CompteurInstructions >= RejouerJusqua) AccesTableau(a); }),
                Annulation = _tokenAnnulation,
                DureeMaxSecondes = _modePasAPas ? 0 : DureeMaxSecondes,
                AfficherSaisies = RecopierSaisies,   // saisie dans une boîte de dialogue : on la recopie dans la console
                Anglais = _estEnAnglais,
                AvantInstruction = _modePasAPas || SuivreLignes || InstructionTracee != null ? NotifierEtape : (Action<Instruction>)null
            };

            try
            {
                _moteur.Executer();
            }
            catch (ErreurExecution ex)
            {
                AppendError(ex.Diagnostic + "\n");
                DerniersDiagnostics = DerniersDiagnostics.Append(ex.Diagnostic).ToList();
                LigneEnErreur?.Invoke(Math.Max(0, ex.Position.Ligne - 1), TexteCourt(ex.Diagnostic));
            }
            catch (ErreurAlgo ex)
            {
                AppendError(ex.Diagnostic + "\n");
                LigneEnErreur?.Invoke(Math.Max(0, ex.Diagnostic.Ligne - 1), TexteCourt(ex.Diagnostic));
            }
            catch (OperationCanceledException)
            {
                AppendError((_tokenAnnulation.IsCancellationRequested
                    ? (_estEnAnglais ? "Execution stopped." : "Exécution arrêtée.")
                    : (_estEnAnglais ? "Reading canceled by user." : "Lecture annulée par l'utilisateur.")) + "\n");
            }
        }

        private static string TexteCourt(Diagnostic d) => d.Message + (string.IsNullOrEmpty(d.Conseil) ? "" : " " + d.Conseil);

        // Appelé avant chaque instruction suivie : note la trace, puis s'arrête en pas-à-pas ou sur un point d'arrêt
        private void NotifierEtape(Instruction instruction)
        {
            _tokenAnnulation.ThrowIfCancellationRequested();
            var pos = instruction.Position;
            // Retour en arrière : on rejoue sans s'arrêter jusqu'à l'instruction visée (la trace se reconstruit)
            bool enRejeu = false, arriveeRejeu = false;
            if (RejouerJusqua > 0)
            {
                long n = _moteur.CompteurInstructions;
                if (n < RejouerJusqua) enRejeu = true;
                else { RejouerJusqua = 0; _continuerSansPause = false; arriveeRejeu = true; }
            }
            int index = Math.Max(0, pos.Ligne - 1);
            string ligne = index < _lignesSource.Length ? _lignesSource[index].Trim() : "";

            // Une ligne qui contient plusieurs instructions (« Si x > 0 Alors Ecrire(x) FinSi ») compte pour une seule étape :
            // une seule ligne dans le tableau de suivi, une seule pause ; mais une pause à chaque tour d'une boucle.
            bool memeLigneSuite = pos.Ligne == _dernierePosition.Ligne && pos.Colonne > _dernierePosition.Colonne;

            var trace = InstructionTracee;
            if (trace != null && !memeLigneSuite)
            {
                if (_nbTrace < MaxTrace) { _nbTrace++; trace(index, ligne, GetEtatVariables()); }
                else TraceTronquee = true;
            }

            bool surPoint = _pointsArret.Contains(pos.Ligne) && !memeLigneSuite;
            _dernierePosition = pos;
            // Chaque étape (nouvelle ligne) est notée, même sans arrêt : « Retour » revient à l'étape précédente
            if ((!memeLigneSuite || arriveeRejeu) && (Pauses.Count == 0 || Pauses[Pauses.Count - 1] != _moteur.CompteurInstructions))
                Pauses.Add(_moteur.CompteurInstructions);
            if (enRejeu) return;
            if (!arriveeRejeu)
            {
                if (_continuerSansPause && !surPoint) return;
                if (_modePasAPas && !_continuerSansPause && memeLigneSuite) return;
            }

            _enPause = true;
            try
            {
                AvantExecutionLigne?.Invoke(index, ligne, GetEtatVariables());
                _pauseEtape.Wait(_tokenAnnulation);
            }
            finally { _enPause = false; }
            _tokenAnnulation.ThrowIfCancellationRequested();
        }

        /// <summary>Relie le moteur à la console de l'application et à la boîte de saisie.</summary>
        private sealed class EntreesSorties : IEntreeSortie
        {
            private readonly Interpreteur _i;
            public EntreesSorties(Interpreteur i) { _i = i; }

            public void Ecrire(string texte) => _i.AppendConsole(texte);

            public void Pause()
            {
                if (_i.AttentePause != null) { _i.AttentePause(); return; }
                System.Windows.Forms.MessageBox.Show(_i._estEnAnglais ? "Pause: click OK to continue." : "Pause : cliquez sur OK pour continuer.", "AlgoCraft");
            }

            public void Dessiner(AlgoCraft.Core.Execution.Trace trace) => _i.DessinDemande?.Invoke(trace);

            public string Lire(DemandeLecture d)
            {
                // Le motif du refus vient du cœur en français : traduit si l'interface est en anglais
                string invite = d.Refus == null ? d.Cible : $"{d.Cible} — saisie refusée : {(_i._estEnAnglais ? AlgoCraft.Core.Diagnostics.TraductionMessages.VersAnglais(d.Refus) : d.Refus)}. Réessayez";
                return _i.DemanderValeur(invite);
            }
        }

        private string DemanderValeur(string cible)
        {
            if (LecteurEntree != null) return LecteurEntree(cible);
            string invite = _estEnAnglais ? $"Enter the value of {cible}:" : $"Entrez la valeur de {cible} :";
            return Interaction.InputBox(invite, _estEnAnglais ? "Read" : "Lire", "");
        }

        // ── Sorties (thread-safe, acceptent une RichTextBox ou un objet de test) ─

        // Exécute l'action sur le thread de l'interface si l'objet est un contrôle WinForms.
        // BeginInvoke (asynchrone) évite tout blocage avec le thread d'exécution de l'interpréteur.
        private static void MarshalerSurUI(object ctrl, Action action)
        {
            if (ctrl == null) return;
            try
            {
                var tp = ctrl.GetType();
                var propIR = tp.GetProperty("InvokeRequired");
                if (propIR != null && (bool)propIR.GetValue(ctrl))
                {
                    var mBI = tp.GetMethod("BeginInvoke", new[] { typeof(Delegate) });
                    if (mBI != null) { mBI.Invoke(ctrl, new object[] { action }); return; }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[Interpreteur] " + ex.Message); }
            try { action(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[Interpreteur] " + ex.Message); }
        }

        private void AppendConsole(string text) => Ajouter(_consoleObj, text, "AppendText", "Write", "WriteLine");
        private void AppendError(string text) => Ajouter(_errorObj, text, "Add", "AppendText", "Write");
        private void ClearConsole() => Vider(_consoleObj);
        private void ClearError() => Vider(_errorObj);

        private static void Ajouter(object cible, string text, params string[] methodes)
        {
            if (cible == null) return;
            MarshalerSurUI(cible, () =>
            {
                var t = cible.GetType();
                foreach (var nom in methodes)
                {
                    var m = t.GetMethod(nom, new[] { typeof(string) });
                    if (m != null) { m.Invoke(cible, new object[] { text }); return; }
                }
                var sb = t.GetField("_sb", BindingFlags.NonPublic | BindingFlags.Instance);
                if (sb?.GetValue(cible) is StringBuilder s) s.Append(text);
            });
        }

        private static void Vider(object cible)
        {
            if (cible == null) return;
            MarshalerSurUI(cible, () =>
            {
                var t = cible.GetType();
                var m = t.GetMethod("Clear", Type.EmptyTypes);
                if (m != null) { m.Invoke(cible, null); return; }
                var sb = t.GetField("_sb", BindingFlags.NonPublic | BindingFlags.Instance);
                if (sb?.GetValue(cible) is StringBuilder s) s.Clear();
            });
        }

        // ── Traduction des mots-clés français ↔ anglais (pour changer la langue du code dans l'éditeur) ─

        /// <summary>
        /// Remplace les mots-clés anglais par les mots-clés français.
        /// Version 3.1 : traduction par jetons (AlgoCraft.Core.Lexique.TraducteurMotsCles) — les fonctions et procédures,
        /// « Fin Si », « allant de … à », les types et les fonctions intégrées sont traduits correctement,
        /// les noms de l'utilisateur, les textes et les commentaires ne sont jamais modifiés.
        /// </summary>
        public string TraduireVersFrancais(string codeAnglais) => TraducteurMotsCles.VersFrancais(codeAnglais);

        /// <summary>Remplace les mots-clés français par les mots-clés anglais (voir <see cref="TraduireVersFrancais"/>).</summary>
        public string TraduireVersAnglais(string codeFrancais) => TraducteurMotsCles.VersAnglais(codeFrancais);
    }
}
