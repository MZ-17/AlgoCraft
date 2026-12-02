using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Execution;
using AlgoCraft.Core.Semantique;
using AlgoCraft.Core.Syntaxe;

namespace AlgoCraft.Core
{
    /// <summary>Résultat de l'analyse d'un algorithme : l'arbre vérifié et la liste des messages.</summary>
    public sealed class ResultatAnalyse
    {
        public Programme Programme { get; init; }
        public IReadOnlyList<Diagnostic> Diagnostics { get; init; }
        public IEnumerable<Diagnostic> Erreurs => Diagnostics.Where(d => d.Gravite == Gravite.Erreur);
        public IEnumerable<Diagnostic> Avertissements => Diagnostics.Where(d => d.Gravite == Gravite.Avertissement);
        /// <summary>Vrai si le programme peut être exécuté ou traduit.</summary>
        public bool Reussi => Programme != null && !Erreurs.Any();
    }

    /// <summary>Point d'entrée du cœur : analyse (lexer → parser → sémantique), exécution, traduction.</summary>
    public static class Compilateur
    {
        public static ResultatAnalyse Analyser(string code) => Analyser(code, null);

        /// <summary>
        /// Analyse un algorithme. <paramref name="cheminFichier"/> (facultatif) est le fichier de l'algorithme :
        /// il sert à trouver les fichiers de « Importer "outils.agc" » (chemins relatifs à son dossier).
        /// </summary>
        public static ResultatAnalyse Analyser(string code, string cheminFichier)
        {
            var pile = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (cheminFichier != null) pile.Add(Path.GetFullPath(cheminFichier));
            return Analyser(code, cheminFichier, pile);
        }

        /// <param name="pile">Fichiers en cours d'importation (détection des importations circulaires).</param>
        private static ResultatAnalyse Analyser(string code, string cheminFichier, HashSet<string> pile)
        {
            Programme prog;
            try
            {
                prog = AnalyseurSyntaxique.Analyser(code ?? "");
            }
            catch (ErreurAlgo e)
            {
                return new ResultatAnalyse { Programme = null, Diagnostics = new[] { e.Diagnostic } };
            }
            var diagsImport = new List<Diagnostic>();
            if (prog.Importations.Count > 0) Importer(prog, cheminFichier, pile, diagsImport);
            // Importation impossible : seules ses erreurs sont montrées (sinon chaque routine manquante
            // ajouterait une erreur « inconnue » qui cache la vraie cause).
            if (diagsImport.Any(d => d.Gravite == Gravite.Erreur))
                return new ResultatAnalyse { Programme = prog, Diagnostics = diagsImport.OrderBy(d => d.Position.Ligne).ToList() };
            var diags = diagsImport.Concat(AnalyseurSemantique.Analyser(prog))
                .OrderBy(d => d.Position.Ligne).ThenBy(d => d.Position.Colonne).ToList();
            return new ResultatAnalyse { Programme = prog, Diagnostics = diags };
        }

        // ── Version 5 : Importer ─────────────────────────────────────────────
        //
        // « Importer "outils.agc" » ajoute au programme les structures, constantes, fonctions et procédures du fichier
        // (ses variables et son corps principal sont ignorés : c'est une bibliothèque). Les erreurs du fichier importé
        // sont signalées sur la ligne « Importer ». Les traductions contiennent les routines importées.

        private const int TailleMaxImport = 1024 * 1024;

