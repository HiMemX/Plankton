using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using PluginApi;

namespace ScriptEditorPlugin
{
    internal class ScriptEditorInstance : IEditor
    {

        private readonly IHost host;
        private readonly ScriptEditorControl control;

        //public ArchiveEditorPreferences preferences = new();

        public string Title { get; set; } = "Script Editor";
        public Icon? Icon => new Icon("Resources/ScriptEditor.ico");
        public Control Control => control;

        private TOCEntry? current;



        public ScriptEditorInstance(IHost host, EditorTarget initialTarget)
        {
            this.host = host;
            //this.preferences = preferences;

            control = new ScriptEditorControl(host) { Dock = DockStyle.Fill };

            host.Archive.Closed += Archive_Opened;
            host.Archive.Opened += Archive_Opened;
            host.Archive.AssetsModified += AssetsModified;
            

            // Occasionally we DO open the editor for something specific.
            if (initialTarget != null)
                Reveal(initialTarget);

            //control.KeyDown += control_KeyDown;
            //control.HexBox.KeyDown += control_KeyDown;

        }


        private void AssetsModified(object? sender, AssetEventArgs e)
        {
            
        }

        public void Archive_Opened(object? sender, ArchiveEventArgs e)
        {

        }

        public bool CanReveal(EditorTarget target)
        {
            if (host.Archive.Current == null)
                return false;

            return target.Value is AssetInfo asset &&
                   CanDisplayAsset(asset);
        }

        public bool CanDisplayAsset(AssetInfo asset)
        {
            return asset.Entry.wmlTypeID == wmlTypeID.Script;
        }

        public void Reveal(EditorTarget target)
        {
            if (target.Value is AssetInfo asset &&
            CanDisplayAsset(asset))
            {
                control.Update(host.Archive.Current, (target.Value as AssetInfo).Entry);
            }
        }

        public void Dispose()
        {
            host.Archive.Opened -= Archive_Opened;
            host.Archive.AssetsModified -= AssetsModified;
            control.Dispose();
        }
    }
}
