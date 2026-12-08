using System;
using System.Collections;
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

            var extractItem = new ToolStripMenuItem("Extract Asset");
            extractItem.Click += (sender, e) => ExtractAsset(getAsset);

            strip.Items.Add(referencesItem);
            strip.Items.Add(openInItem);
            strip.Items.Add(extractItem);
        }

        public static void ExtractAsset(Func<AssetInfo?> getAsset)
        {
            AssetInfo? asset = getAsset();
            if (asset == null) return;

            using (var dialog = new SaveFileDialog())
            {
                dialog.FileName = asset.Archive.GetName(asset.Entry.uidSelf);
                dialog.Filter = "All Files|*.*";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    System.IO.File.WriteAllBytes(dialog.FileName, asset.Entry.data.ToArray());
                }
            }
        }
    }
}
