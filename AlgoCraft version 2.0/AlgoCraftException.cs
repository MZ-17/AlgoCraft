using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    public abstract class AlgoCraftException : Exception
    {
        public int LineNumber { get; }
        public string SourceCode { get; }
        public ErrorSeverity Severity { get; protected set; }

        protected AlgoCraftException(string message, int lineNumber = -1, string sourceCode = null, Exception inner = null)
            : base(FormatMessage(message, lineNumber), inner)
        {
            LineNumber = lineNumber;
            SourceCode = sourceCode;
            Severity = ErrorSeverity.Error;
        }

        private static string FormatMessage(string message, int lineNumber)
        {
            return lineNumber > 0 ? $"[Ligne {lineNumber}] {message}" : message;
        }
    }
    public enum ErrorSeverity
    {
        Info,
        Warning,
        Error,
        Critical
    }

    // Exceptions spécifiques
    public class SyntaxException : AlgoCraftException
    {
        public SyntaxException(string message, int lineNumber = -1, string sourceCode = null)
            : base($"Erreur de syntaxe : {message}", lineNumber, sourceCode)
        {
        }
    }
    public class UndefinedVariableException : AlgoCraftException
    {
        public string VariableName { get; }

        public UndefinedVariableException(string variableName, int lineNumber = -1)
            : base($"Variable '{variableName}' non déclarée", lineNumber)
        {
            VariableName = variableName;
            Severity = ErrorSeverity.Warning;
        }
    }
    public class TypeMismatchException : AlgoCraftException
    {
        public TypeMismatchException(string expectedType, string actualType, int lineNumber = -1)
            : base($"Type incompatible. Attendu : {expectedType}, Reçu : {actualType}", lineNumber)
        {
        }
    }
    public class SecurityException : AlgoCraftException
    {
        public SecurityException(string message, int lineNumber = -1)
            : base($"Sécurité : {message}", lineNumber, null, null)
        {
            Severity = ErrorSeverity.Critical;
        }
    }
    public class StackOverflowException : AlgoCraftException
    {
        public StackOverflowException(int maxDepth, int lineNumber = -1)
            : base($"Dépassement de pile (profondeur max : {maxDepth})", lineNumber)
        {
            Severity = ErrorSeverity.Critical;
        }
    }
}
