using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    public interface IErrorWriter : IOutputWriter
    {
        bool HasErrors { get; }
        void ClearErrors();
    }
}
