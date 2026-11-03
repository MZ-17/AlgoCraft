using System;
using System.Collections.Generic;

namespace AlgoCraft_version_2._0
{
    public class Procedure
    {
        public string Nom;
        public string[] Parametres;
        public string[] ParamTypes; // <-- ajouté
        public string[] Corps;

        public Procedure(string nom, string[] parametres, string[] paramTypes, string[] corps)
        {
            Nom = nom;
            Parametres = parametres;
            ParamTypes = paramTypes; // initialisation
            Corps = corps;
        }
    }

}
