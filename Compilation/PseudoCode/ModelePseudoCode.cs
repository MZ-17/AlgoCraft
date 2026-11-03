using System.Collections.Generic;

namespace Compilation.PseudoCode
{
    // Arbre syntaxique d'un algorithme, produit par AnalyseurPseudoCode et lu par les générateurs.

    public sealed class Programme
    {
        public string Nom = "Programme";
        public readonly List<StructureDef> Structures = new List<StructureDef>();
        public readonly List<Declaration> Variables = new List<Declaration>();
        public readonly List<Routine> Routines = new List<Routine>();
        public readonly List<Instruction> Corps = new List<Instruction>();
    }

    public sealed class StructureDef
    {
        public string Nom;
        public readonly List<Declaration> Champs = new List<Declaration>();
    }

    /// <summary>Déclaration d'une variable : type de base (entier, reel, chaine, booleen ou structure) et dimensions éventuelles.</summary>
    public sealed class Declaration
    {
        public string Nom;
        public string Type;
        public readonly List<Expression> Dimensions = new List<Expression>();
        public bool EstTableau => Dimensions.Count > 0;
    }

    public sealed class Parametre
    {
        public string Nom;
        public string Type;
        public bool ParReference;   // modifié dans une procédure : la valeur est recopiée chez l'appelant
    }

    /// <summary>Fonction (TypeRetour non nul) ou procédure.</summary>
    public sealed class Routine
    {
        public string Nom;
        public string TypeRetour;
        public readonly List<Parametre> Parametres = new List<Parametre>();
        public readonly List<Declaration> Locales = new List<Declaration>();
        public readonly List<Instruction> Corps = new List<Instruction>();
        public bool EstFonction => TypeRetour != null;
    }

    public abstract class Instruction { public int Ligne; }

    public sealed class Affectation : Instruction { public Expression Cible, Valeur; }
    public sealed class Ecriture : Instruction { public readonly List<Expression> Elements = new List<Expression>(); }
    public sealed class Lecture : Instruction { public readonly List<Expression> Cibles = new List<Expression>(); }
    public sealed class Retour : Instruction { public Expression Valeur; }
    public sealed class AppelInstruction : Instruction { public AppelExpr Appel; }
    public sealed class Commentaire : Instruction { public string Texte; }

    public sealed class Si : Instruction
    {
        public readonly List<KeyValuePair<Expression, List<Instruction>>> Branches = new List<KeyValuePair<Expression, List<Instruction>>>();
        public List<Instruction> Sinon;
    }

    public sealed class Pour : Instruction
    {
        public string Variable;
        public Expression Debut, Fin, Pas;   // Pas nul = 1, ou -1 si l'on compte vers le bas
        public bool Descendant;
        public readonly List<Instruction> Corps = new List<Instruction>();
    }

    public sealed class TantQue : Instruction
    {
        public Expression Condition;
        public readonly List<Instruction> Corps = new List<Instruction>();
    }

    public sealed class Repeter : Instruction
    {
        public Expression Condition;   // condition d'arrêt (Jusqua)
        public readonly List<Instruction> Corps = new List<Instruction>();
    }

    // ── Expressions ──────────────────────────────────────────────────────────

    public abstract class Expression { }

    public sealed class Litteral : Expression
    {
        public object Valeur;   // double, string ou bool
        public string Texte;    // écriture d'origine pour les nombres
    }

    public sealed class VariableExpr : Expression { public string Nom; }

    public sealed class IndexExpr : Expression
    {
        public string Nom;
        public readonly List<Expression> Indices = new List<Expression>();
    }

    public sealed class ChampExpr : Expression
    {
        public string Variable;
        public string Champ;
    }

    public sealed class AppelExpr : Expression
    {
        public string Nom;
        public readonly List<Expression> Arguments = new List<Expression>();
    }

    public sealed class UnaireExpr : Expression
    {
        public string Operateur;   // "-" ou "NON"
        public Expression Operande;
    }

    public sealed class BinaireExpr : Expression
    {
        // + - * / DIV MOD ^ = <> < > <= >= ET OU
        public string Operateur;
        public Expression Gauche, Droite;
    }
}
