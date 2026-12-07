using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Asset;

namespace ScriptEditorPlugin.ScriptInterface
{
    internal interface IScriptEntry
    {
        public float delay { get; set; }
        public ulong targetID { get; set; }
        public Event type { get; set; }
        public List<byte> args { get; set; }
    }
}
