using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CSHO;
using HoArchive;
using PluginApi;

namespace ArchiveUI
{
    public sealed class ReferencesToolStripMenuItem : ToolStripMenuItem
    {
        private readonly IHost host;
        private readonly Func<AssetInfo?> getTarget;
        private AssetInfo entry;

        public ReferencesToolStripMenuItem(
        IHost host,
        Func<AssetInfo?> getTarget) : base("Relations...")
        {
            this.host = host;
            this.getTarget = getTarget;

            DropDownOpening += OnDropDownOpening;
        }

        private void OnDropDownOpening(object? sender, EventArgs e)
        {
            DropDownItems.Clear();

            AssetInfo? target = getTarget();

            if (target == null)
            {
                DropDownItems.Add(new ToolStripMenuItem("No asset selected")
                {
                    Enabled = false
                });

                return;
            }
            entry = target;

            AddOptions();
        }

        private void ShowReferences()
        {
            var window = new ReferencesForm(host, entry, ReferenceFormType.REFERENCES);
            window.Show();
        }

        private void ShowReferencedBy()
        {

            var window = new ReferencesForm(host, entry, ReferenceFormType.REFERENCED_BY);
            window.Show();
        }

        private void ShowReferenceTree()
        {
            var window = new ReferenceGraphForm(host, entry);
            window.Show();
        }

        private void AddOptions()
        {
            var providerItem = new ToolStripMenuItem("→ Referencing...");

            providerItem.Click += (_, _) =>
            {
                ShowReferences();
            };

            DropDownItems.Add(providerItem);

            providerItem = new ToolStripMenuItem("← Referenced by...");

            providerItem.Click += (_, _) =>
            {
                ShowReferencedBy();
            };

            DropDownItems.Add(providerItem);

            providerItem = new ToolStripMenuItem("⇄ Reference Tree");

            providerItem.Click += (_, _) =>
            {
                ShowReferenceTree();
            };

            DropDownItems.Add(providerItem);

        }
    }
}
