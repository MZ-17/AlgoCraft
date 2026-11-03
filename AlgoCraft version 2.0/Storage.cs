using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace algocraft_DAL
{
    public class Storage
    {
        public void SauvegarderCode(string chemin, string code)
        {
            File.WriteAllText(chemin, code);
        }

        public string ChargerCode(string chemin)
        {
            return File.ReadAllText(chemin);
        }
    }
}
