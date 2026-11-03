using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
    public class ResultatTraduction
    {
        public string CodeTraduit { get; set; }
        public string Source { get; set; } // "Local", "IA", "Cache"
        public bool Reussi { get; set; }
        public List<string> Avertissements { get; set; } = new List<string>();
        public TimeSpan Duree { get; set; }
    }
}
