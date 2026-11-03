// AlgoCraft.Core/Interpreters/BaseInterpreter.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace AlgoCraft_version_2._0
{
    public abstract class BaseInterpreter : IDisposable
    {
        protected readonly IOutputWriter _console;
        protected readonly IErrorWriter _errors;
        protected readonly IInputReader _inputReader;
        protected readonly ExecutionContext _context;
        protected readonly CultureInfo _culture;

        private bool _disposed = false;
        private const int MAX_RECURSION_DEPTH = 1000;
        private int _currentRecursionDepth = 0;

        protected BaseInterpreter(IOutputWriter console, IErrorWriter errors, IInputReader inputReader = null)
        {
            _console = console ?? throw new ArgumentNullException(nameof(console));
            _errors = errors ?? throw new ArgumentNullException(nameof(errors));
            _inputReader = inputReader ?? new ConsoleInputReader();
            _context = new ExecutionContext();
            _culture = CultureInfo.InvariantCulture;
        }

        public abstract ExecutionResult Execute(string code);

        protected void EnterRecursion()
        {
            _currentRecursionDepth++;
            if (_currentRecursionDepth > MAX_RECURSION_DEPTH)
            {
                throw new InvalidOperationException($"Recursion depth exceeded ({MAX_RECURSION_DEPTH})");
            }
        }

        protected void ExitRecursion()
        {
            _currentRecursionDepth = Math.Max(0, _currentRecursionDepth - 1);
        }

        protected void PushVariableScope()
        {
            var currentScope = new Dictionary<string, Variable>(_context.Variables);
            _context.VariableScopes.Push(currentScope);
        }

        protected void PopVariableScope()
        {
            if (_context.VariableScopes.Count > 0)
            {
                _context.Variables = _context.VariableScopes.Pop();
            }
        }

        protected virtual void ValidateExpression(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new AlgoSyntaxException("Expression vide");

            // Protection contre les injections
            var dangerousPatterns = new[]
            {
                @"System\.",
                @"Environment\.",
                @"File\.",
                @"Process\.",
                @"Threading\.",
                @"Reflection\."
            };

            foreach (var pattern in dangerousPatterns)
            {
                if (Regex.IsMatch(expression, pattern, RegexOptions.IgnoreCase))
                    throw new System.Security.SecurityException($"Motif interdit détecté dans l'expression : {pattern}");
            }
        }

        public virtual void Clear()
        {
            _console.Clear();
            _errors.Clear();
            _context.Variables.Clear();
            _context.Structures.Clear();
            _context.Functions.Clear();
            _context.Procedures.Clear();
            _context.VariableScopes.Clear();
            _context.ReturnStack.Clear();
            _currentRecursionDepth = 0;
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    Clear();
                }
                _disposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }

    public class ExecutionResult
    {
        public bool Success { get; set; }
        public string Output { get; set; }
        public string Errors { get; set; }
        public TimeSpan ExecutionTime { get; set; }
        public Dictionary<string, object> Variables { get; set; } = new Dictionary<string, object>();
    }
}