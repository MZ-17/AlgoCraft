using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Regles
{
    public abstract class RegleTraduction
    {
        public abstract string Nom { get; }
        public abstract bool EstApplicable(string ligne, ContexteTraduction contexte);
        public abstract string Appliquer(string ligne, ContexteTraduction contexte);
        public virtual int Priorite => 10;
    }
}
