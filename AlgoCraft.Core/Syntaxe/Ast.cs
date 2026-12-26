using System.Collections.Generic;
using System.Linq;
using AlgoCraft.Core.Diagnostics;
using AlgoCraft.Core.Semantique;

namespace AlgoCraft.Core.Syntaxe
{
    // Arbre syntaxique d'un algorithme.
    // Produit par AnalyseurSyntaxique, complété (types, symboles) par AnalyseurSemantique,
    // puis lu par MoteurExecution (exécution) et par les générateurs de code (traductions).

    public abstract class Noeud
    {
        public Position Position;
    }

    // ── Types ────────────────────────────────────────────────────────────────

    public enum GenreType { Entier, Reel, Chaine, Booleen, Tableau, Structure, Vide, Erreur }

    public sealed class TypeAlgo
    {
        public GenreType Genre { get; private set; }
        /// <summary>Tableau : type des cases.</summary>
        public TypeAlgo Element { get; private set; }
        /// <summary>Tableau : expressions de taille (vides pour un paramètre « tableau de entier »).</summary>
        public List<Expression> Dimensions { get; private set; }
        public int NbDimensions { get; private set; }
        /// <summary>Structure : nom écrit par l'utilisateur, puis définition résolue par l'analyse sémantique.</summary>
        public string NomStructure { get; private set; }
        public StructureDef Structure { get; internal set; }

        private TypeAlgo(GenreType g) { Genre = g; }

        public static readonly TypeAlgo Entier = new TypeAlgo(GenreType.Entier);
        public static readonly TypeAlgo Reel = new TypeAlgo(GenreType.Reel);
        public static readonly TypeAlgo Chaine = new TypeAlgo(GenreType.Chaine);
        public static readonly TypeAlgo Booleen = new TypeAlgo(GenreType.Booleen);
        public static readonly TypeAlgo Vide = new TypeAlgo(GenreType.Vide);
        public static readonly TypeAlgo Erreur = new TypeAlgo(GenreType.Erreur);

        public static TypeAlgo Tableau(TypeAlgo element, List<Expression> dimensions, int nbDimensions) =>
            new TypeAlgo(GenreType.Tableau) { Element = element, Dimensions = dimensions ?? new List<Expression>(), NbDimensions = nbDimensions };

        /// <summary>
        /// Version 5 — liste : tableau à une dimension dont la taille change pendant l'exécution
        /// (Ajouter, Supprimer, Empiler, Depiler, Enfiler, Defiler…). Elle s'indexe comme un tableau (l[i], à partir de 0),
        /// se parcourt avec Pour Chaque, et Longueur(l) donne toujours son nombre d'éléments.
        /// </summary>
        public static TypeAlgo Liste(TypeAlgo element) =>
            new TypeAlgo(GenreType.Tableau) { Element = element, Dimensions = new List<Expression>(), NbDimensions = 1, EstListe = true };

        /// <summary>Tableau déclaré sans taille : elle est déduite de ses valeurs initiales.</summary>
        internal void FixerTailles(int[] tailles, Position p)
        {
            foreach (int n in tailles) Dimensions.Add(new Litteral { Valeur = n, Texte = n.ToString(), Position = p });
            NbDimensions = tailles.Length;
        }

        /// <summary>Liste (taille variable) plutôt que tableau de taille fixe.</summary>
        public bool EstListe { get; private set; }

        public static TypeAlgo DeStructure(string nom, Position position) => new TypeAlgo(GenreType.Structure) { NomStructure = nom, Position = position };

        /// <summary>Endroit où le nom de structure est écrit (pour les messages d'erreur).</summary>
        public Position Position { get; private set; }

        public bool EstNumerique => Genre == GenreType.Entier || Genre == GenreType.Reel;
        public bool EstScalaire => Genre == GenreType.Entier || Genre == GenreType.Reel || Genre == GenreType.Chaine || Genre == GenreType.Booleen;
        public bool EstTableau => Genre == GenreType.Tableau;
        public bool EstStructure => Genre == GenreType.Structure;
        public bool EstErreur => Genre == GenreType.Erreur;
        /// <summary>Tableau dont toutes les tailles sont des nombres écrits en dur.</summary>
        public bool TaillesConstantes => EstTableau && Dimensions.Count == NbDimensions && Dimensions.All(d => d is Litteral);

        public bool MemeType(TypeAlgo autre)
        {
            if (autre == null || Genre != autre.Genre) return false;
            if (Genre == GenreType.Tableau) return EstListe == autre.EstListe && NbDimensions == autre.NbDimensions && Element.MemeType(autre.Element);
            if (Genre == GenreType.Structure) return Structure != null && Structure == autre.Structure;
            return true;
        }

