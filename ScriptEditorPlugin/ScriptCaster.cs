using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ScriptEditorPlugin.ScriptInterface;

namespace ScriptEditorPlugin
{
    internal static class ScriptCaster
    {
        public static IScript? Cast(HoArchive.TOCEntry entry)
        {
            if (entry.entity is SB09WiiAsset.Script) return new SB09Wii.Script(entry);

            return null;
        }
    }
}
