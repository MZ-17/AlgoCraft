using System;
using System.Collections.Generic;
using System.Text;

namespace AlgoCraft_version_2._0
{
    // Interfaces minimales pour permettre la compilation des composants de base
    public interface IOutputWriter { void Clear(); void AppendText(string text); }
    public interface IErrorWriter { void Clear(); void AppendText(string text); }
    public interface IInputReader { string ReadLine(); }

    public class ConsoleInputReader : IInputReader { public string ReadLine() => System.Console.ReadLine(); }

    // Stubs légers pour les types utilisés par BaseInterpreter
    public class Variable { }
    public class Structure { }
    public class Fonction { }
    public class Procedure { }

    public class ExecutionContext
    {
        public Dictionary<string, Variable> Variables { get; set; } = new Dictionary<string, Variable>();
        public Dictionary<string, Structure> Structures { get; set; } = new Dictionary<string, Structure>();
        public Dictionary<string, Fonction> Functions { get; set; } = new Dictionary<string, Fonction>();
        public Dictionary<string, Procedure> Procedures { get; set; } = new Dictionary<string, Procedure>();
        public Stack<Dictionary<string, Variable>> VariableScopes { get; set; } = new Stack<Dictionary<string, Variable>>();
        public Stack<object> ReturnStack { get; set; } = new Stack<object>();
    }

    // Exception locale pour l'interpréteur de base
    public class AlgoSyntaxException : Exception
    {
        public AlgoSyntaxException() { }
        public AlgoSyntaxException(string message) : base(message) { }
    }
}
