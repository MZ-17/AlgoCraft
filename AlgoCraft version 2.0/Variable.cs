using System;
using System.Collections.Generic;
using System.Linq;

namespace AlgoCraft_version_2._0
{
    public class Variable
    {
        public string Nom { get; set; }
        public string Type { get; set; }
        public object Valeur { get; set; }
        public int Taille { get; set; } = -1;
        public int Taille2 { get; set; } = -1; // Deuxième dimension
        public int Taille3 { get; set; } = -1; // Troisième dimension
        public object[] TableauValeurs { get; set; }
        public object[,] Tableau2DValeurs { get; set; } // Nouveau pour 2D
        public object[,,] Tableau3DValeurs { get; set; } // Nouveau pour 3D
        public Dictionary<string, object> ChampsStructure { get; set; }

        public bool EstTableau => Taille > 0;
        public bool EstTableau2D => Taille > 0 && Taille2 > 0 && Taille3 <= 0;
        public bool EstTableau3D => Taille > 0 && Taille2 > 0 && Taille3 > 0;
        public bool EstStructure => !EstTableau && !EstTableau2D && (Type == "structure" || !EstTypePrimitif(Type));

        public Variable(string nom, string type, object valeur = null, int taille = -1, int taille2 = -1, int taille3 = -1)
        {
            Nom = nom;
            Type = type;
            Valeur = valeur;
            Taille = taille;
            Taille2 = taille2;
            Taille3 = taille3;
            ChampsStructure = new Dictionary<string, object>();

            // Initialisation tableau 1D
            if (taille > 0 && taille2 <= 0 && taille3 <= 0)
            {
                TableauValeurs = new object[taille];
                for (int i = 0; i < taille; i++)
                {
                    TableauValeurs[i] = GetValeurParDefaut(type);
                }
            }
            // Initialisation tableau 2D
            else if (taille > 0 && taille2 > 0 && taille3 <= 0)
            {
                Tableau2DValeurs = new object[taille, taille2];
                for (int i = 0; i < taille; i++)
                {
                    for (int j = 0; j < taille2; j++)
                    {
                        Tableau2DValeurs[i, j] = GetValeurParDefaut(type);
                    }
                }
            }
            // Initialisation tableau 3D
            else if (taille > 0 && taille2 > 0 && taille3 > 0)
            {
                Tableau3DValeurs = new object[taille, taille2, taille3];
                for (int i = 0; i < taille; i++)
                {
                    for (int j = 0; j < taille2; j++)
                    {
                        for (int k = 0; k < taille3; k++)
                        {
                            Tableau3DValeurs[i, j, k] = GetValeurParDefaut(type);
                        }
                    }
                }
            }
        }

        private object GetValeurParDefaut(string type)
        {
            switch (type.ToLower())
            {
                case "entier": return 0;
                case "reel": return 0.0;
                case "chaine": return "";
                case "booleen": return false;
                default: return null;
            }
        }

        private bool EstTypePrimitif(string type)
        {
            var typesPrimitifs = new[] { "entier", "reel", "chaine", "booleen" };
            return typesPrimitifs.Contains(type.ToLower());
        }

        // Méthodes pour tableaux 1D
        public void SetValeurTableau(int index, object valeur)
        {
            if (TableauValeurs != null && index >= 0 && index < Taille)
            {
                TableauValeurs[index] = ConvertirTypeTableau(valeur, Type);
                return;
            }
            throw HorsLimites($"[{index}]", $"{Taille}");
        }

        public object GetValeurTableau(int index)
        {
            if (TableauValeurs != null && index >= 0 && index < Taille)
            {
                return TableauValeurs[index];
            }
            throw HorsLimites($"[{index}]", $"{Taille}");
        }

        // Méthodes pour tableaux 2D
        public void SetValeurTableau2D(int index1, int index2, object valeur)
        {
            if (EstTableau2D && index1 >= 0 && index1 < Taille && index2 >= 0 && index2 < Taille2)
            {
                Tableau2DValeurs[index1, index2] = ConvertirTypeTableau(valeur, Type);
                return;
            }
            throw HorsLimites($"[{index1}, {index2}]", $"{Taille} x {Taille2}");
        }

        public object GetValeurTableau2D(int index1, int index2)
        {
            if (EstTableau2D && index1 >= 0 && index1 < Taille && index2 >= 0 && index2 < Taille2)
            {
                return Tableau2DValeurs[index1, index2];
            }
            throw HorsLimites($"[{index1}, {index2}]", $"{Taille} x {Taille2}");
        }

        // Méthodes pour tableaux 3D
        public void SetValeurTableau3D(int index1, int index2, int index3, object valeur)
        {
            if (EstTableau3D && index1 >= 0 && index1 < Taille && index2 >= 0 && index2 < Taille2 && index3 >= 0 && index3 < Taille3)
            {
                Tableau3DValeurs[index1, index2, index3] = ConvertirTypeTableau(valeur, Type);
                return;
            }
            throw HorsLimites($"[{index1}, {index2}, {index3}]", $"{Taille} x {Taille2} x {Taille3}");
        }

        public object GetValeurTableau3D(int index1, int index2, int index3)
        {
            if (EstTableau3D && index1 >= 0 && index1 < Taille && index2 >= 0 && index2 < Taille2 && index3 >= 0 && index3 < Taille3)
            {
                return Tableau3DValeurs[index1, index2, index3];
            }
            throw HorsLimites($"[{index1}, {index2}, {index3}]", $"{Taille} x {Taille2} x {Taille3}");
        }

        private Exception HorsLimites(string indices, string taille)
        {
            if (TableauValeurs == null && Tableau2DValeurs == null && Tableau3DValeurs == null)
                return new Exception($"'{Nom}' n'est pas un tableau (ou sa taille n'est pas encore connue).");
            return new Exception($"Indice {indices} hors limites pour le tableau '{Nom}' (taille {taille}, indices à partir de 0).");
        }

        private object ConvertirTypeTableau(object valeur, string type)
        {
            try
            {
                switch (type.ToLower())
                {
                    case "entier":
                        return (int)Math.Truncate(EvaluateurExpression.EnNombre(valeur));
                    case "reel":
                        return EvaluateurExpression.EnNombre(valeur);
                    case "chaine":
                        return EvaluateurExpression.Formater(valeur);
                    case "booleen":
                        return EvaluateurExpression.EnBooleen(valeur);
                    default:
                        return valeur;
                }
            }
            catch
            {
                throw new Exception($"Impossible de convertir '{valeur}' en {type}");
            }
        }

        public void DefinirValeurChamp(string nomChamp, object valeur)
        {
            if (EstStructure)
                ChampsStructure[nomChamp] = valeur;
        }

        public object ObtenirValeurChamp(string nomChamp)
        {
            return EstStructure && ChampsStructure.ContainsKey(nomChamp)
                ? ChampsStructure[nomChamp]
                : null;
        }
    }
}