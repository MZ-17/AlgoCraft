using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    // Exception spécifique à l'analyseur syntaxique renommée pour éviter
    // les collisions avec d'autres définitions portant le même nom.
    public class AlgoSyntaxException : Exception
    {
        public AlgoSyntaxException() { }
        public AlgoSyntaxException(string message) : base(message) { }
    }
}
