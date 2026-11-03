using System;
using System.Collections.Generic;

namespace AlgoCraft_version_2._0
{
    public class Structure
    {
        public string Nom { get; set; }
        public Dictionary<string, string> Champs { get; set; } // NomChamp -> Type

        public Structure(string nom)
        {
            Nom = nom;
            Champs = new Dictionary<string, string>();
        }

        public void AjouterChamp(string nomChamp, string type)
        {
            Champs[nomChamp] = type;
        }
    }
}