        private static void Importer(Programme prog, string cheminFichier, HashSet<string> pile, List<Diagnostic> diags)
        {
            string dossier = cheminFichier != null ? Path.GetDirectoryName(Path.GetFullPath(cheminFichier)) : null;
            foreach (var imp in prog.Importations)
            {
                bool en = Diagnostic.Anglais;
                Diagnostic Err(string fr, string enTxt, string conseilFr = null, string conseilEn = null) =>
                    new Diagnostic(Gravite.Erreur, imp.Position, en ? enTxt : fr, en ? conseilEn : conseilFr);
                if (dossier == null)
                {
                    diags.Add(Err($"« Importer \"{imp.Chemin}\" » : enregistrez d'abord cet algorithme, le fichier est cherché dans son dossier.",
                                  $"\"Import \"{imp.Chemin}\"\": save this algorithm first, the file is looked for in its folder."));
                    continue;
                }
                string nom = (imp.Chemin ?? "").Replace('\\', '/');
                if (nom.Length == 0 || Path.IsPathRooted(nom) || nom.Contains(':') || nom.Split('/').Any(m => m == ".."))
                {
                    diags.Add(Err($"« {imp.Chemin} » : donnez un chemin relatif au dossier de l'algorithme (sans « .. »).",
                                  $"\"{imp.Chemin}\": give a path relative to the algorithm's folder (without \"..\")."));
                    continue;
                }
                if (!nom.EndsWith(".agc", System.StringComparison.OrdinalIgnoreCase)) nom += ".agc";
                string chemin = Path.GetFullPath(Path.Combine(dossier, nom));
                if (pile.Contains(chemin))
                {
                    diags.Add(Err($"Importation circulaire : « {imp.Chemin} » s'importe lui-même (directement ou par un autre fichier).",
                                  $"Circular import: \"{imp.Chemin}\" imports itself (directly or through another file)."));
                    continue;
                }
                if (!File.Exists(chemin))
                {
                    diags.Add(Err($"Fichier à importer introuvable : « {nom} » (dans le dossier de l'algorithme).",
                                  $"File to import not found: \"{nom}\" (in the algorithm's folder).",
                                  "Vérifiez le nom et l'emplacement du fichier.", "Check the file's name and location."));
                    continue;
                }
                if (new FileInfo(chemin).Length > TailleMaxImport)
                {
                    diags.Add(Err($"« {nom} » est trop gros pour être importé (1 Mo au maximum).", $"\"{nom}\" is too big to be imported (1 MB at most)."));
                    continue;
                }

                // Le fichier importé doit être correct seul : sinon une seule erreur, sur la ligne « Importer »
                string source = File.ReadAllText(chemin);
                pile.Add(chemin);
                var seul = Analyser(source, chemin, pile);
                if (!seul.Reussi)
                {
                    var e = seul.Erreurs.First();
                    diags.Add(Err($"« {nom} » contient {seul.Erreurs.Count()} erreur(s). Ligne {e.Ligne} : {e.Message}",
                                  $"\"{nom}\" has {seul.Erreurs.Count()} error(s). Line {e.Ligne}: {e.Message}",
                                  "Ouvrez ce fichier pour le corriger.", "Open this file to fix it."));
                    pile.Remove(chemin);
                    continue;
                }
                // Nouvel arbre (non analysé) pour l'ajouter à ce programme, avec ses propres importations
                var lib = AnalyseurSyntaxique.Analyser(source);
                Importer(lib, chemin, pile, diags);
                pile.Remove(chemin);
                string fichier = Path.GetFileName(chemin);
                foreach (var r in lib.Routines) r.FichierOrigine ??= fichier;
                foreach (var st in lib.Structures)
                    if (!prog.Structures.Any(x => string.Equals(x.Nom, st.Nom, System.StringComparison.OrdinalIgnoreCase))) prog.Structures.Add(st);
                foreach (var c in lib.Constantes)
                    if (!prog.Constantes.Any(x => string.Equals(x.Nom, c.Nom, System.StringComparison.OrdinalIgnoreCase))) prog.Constantes.Add(c);
                foreach (var r in lib.Routines)
                {
                    if (prog.Routines.Any(x => string.Equals(x.Nom, r.Nom, System.StringComparison.OrdinalIgnoreCase)))
                    {
                        diags.Add(new Diagnostic(Gravite.Avertissement, imp.Position,
                            en ? $"\"{r.Nom}\" from \"{fichier}\" is ignored: this file already defines a routine with that name."
                               : $"« {r.Nom} » de « {fichier} » est ignorée : une routine de ce nom existe déjà.", null));
                        continue;
                    }
                    prog.Routines.Add(r);
                }
            }
        }

        /// <summary>Analyse puis exécute avec des entrées fournies à l'avance ; renvoie la sortie (tests, outils).</summary>
        public static string ExecuterTexte(string code, params string[] entrees) => ExecuterDansDossier(code, null, entrees);

        /// <summary>
        /// Version 5 : exécute l'algorithme comme s'il était enregistré dans <paramref name="dossier"/> :
        /// « Importer » et les fonctions de fichiers (LireFichier…) y cherchent leurs fichiers.
        /// </summary>
        public static string ExecuterDansDossier(string code, string dossier, params string[] entrees)
        {
            var r = Analyser(code, dossier == null ? null : System.IO.Path.Combine(dossier, "algorithme.agc"));
            if (!r.Reussi) throw new ErreurAlgo(r.Erreurs.First());
            var es = new EntreeSortieMemoire(entrees);
            new MoteurExecution(r.Programme, es) { DossierFichiers = dossier }.Executer();
            return es.Sortie.ToString();
        }
    }
}
