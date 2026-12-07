
using ScriptEditorPlugin.ScriptInterface;

namespace ScriptEditorPlugin.SB09Wii
{
    internal class ScriptEntry : IScriptEntry
    {
        public SB09WiiAsset.ScriptEntry entry;

        public float delay { get { return entry.delay; } set { entry.delay = value; } }
        public ulong targetID { get { return entry.dstAsset; } set { entry.dstAsset = value; } }
        public Asset.Event type { get { return entry.dstEvent.type; } set { entry.dstEvent.type = value; } }
        public List<byte> args { get { return entry.dstEvent.args; } set { entry.dstEvent.args = value; } }

        public ScriptEntry(SB09WiiAsset.ScriptEntry entry) {
            this.entry = entry;
        }
    }
}
