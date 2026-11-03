using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlgoCraft_version_2._0
{
    public interface IInputReader
    {
        string Read(string prompt);
        string ReadWithCancel(string prompt);
    }

}
