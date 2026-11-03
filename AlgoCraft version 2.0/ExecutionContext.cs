using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    public class ExecutionContext
    {
        public Dictionary<string, Variable> Variables { get; } = new Dictionary<string, Variable>();
        public Dictionary<string, Structure> Structures { get; } = new Dictionary<string, Structure>();
        public Dictionary<string, Fonction> Functions { get; } = new Dictionary<string, Fonction>();
        public Dictionary<string, Procedure> Procedures { get; } = new Dictionary<string, Procedure>();

        public Stack<Dictionary<string, Variable>> VariableScopes { get; } = new Stack<Dictionary<string, Variable>>();
        public Stack<object> ReturnStack { get; } = new Stack<object>();
    }

}
