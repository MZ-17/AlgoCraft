using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
    public class ContexteTraduction
    {
        public Dictionary<string, string> Structures { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> Variables { get; set; } = new Dictionary<string, string>();
        public string LangageCible { get; set; }

        public void AjouterStructure(string nom, string typeLangage)
        {
            Structures[nom] = typeLangage;
        }

        public void AjouterVariable(string nom, string type)
        {
            Variables[nom] = type;
        }
    }
}

