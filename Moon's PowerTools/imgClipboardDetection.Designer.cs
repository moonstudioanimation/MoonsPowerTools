
namespace Moon_s_PowerTools
{
    partial class imgClipboardDetection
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(imgClipboardDetection));
            this.noticeTitle = new System.Windows.Forms.Label();
            this.actionsPanel = new System.Windows.Forms.Panel();
            this.saveButton = new System.Windows.Forms.Button();
            this.closeButton = new System.Windows.Forms.Button();
            this.viewCurrentSavedClipboardImageButton = new System.Windows.Forms.Button();
            this.saveFileDialog = new System.Windows.Forms.SaveFileDialog();
            this.detectedFormatLabel = new System.Windows.Forms.Label();
            this.actionsPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // noticeTitle
            // 
            this.noticeTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.noticeTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.noticeTitle.Location = new System.Drawing.Point(0, 0);
            this.noticeTitle.Margin = new System.Windows.Forms.Padding(0);
            this.noticeTitle.Name = "noticeTitle";
            this.noticeTitle.Padding = new System.Windows.Forms.Padding(10);
            this.noticeTitle.Size = new System.Drawing.Size(460, 34);
            this.noticeTitle.TabIndex = 0;
            this.noticeTitle.Text = "A image in your clipboard has been detected. Would you like to save it as a file?" +
    "";
            // 
            // actionsPanel
            // 
            this.actionsPanel.Controls.Add(this.saveButton);
            this.actionsPanel.Controls.Add(this.closeButton);
            this.actionsPanel.Controls.Add(this.viewCurrentSavedClipboardImageButton);
            this.actionsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.actionsPanel.Location = new System.Drawing.Point(0, 61);
            this.actionsPanel.Margin = new System.Windows.Forms.Padding(0);
            this.actionsPanel.Name = "actionsPanel";
            this.actionsPanel.Size = new System.Drawing.Size(460, 48);
            this.actionsPanel.TabIndex = 1;
            // 
            // saveButton
            // 
            this.saveButton.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.saveButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.saveButton.ForeColor = System.Drawing.SystemColors.ControlText;
            this.saveButton.Location = new System.Drawing.Point(324, 4);
            this.saveButton.Name = "saveButton";
            this.saveButton.Size = new System.Drawing.Size(60, 40);
            this.saveButton.TabIndex = 2;
            this.saveButton.Text = "Save";
            this.saveButton.UseVisualStyleBackColor = true;
            this.saveButton.Click += new System.EventHandler(this.saveButton_Click);
            // 
            // closeButton
            // 
            this.closeButton.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.closeButton.ForeColor = System.Drawing.SystemColors.ControlText;
            this.closeButton.Location = new System.Drawing.Point(390, 4);
            this.closeButton.Name = "closeButton";
            this.closeButton.Size = new System.Drawing.Size(60, 40);
            this.closeButton.TabIndex = 1;
            this.closeButton.Text = "Close";
            this.closeButton.UseVisualStyleBackColor = true;
            this.closeButton.Click += new System.EventHandler(this.closeButton_Click);
            // 
            // viewCurrentSavedClipboardImageButton
            // 
            this.viewCurrentSavedClipboardImageButton.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.viewCurrentSavedClipboardImageButton.ForeColor = System.Drawing.SystemColors.ControlText;
            this.viewCurrentSavedClipboardImageButton.Location = new System.Drawing.Point(8, 4);
            this.viewCurrentSavedClipboardImageButton.Name = "viewCurrentSavedClipboardImageButton";
            this.viewCurrentSavedClipboardImageButton.Size = new System.Drawing.Size(140, 40);
            this.viewCurrentSavedClipboardImageButton.TabIndex = 0;
            this.viewCurrentSavedClipboardImageButton.Text = "View Current Saved Clipboard Image";
            this.viewCurrentSavedClipboardImageButton.UseVisualStyleBackColor = true;
            this.viewCurrentSavedClipboardImageButton.Click += new System.EventHandler(this.viewCurrentSavedClipboardImageButton_Click);
            // 
            // saveFileDialog
            // 
            this.saveFileDialog.CreatePrompt = true;
            this.saveFileDialog.Title = "Where to save the image in the clipboard?";
            this.saveFileDialog.FileOk += new System.ComponentModel.CancelEventHandler(this.saveFileDialog_FileOk);
            // 
            // detectedFormatLabel
            // 
            this.detectedFormatLabel.AutoSize = true;
            this.detectedFormatLabel.Location = new System.Drawing.Point(13, 38);
            this.detectedFormatLabel.Name = "detectedFormatLabel";
            this.detectedFormatLabel.Size = new System.Drawing.Size(166, 13);
            this.detectedFormatLabel.TabIndex = 2;
            this.detectedFormatLabel.Text = "Detected image format: Unknown";
            // 
            // imgClipboardDetection
            // 
            this.AcceptButton = this.saveButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Black;
            this.CancelButton = this.closeButton;
            this.ClientSize = new System.Drawing.Size(460, 109);
            this.Controls.Add(this.detectedFormatLabel);
            this.Controls.Add(this.actionsPanel);
            this.Controls.Add(this.noticeTitle);
            this.ForeColor = System.Drawing.Color.White;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "imgClipboardDetection";
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "Moon\'s PowerTools | Image Clipboard to File";
            this.TopMost = true;
            this.Load += new System.EventHandler(this.imgClipboardDetection_Load);
            this.actionsPanel.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label noticeTitle;
        private System.Windows.Forms.Panel actionsPanel;
        private System.Windows.Forms.Button saveButton;
        private System.Windows.Forms.Button closeButton;
        private System.Windows.Forms.Button viewCurrentSavedClipboardImageButton;
        private System.Windows.Forms.SaveFileDialog saveFileDialog;
        private System.Windows.Forms.Label detectedFormatLabel;
    }
}