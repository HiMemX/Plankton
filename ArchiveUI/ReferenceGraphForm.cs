using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using PluginApi;

namespace ArchiveUI
{
    public partial class ReferenceGraphForm : Form
    {
        private readonly IHost host;
        private readonly AssetInfo assetInfo;
        private AssetReferenceViewer.AssetReferenceGraph graph;

        public ReferenceGraphForm(IHost host, AssetInfo assetInfo)
        {
            InitializeComponent();

            this.host = host;
            this.assetInfo = assetInfo;

            Text = "Reference Tree - " + host.Archive.Current.GetName(assetInfo.Entry.uidSelf);

            graph = new() { Dock = DockStyle.Fill };
            graph.Parent = this;
            Controls.Add(graph);

            Populate();
        }

        private void Populate()
        {
            var graphAssets = host.Archive.Current.GetAssets()
                .Select(a => new AssetReferenceViewer.AssetInfo(a.uidSelf, a.data, host.Archive.Current.GetName(a.uidSelf), a.wmlTypeID))
                .ToList();

            graph.LayoutMode = AssetReferenceViewer.GraphLayoutMode.ForceDirected;
            graph.IdealLinkLength = 200f;
            graph.ConnectivitySpacingStrength = 0f;
            graph.ArrowheadSizePixels = 15f;

            graph.SpringAttractionStrength = 1.5f;
            graph.SpringCompressionStrength = 1.2f;
            graph.NodeRepulsionStrength = 2.8f;
            graph.NodeCollisionStrength = 3.0f;


            graph.SetAssets(graphAssets, assetInfo.Entry.uidSelf);

        }        
    }
}
