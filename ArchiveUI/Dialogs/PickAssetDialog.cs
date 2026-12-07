using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HoArchive;
using PluginApi;

namespace ArchiveUI
{
    public partial class PickAssetDialog : Form
    {
        private readonly IHost host;
        private AssetListView assetListView;

        public AssetTreeNode? SelectedTreeNode => assetListView.SelectedItem;
        public TOCEntry? SelectedAsset => (assetListView.SelectedItem == null) ? null : assetListView.SelectedItem.entry;


        public PickAssetDialog(IHost host, Func<AssetTreeNode, bool> filter)
        {
            this.host = host;

            InitializeComponent();

            assetListView = new(host, AssetListViewOptions.ASSET_PICKER) { Dock = DockStyle.Fill };
            assetListView.Parent = assetListViewPanel;
            assetListViewPanel.Controls.Add(assetListView);

            assetListView.SelectedObjectsChanged += SelectedItemsChanged;

            assetListView.SetFilter(filter);
        }

        private void SelectedItemsChanged(object? sender, EventArgs e)
        {
            acceptButton.Enabled = assetListView.SelectedItem != null;
        }
    }
}
