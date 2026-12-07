using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using ScriptEditorPlugin.ScriptInterface;

namespace ScriptEditorPlugin.SB09Wii
{
    internal class Script : IScript
    {
        private TOCEntry entry;
        private SB09WiiAsset.Script script;

        public IEnumerable<IScriptEntry> entries{
            get { return GetEntries(); }
        }

        public event EventHandler ListChanged;

        public Script(TOCEntry entry) {
            this.entry = entry;
            this.script = entry.entity as SB09WiiAsset.Script;
        }

        private List<ScriptEntry> GetEntries()
        {
            return script._ScriptList.Select(k => new ScriptEntry(k)).ToList();
        }

        public void New()
        {
            script._ScriptList.Add(new SB09WiiAsset.ScriptEntry());

            script.eventCount++;

            for (int i = 0; i < script.eventCount; i++)
            {
                script._ScriptList[i].dstEvent.v += 0x20;
            }

            ListChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Remove(int index)
        {
            script._ScriptList.RemoveAt(index);

            script.eventCount--;

            for (int i = 0; i < script.eventCount; i++)
            {
                script._ScriptList[i].dstEvent.v -= 0x20;
            }


            ListChanged?.Invoke(this, EventArgs.Empty);
        }


    }
}