        public override string ToString() => Genre switch
        {
            GenreType.Entier => "entier",
            GenreType.Reel => "reel",
            GenreType.Chaine => "chaine",
            GenreType.Booleen => "booleen",
            GenreType.Tableau => EstListe ? $"liste de {Element}" : $"tableau{(NbDimensions > 1 ? " " + NbDimensions + "D" : "")} de {Element}",
            GenreType.Structure => Structure?.Nom ?? NomStructure,
            GenreType.Vide => "rien",
            _ => "?"
        };
    }

    // ── Programme et déclarations ───────────────────────────────────────────

    public sealed class Programme : Noeud
    {
        public string Nom = "Algorithme";
        public string Source;
        public readonly List<StructureDef> Structures = new List<StructureDef>();
        public readonly List<Constante> Constantes = new List<Constante>();
        public readonly List<Declaration> Variables = new List<Declaration>();
        public readonly List<Routine> Routines = new List<Routine>();
        public Bloc Corps = new Bloc();
        /// <summary>Version 5 — fichiers importés (« Importer "outils.agc" »), dans l'ordre d'écriture.</summary>
        public readonly List<Importation> Importations = new List<Importation>();
        /// <summary>Commentaires du source, dans l'ordre (repris dans le code traduit).</summary>
        public readonly List<Commentaire> Commentaires = new List<Commentaire>();

        /// <summary>Rempli par l'analyse sémantique : variables globales (dans l'ordre des emplacements).</summary>
        public readonly List<Symbole> Globales = new List<Symbole>();
        /// <summary>Rempli par l'analyse sémantique : fonctions intégrées utilisées (pour les générateurs).</summary>
        public readonly HashSet<string> FonctionsUtilisees = new HashSet<string>();
    }

    public sealed class StructureDef : Noeud
    {
        public string Nom;
        public readonly List<Declaration> Champs = new List<Declaration>();
        public int IndexChamp(string nom) => Champs.FindIndex(c => string.Equals(c.Nom, nom, System.StringComparison.OrdinalIgnoreCase));
    }

    public sealed class Declaration : Noeud
    {
        public string Nom;
        public TypeAlgo Type;
        /// <summary>Variable créée automatiquement (compteur de boucle Pour non déclaré).</summary>
        public bool Implicite;
        /// <summary>Compteur caché créé par AlgoCraft pour « Pour Chaque » ou « Répéter n Fois » (l'élève ne l'a pas écrit).</summary>
        public bool Cache;
        public Symbole Symbole;
    }

    public sealed class Constante : Noeud
    {
        public string Nom;
        public Expression Valeur;
        public Symbole Symbole;
    }

    /// <summary>
    /// Mode de transmission d'un paramètre, comme dans les cours d'algorithmique :
    /// <list type="bullet">
    /// <item><b>Entrée</b> (E, par défaut) : passage <b>par valeur</b>. La routine travaille sur une copie ;
    /// l'appelant n'est jamais modifié, même pour un tableau ou une structure.</item>
    /// <item><b>Sortie</b> (S) : passage <b>par référence</b> ; la routine fournit une valeur à l'appelant.</item>
    /// <item><b>Entrée/Sortie</b> (E/S, var, ref) : passage <b>par référence</b> ; la routine lit et modifie
    /// directement la variable de l'appelant.</item>
    /// </list>
    /// </summary>
    public enum ModePassage { Entree, Sortie, EntreeSortie }

    public sealed class Parametre : Noeud
    {
        public string Nom;
        public TypeAlgo Type;
        public Symbole Symbole;
        /// <summary>Mode écrit dans l'en-tête (Entrée par défaut).</summary>
        public ModePassage Mode = ModePassage.Entree;
        /// <summary>Vrai si le mode a été écrit explicitement (« E », « S », « E/S », « var »…).</summary>
        public bool ModeExplicite;
        /// <summary>Passage par référence (modes S et E/S) : la routine agit directement sur la variable de l'appelant.</summary>
        public bool ParReference
        {
            get => Mode != ModePassage.Entree;
            set => Mode = value ? (Mode == ModePassage.Entree ? ModePassage.EntreeSortie : Mode) : ModePassage.Entree;
        }
        /// <summary>Compatibilité : vrai si le passage par référence est écrit dans l'en-tête.</summary>
        public bool ReferenceExplicite { get => ModeExplicite && ParReference; set { if (value) { ModeExplicite = true; ParReference = true; } } }
        /// <summary>Rempli par l'analyse sémantique : la routine modifie ce paramètre (affectation, Lire, compteur,
        /// ou passage à un paramètre S / E/S d'une autre routine).</summary>
        public bool Modifie;
        /// <summary>Libellé du mode pour l'affichage : « E », « S » ou « E/S ».</summary>
        public string LibelleMode => Mode switch { ModePassage.Sortie => "S", ModePassage.EntreeSortie => "E/S", _ => "E" };
    }

