using System;
using System.Collections.Generic;

namespace AlgoCraft_version_2._0
{
    public class Fonction
    {
        public string Nom;
        public string RetourType;
        public string[] Parametres;
        public string[] ParamTypes; // <- ajouté
        public string[] Corps;

        public Fonction(string nom, string retourType, string[] parametres, string[] paramTypes, string[] corps)
        {
            Nom = nom;
            RetourType = retourType;
            Parametres = parametres;
            ParamTypes = paramTypes; // initialisation
            Corps = corps;
        }

        public Fonction(string nom, string retourType, string[] parametres, string[] corps)
        {
            Nom = nom;
            RetourType = retourType;
            Parametres = parametres;
            Corps = corps;
        }
    }

}
