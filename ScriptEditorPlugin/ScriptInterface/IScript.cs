using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScriptEditorPlugin.ScriptInterface
{
    internal interface IScript
    {
        public IEnumerable<IScriptEntry> entries { get; }

        public void New();
        public void Remove(int index);
    }
}