    /// <summary>Fonction (TypeRetour non nul) ou procédure.</summary>
    /// <summary>Version 5 — « Importer "outils.agc" » : les fonctions, procédures, structures et constantes de ce fichier
    /// deviennent utilisables comme si elles étaient écrites ici.</summary>
    public sealed class Importation : Noeud
    {
        public string Chemin;
    }

    public sealed class Routine : Noeud
    {
        public string Nom;
        /// <summary>Version 5 — fichier d'origine pour une routine importée (null : écrite dans ce fichier).</summary>
        public string FichierOrigine;
        public TypeAlgo TypeRetour;
        public readonly List<Parametre> Parametres = new List<Parametre>();
        public readonly List<Declaration> Locales = new List<Declaration>();
        public Bloc Corps = new Bloc();
        public bool EstFonction => TypeRetour != null;

        /// <summary>Rempli par l'analyse sémantique : paramètres puis variables locales (emplacements de la pile).</summary>
        public readonly List<Symbole> Symboles = new List<Symbole>();
        /// <summary>Variables globales modifiées par cette routine (utile pour « global » en Python).</summary>
        public readonly HashSet<Symbole> GlobalesModifiees = new HashSet<Symbole>();
        /// <summary>Version 5 — paramètres (listes) modifiés par Ajouter, Empiler, Depiler…</summary>
        public readonly HashSet<Symbole> ParametresModifiesParIntegrees = new HashSet<Symbole>();
    }

    // ── Instructions ─────────────────────────────────────────────────────────

    public abstract class Instruction : Noeud { }

    public sealed class Bloc : Instruction
    {
        public readonly List<Instruction> Instructions = new List<Instruction>();
        /// <summary>Ligne de l'en-tête qui ouvre le bloc (Si, Pour, Fonction…) et ligne du mot qui le ferme :
        /// sert à replacer les commentaires dans le code traduit.</summary>
        public int LigneDebut, LigneFin = int.MaxValue;
    }

    /// <summary>Commentaire du pseudo-code (// …, # …, /* … */), conservé pour la traduction dans les autres langages.</summary>
    public sealed class Commentaire
    {
        public int Ligne;
        /// <summary>Texte sans les marques de commentaire.</summary>
        public string Texte;
        /// <summary>Vrai si le commentaire suit une instruction sur la même ligne.</summary>
        public bool FinDeLigne;
    }

    public sealed class Affectation : Instruction
    {
        public Expression Cible, Valeur;
        /// <summary>Valeur donnée dans la déclaration (« x : entier &lt;- 5 ») : l'affectation est placée en tête du corps.</summary>
        public bool DansDeclaration;
    }

    public sealed class Ecriture : Instruction { public readonly List<Expression> Elements = new List<Expression>(); }

    public sealed class Lecture : Instruction { public readonly List<Expression> Cibles = new List<Expression>(); }

    public sealed class Retour : Instruction { public Expression Valeur; }

    public sealed class AppelInstruction : Instruction { public AppelExpr Appel; }

    public sealed class BrancheSi
    {
        public Expression Condition;
        public Bloc Bloc;
        public Position Position;
    }

    public sealed class Si : Instruction
    {
        public readonly List<BrancheSi> Branches = new List<BrancheSi>();
        public Bloc Sinon;
    }

    public sealed class Pour : Instruction
    {
        public VariableExpr Compteur;
        public Expression Debut, Fin;
        /// <summary>Nul si absent : on compte de 1 en 1 vers le haut (ou vers le bas si les deux bornes sont
        /// des nombres écrits en dur et que le début dépasse la fin, ex. « Pour i de 10 à 1 »).</summary>
        public Expression Pas;
        /// <summary>Sens utilisé quand <see cref="Pas"/> est absent : +1 ou -1 (calculé par l'analyse sémantique).</summary>
        public int SensImplicite = 1;
        public Bloc Corps;

        /// <summary>
        /// Forme écrite par l'élève : « pour » (Pour i de … à …), « chaque » (Pour Chaque x Dans t)
        /// ou « fois » (Répéter n Fois). Les deux dernières sont ramenées par l'analyse sémantique à une
        /// boucle Pour ordinaire sur un compteur caché : l'interpréteur et les traducteurs n'ont rien de plus à gérer.
        /// </summary>
        public FormePour Forme = FormePour.Pour;
        /// <summary>« Pour Chaque » : variable qui reçoit chaque élément.</summary>
        public VariableExpr Element;
        /// <summary>« Pour Chaque » : tableau (1 dimension) ou texte parcouru.</summary>
        public Expression Collection;
        /// <summary>« Répéter n Fois » : nombre de tours.</summary>
        public Expression NbFois;
        /// <summary>« Pour Chaque » : affectation « x &lt;- t[compteur] » ajoutée en tête du corps (à masquer dans les affichages).</summary>
        public Affectation AffectationElement;
        /// <summary>Compteur créé par AlgoCraft (Pour Chaque, Répéter n Fois) : l'élève ne l'a pas écrit.</summary>
        public bool CompteurCache => Forme != FormePour.Pour;
        /// <summary>Vrai une fois la forme ramenée à une boucle Pour ordinaire (évite de le refaire).</summary>
        internal bool Prepare;
    }

