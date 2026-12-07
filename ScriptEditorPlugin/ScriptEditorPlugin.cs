using PluginApi;

namespace ScriptEditorPlugin
{
    public class ScriptEditorPlugin : IPlugin
    {
        private ScriptEditorProvider provider = null!;
        public string Id => "plankton.script-editor-plugin";
        public string Name => "Script Editor";
        public string Description => "Gives the user a script editor for script assets. Currently only supports SB09Wii.";


        public void Initialize(IHost host)
        {
            provider = new ScriptEditorProvider(host);
            host.Editors.RegisterProvider(provider);

            host.Commands.Register(new CommandDefinition(
                "plankton.script-editor.open",
                "Script Editor",
                _ => { host.Editors.Open(provider); }
                ));

            host.UI.AddCommand(
                "plankton.main.view",
                "plankton.script-editor.open");

            //host.UI.AddCommand("plankton.main.view", "plankton.hex-editor.open");

        }
    }
}
