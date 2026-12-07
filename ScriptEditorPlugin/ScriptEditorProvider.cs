using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using PluginApi;

namespace ScriptEditorPlugin
{
    internal class ScriptEditorProvider : IEditorProvider
    {
        private readonly IHost host;

        public string Id => "plankton.script-editor.window";
        public string Name => "Script Editor";
        public int Priority => 100;

        
        public ScriptEditorProvider(IHost host)
        {
            this.host = host;
        }
        
        public bool CanOpen(EditorTarget target)
        {
            return (target.Value is AssetInfo asset) && CanDisplayAsset(asset);
        }

        private bool CanDisplayAsset(AssetInfo asset)
        {
            return asset.Entry.wmlTypeID == wmlTypeID.Script;
        }

        public IEditor CreateEditor(
        EditorTarget? initialTarget = null)
        {
            return new ScriptEditorInstance(host, initialTarget);
        }

    }
}
