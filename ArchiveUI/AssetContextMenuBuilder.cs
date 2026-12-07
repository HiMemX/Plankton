using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using PluginApi;

namespace ArchiveUI
{
    public static class AssetContextMenuBuilder
    {
        public static void AddToMenuStrip(ContextMenuStrip strip, IHost host, Func<AssetInfo?> getAsset)
        {
            var openInItem = new OpenInToolStripMenuItem(
                host.Editors,
                () =>
                {
                    AssetInfo? asset = getAsset();

                    return asset == null
                        ? null
                        : new EditorTarget(asset);
                });

            var referencesItem = new ReferencesToolStripMenuItem(
                host,
                getAsset
                );

            strip.Items.Add(referencesItem);
            strip.Items.Add(openInItem);
        }
    }
}
