using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    public interface IOutputWriter
    {
        void Write(string text);
        void WriteLine(string text);
        void Clear();
        string GetOutput();
    }
}