    public enum FormePour { Pour, Chaque, Fois }

    /// <summary>« Sortir » (quitte la boucle la plus proche) ou « Continuer » (passe directement au tour suivant).</summary>
    public sealed class Interruption : Instruction
    {
        /// <summary>Vrai pour « Continuer », faux pour « Sortir ».</summary>
        public bool Continuer;
        /// <summary>Boucle concernée (Pour, TantQue ou Repeter), résolue par l'analyse sémantique.</summary>
        public Instruction Boucle;
    }

    public sealed class TantQue : Instruction
    {
        public Expression Condition;
        public Bloc Corps;
    }

    public sealed class Repeter : Instruction
    {
        public Bloc Corps;
        /// <summary>Condition d'arrêt (« Jusqu'à »).</summary>
        public Expression Condition;
    }

    // ── Expressions ──────────────────────────────────────────────────────────

    public abstract class Expression : Noeud
    {
        /// <summary>Type calculé par l'analyse sémantique.</summary>
        public TypeAlgo Type;
    }

    public sealed class Litteral : Expression
    {
        /// <summary>int, double, string ou bool.</summary>
        public object Valeur;
        public string Texte;
    }

    public sealed class VariableExpr : Expression
    {
        public string Nom;
        public Symbole Symbole;
    }

    public sealed class IndexExpr : Expression
    {
        public Expression Objet;
        public readonly List<Expression> Indices = new List<Expression>();
    }

    /// <summary>
    /// Valeurs d'un tableau écrites d'un coup : « {1, 2, 3} » ou « {{1, 2}, {3, 4}} » (une paire d'accolades par ligne).
    /// Ne s'utilise qu'à droite de « &lt;- », pour un tableau ou une liste ; le type est celui de la variable.
    /// </summary>
    public sealed class TableauExpr : Expression
    {
        public readonly List<Expression> Elements = new List<Expression>();

        /// <summary>Nombre de valeurs dans chaque dimension ; null si les lignes n'ont pas toutes la même longueur
        /// ou si le nombre de dimensions n'est pas celui demandé.</summary>
        public int[] Tailles(int dimensions)
        {
            var r = new int[dimensions];
            r[0] = Elements.Count;
            if (dimensions == 1) return Elements.Any(e => e is TableauExpr) ? null : r;
            int[] ligne = null;
            foreach (var e in Elements)
            {
                var t = (e as TableauExpr)?.Tailles(dimensions - 1);
                if (t == null || (ligne != null && !ligne.SequenceEqual(t))) return null;
                ligne = t;
            }
            if (ligne == null) return null;
            ligne.CopyTo(r, 1);
            return r;
        }

        /// <summary>Toutes les valeurs avec leurs indices, dans l'ordre.</summary>
        public IEnumerable<(int[] Indices, Expression Valeur)> Cases()
        {
            for (int k = 0; k < Elements.Count; k++)
            {
                if (Elements[k] is TableauExpr t) foreach (var (i, v) in t.Cases()) yield return (i.Prepend(k).ToArray(), v);
                else yield return (new[] { k }, Elements[k]);
            }
        }
    }

    public sealed class ChampExpr : Expression
    {
        public Expression Objet;
        public string Champ;
        /// <summary>Rang du champ dans la structure (résolu par l'analyse sémantique).</summary>
        public int IndexChamp = -1;
    }

    public sealed class AppelExpr : Expression
    {
        public string Nom;
        public readonly List<Expression> Arguments = new List<Expression>();
        /// <summary>Routine de l'utilisateur appelée, ou null pour une fonction intégrée.</summary>
        public Routine Routine;
        public FonctionIntegree Integree;
    }

    public sealed class UnaireExpr : Expression
    {
        /// <summary>« - » ou « non ».</summary>
        public string Operateur;
        public Expression Operande;
    }

    public sealed class BinaireExpr : Expression
    {
        /// <summary>+ - * / div mod ^ &amp; = &lt;&gt; &lt; &gt; &lt;= &gt;= et ou</summary>
        public string Operateur;
        public Expression Gauche, Droite;
    }
}
