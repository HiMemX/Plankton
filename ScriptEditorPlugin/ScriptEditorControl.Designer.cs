namespace ScriptEditorPlugin
{
    partial class ScriptEditorControl
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            eventPreviewListBox = new ListBox();
            eventSettingsGroupBox = new GroupBox();
            delayTextBox = new TextBox();
            delayLabel = new Label();
            targetAssetLabel = new Label();
            targetAssetTextBox = new TextBox();
            eventTypeComboBox = new ComboBox();
            deleteButton = new Button();
            newButton = new Button();
            upButton = new Button();
            downButton = new Button();
            hexEditorPanel = new Panel();
            panel1 = new Panel();
            panel2 = new Panel();
            panel3 = new Panel();
            splitContainer1 = new SplitContainer();
            menuStrip1 = new MenuStrip();
            scriptToolStripMenuItem = new ToolStripMenuItem();
            chooseScriptToolStripMenuItem = new ToolStripMenuItem();
            eventSettingsGroupBox.SuspendLayout();
            panel1.SuspendLayout();
            panel2.SuspendLayout();
            panel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.SuspendLayout();
            menuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // eventPreviewListBox
            // 
            eventPreviewListBox.Dock = DockStyle.Fill;
            eventPreviewListBox.Font = new Font("Courier New", 9F);
            eventPreviewListBox.FormattingEnabled = true;
            eventPreviewListBox.HorizontalScrollbar = true;
            eventPreviewListBox.IntegralHeight = false;
            eventPreviewListBox.ItemHeight = 15;
            eventPreviewListBox.Location = new Point(0, 0);
            eventPreviewListBox.Name = "eventPreviewListBox";
            eventPreviewListBox.Size = new Size(498, 431);
            eventPreviewListBox.TabIndex = 1;
            eventPreviewListBox.SelectedIndexChanged += eventPreviewListBox_SelectedIndexChanged;
            // 
            // eventSettingsGroupBox
            // 
            eventSettingsGroupBox.Controls.Add(delayTextBox);
            eventSettingsGroupBox.Controls.Add(delayLabel);
            eventSettingsGroupBox.Controls.Add(targetAssetLabel);
            eventSettingsGroupBox.Controls.Add(targetAssetTextBox);
            eventSettingsGroupBox.Controls.Add(eventTypeComboBox);
            eventSettingsGroupBox.Dock = DockStyle.Fill;
            eventSettingsGroupBox.Location = new Point(111, 0);
            eventSettingsGroupBox.Name = "eventSettingsGroupBox";
            eventSettingsGroupBox.Size = new Size(260, 116);
            eventSettingsGroupBox.TabIndex = 2;
            eventSettingsGroupBox.TabStop = false;
            eventSettingsGroupBox.Text = "Event Settings";
            // 
            // delayTextBox
            // 
            delayTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            delayTextBox.Location = new Point(86, 80);
            delayTextBox.Name = "delayTextBox";
            delayTextBox.Size = new Size(168, 23);
            delayTextBox.TabIndex = 4;
            delayTextBox.Validating += delayTextBox_Validating;
            // 
            // delayLabel
            // 
            delayLabel.AutoSize = true;
            delayLabel.Location = new Point(42, 83);
            delayLabel.Name = "delayLabel";
            delayLabel.Size = new Size(36, 15);
            delayLabel.TabIndex = 3;
            delayLabel.Text = "Delay";
            // 
            // targetAssetLabel
            // 
            targetAssetLabel.AutoSize = true;
            targetAssetLabel.Location = new Point(6, 54);
            targetAssetLabel.Name = "targetAssetLabel";
            targetAssetLabel.Size = new Size(70, 15);
            targetAssetLabel.TabIndex = 2;
            targetAssetLabel.Text = "Target Asset";
            // 
            // targetAssetTextBox
            // 
            targetAssetTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            targetAssetTextBox.Location = new Point(86, 51);
            targetAssetTextBox.Name = "targetAssetTextBox";
            targetAssetTextBox.Size = new Size(168, 23);
            targetAssetTextBox.TabIndex = 1;
            targetAssetTextBox.Validating += targetAssetTextBox_Validating;
            // 
            // eventTypeComboBox
            // 
            eventTypeComboBox.AllowDrop = true;
            eventTypeComboBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            eventTypeComboBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            eventTypeComboBox.AutoCompleteSource = AutoCompleteSource.ListItems;
            eventTypeComboBox.FormattingEnabled = true;
            eventTypeComboBox.Location = new Point(6, 22);
            eventTypeComboBox.Name = "eventTypeComboBox";
            eventTypeComboBox.Size = new Size(248, 23);
            eventTypeComboBox.Sorted = true;
            eventTypeComboBox.TabIndex = 0;
            eventTypeComboBox.SelectedIndexChanged += eventTypeComboBox_SelectedIndexChanged;
            // 
            // deleteButton
            // 
            deleteButton.BackColor = Color.Red;
            deleteButton.Location = new Point(3, 3);
            deleteButton.Name = "deleteButton";
            deleteButton.Size = new Size(24, 23);
            deleteButton.TabIndex = 4;
            deleteButton.Text = "X";
            deleteButton.UseVisualStyleBackColor = false;
            deleteButton.Click += deleteButton_Click;
            // 
            // newButton
            // 
            newButton.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            newButton.Location = new Point(33, 3);
            newButton.Name = "newButton";
            newButton.Size = new Size(72, 23);
            newButton.TabIndex = 5;
            newButton.Text = "New";
            newButton.UseVisualStyleBackColor = true;
            newButton.Click += newButton_Click;
            // 
            // upButton
            // 
            upButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            upButton.BackColor = SystemColors.ControlLight;
            upButton.Location = new Point(3, 58);
            upButton.Name = "upButton";
            upButton.Size = new Size(102, 23);
            upButton.TabIndex = 6;
            upButton.Text = "↑ Move Up";
            upButton.UseVisualStyleBackColor = false;
            upButton.Click += upButton_Click;
            // 
            // downButton
            // 
            downButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            downButton.BackColor = SystemColors.ControlLight;
            downButton.Location = new Point(3, 87);
            downButton.Name = "downButton";
            downButton.Size = new Size(102, 23);
            downButton.TabIndex = 7;
            downButton.Text = "↓ Move Down";
            downButton.UseVisualStyleBackColor = false;
            downButton.Click += downButton_Click;
            // 
            // hexEditorPanel
            // 
            hexEditorPanel.Dock = DockStyle.Fill;
            hexEditorPanel.Location = new Point(0, 116);
            hexEditorPanel.Name = "hexEditorPanel";
            hexEditorPanel.Size = new Size(371, 315);
            hexEditorPanel.TabIndex = 8;
            // 
            // panel1
            // 
            panel1.Controls.Add(hexEditorPanel);
            panel1.Controls.Add(panel2);
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new Size(371, 431);
            panel1.TabIndex = 2;
            // 
            // panel2
            // 
            panel2.Controls.Add(eventSettingsGroupBox);
            panel2.Controls.Add(panel3);
            panel2.Dock = DockStyle.Top;
            panel2.Location = new Point(0, 0);
            panel2.Name = "panel2";
            panel2.Size = new Size(371, 116);
            panel2.TabIndex = 0;
            // 
            // panel3
            // 
            panel3.Controls.Add(downButton);
            panel3.Controls.Add(upButton);
            panel3.Controls.Add(newButton);
            panel3.Controls.Add(deleteButton);
            panel3.Dock = DockStyle.Left;
            panel3.Location = new Point(0, 0);
            panel3.Name = "panel3";
            panel3.Size = new Size(111, 116);
            panel3.TabIndex = 8;
            // 
            // splitContainer1
            // 
            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.Location = new Point(0, 24);
            splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            splitContainer1.Panel1.Controls.Add(eventPreviewListBox);
            // 
            // splitContainer1.Panel2
            // 
            splitContainer1.Panel2.Controls.Add(panel1);
            splitContainer1.Size = new Size(873, 431);
            splitContainer1.SplitterDistance = 498;
            splitContainer1.TabIndex = 0;
            // 
            // menuStrip1
            // 
            menuStrip1.Items.AddRange(new ToolStripItem[] { scriptToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(873, 24);
            menuStrip1.TabIndex = 2;
            menuStrip1.Text = "menuStrip1";
            // 
            // scriptToolStripMenuItem
            // 
            scriptToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { chooseScriptToolStripMenuItem });
            scriptToolStripMenuItem.Name = "scriptToolStripMenuItem";
            scriptToolStripMenuItem.Size = new Size(49, 20);
            scriptToolStripMenuItem.Text = "Script";
            // 
            // chooseScriptToolStripMenuItem
            // 
            chooseScriptToolStripMenuItem.Name = "chooseScriptToolStripMenuItem";
            chooseScriptToolStripMenuItem.Size = new Size(180, 22);
            chooseScriptToolStripMenuItem.Text = "Choose Script...";
            chooseScriptToolStripMenuItem.Click += chooseScriptToolStripMenuItem_Click;
            // 
            // ScriptEditorControl
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(splitContainer1);
            Controls.Add(menuStrip1);
            Name = "ScriptEditorControl";
            Size = new Size(873, 455);
            Load += ScriptEditor_Load;
            Leave += ScriptEditor_Leave;
            eventSettingsGroupBox.ResumeLayout(false);
            eventSettingsGroupBox.PerformLayout();
            panel1.ResumeLayout(false);
            panel2.ResumeLayout(false);
            panel3.ResumeLayout(false);
            splitContainer1.Panel1.ResumeLayout(false);
            splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.ResumeLayout(false);
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private System.Windows.Forms.ListBox eventPreviewListBox;
        private System.Windows.Forms.GroupBox eventSettingsGroupBox;
        private System.Windows.Forms.ComboBox eventTypeComboBox;
        private System.Windows.Forms.TextBox delayTextBox;
        private System.Windows.Forms.Label delayLabel;
        private System.Windows.Forms.Label targetAssetLabel;
        private System.Windows.Forms.TextBox targetAssetTextBox;
        private System.Windows.Forms.Button deleteButton;
        private System.Windows.Forms.Button newButton;
        private System.Windows.Forms.Button upButton;
        private System.Windows.Forms.Button downButton;
        private System.Windows.Forms.Panel hexEditorPanel;
        private Panel panel1;
        private Panel panel2;
        private Panel panel3;
        private SplitContainer splitContainer1;
        private MenuStrip menuStrip1;
        private ToolStripMenuItem scriptToolStripMenuItem;
        private ToolStripMenuItem chooseScriptToolStripMenuItem;
    }
}