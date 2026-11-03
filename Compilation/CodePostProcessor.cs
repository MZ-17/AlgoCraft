using System;

namespace Compilation
{
    public static class CodePostProcessor
    {
        // Public wrapper to expose internal FunctionMapper.PostProcessGeneratedCode
        public static string PostProcess(string code, string langage)
        {
            return FunctionMapper.PostProcessGeneratedCode(code, langage);
        }
    }
}
