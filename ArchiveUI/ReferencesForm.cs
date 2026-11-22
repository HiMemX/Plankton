using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ArchiveUI.Helpers;
using PluginApi;

namespace ArchiveUI
{
    public partial class ReferencesForm : Form
    {
        private readonly IHost host;
        private readonly AssetInfo assetInfo;
        private AssetListView assetListView;

        private ReferenceFormType type;

        public ReferencesForm(IHost host, AssetInfo assetInfo, ReferenceFormType type)
        {
            InitializeComponent();

            this.host = host;
            this.assetInfo = assetInfo;
            this.type = type;
            

            assetListView = new AssetListView(host, AssetListViewOptions.REFERENCES) { Dock = DockStyle.Fill };
            assetListView.Parent = this;
            Controls.Add(assetListView);

            switch (type)
            {
                case ReferenceFormType.REFERENCES:
                    assetListView.SetFilter(FilterReferences);
                    this.Text = "References - " + host.Archive.Current.GetName(assetInfo.Entry.uidSelf);
                    break;

                case ReferenceFormType.REFERENCED_BY:
                    assetListView.SetFilter(FilterReferencedBy);
                    this.Text = "References by - " + host.Archive.Current.GetName(assetInfo.Entry.uidSelf);
                    break;
            }
        }

        private bool FilterReferences(AssetTreeNode node)
        {
            
            return DataProcessing.ContainsUlong(assetInfo.Entry.data, node.entry.uidSelf) && (node.entry != assetInfo.Entry);
        }

        private bool FilterReferencedBy(AssetTreeNode node)
        {

            return DataProcessing.ContainsUlong(node.entry.data, assetInfo.Entry.uidSelf) && (node.entry != assetInfo.Entry);
        }
    }

    public enum ReferenceFormType
    {
        REFERENCES,
        REFERENCED_BY
    }
}
