using System;

namespace Models
{
    public class Suggestion
    {
        public int Id { get; set; }
        public string Mot { get; set; }
        public string Categorie { get; set; }
        public string Description { get; set; }
        public string Syntaxe { get; set; }
        public string SqueletteCode { get; set; } // Nouveau
        public bool EstFonction { get; set; } // Nouveau
        public string Parametres { get; set; } // Nouveau

        public Suggestion() { }

        public Suggestion(string mot, string categorie, string description = "", string syntaxe = "",
                        string squeletteCode = "", bool estFonction = false, string parametres = "")
        {
            Mot = mot;
            Categorie = categorie;
            Description = description;
            Syntaxe = syntaxe;
            SqueletteCode = squeletteCode;
            EstFonction = estFonction;
            Parametres = parametres;
        }

        public override string ToString()
        {
            return $"{Mot} - {Description}";
        }
    }
}