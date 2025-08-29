namespace Foxify.Forms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.ListBox lstFiles;
        private System.Windows.Forms.Button btnAddFiles;
        private System.Windows.Forms.Button btnClearFiles;
        private System.Windows.Forms.ComboBox cmbHeaderTemplate;

        private System.Windows.Forms.Label lblCalculationCaption;
        private System.Windows.Forms.ComboBox cmbCalculation;

        private System.Windows.Forms.Label lblPeriodCaption;
        private System.Windows.Forms.ComboBox cmbPeriod;

        private System.Windows.Forms.Label lblOutputFormatCaption;
        private System.Windows.Forms.ComboBox cmbOutputFormat;

        private System.Windows.Forms.Label lblOutputBaseNameCaption;
        private System.Windows.Forms.TextBox txtOutputBaseName;

        private System.Windows.Forms.Button btnMerge;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.lstFiles = new System.Windows.Forms.ListBox();
            this.btnAddFiles = new System.Windows.Forms.Button();
            this.btnClearFiles = new System.Windows.Forms.Button();
            this.cmbHeaderTemplate = new System.Windows.Forms.ComboBox();
            this.lblCalculationCaption = new System.Windows.Forms.Label();
            this.cmbCalculation = new System.Windows.Forms.ComboBox();
            this.lblPeriodCaption = new System.Windows.Forms.Label();
            this.cmbPeriod = new System.Windows.Forms.ComboBox();
            this.lblOutputFormatCaption = new System.Windows.Forms.Label();
            this.cmbOutputFormat = new System.Windows.Forms.ComboBox();
            this.lblOutputBaseNameCaption = new System.Windows.Forms.Label();
            this.txtOutputBaseName = new System.Windows.Forms.TextBox();
            this.btnMerge = new System.Windows.Forms.Button();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.btnRefreshTemplates = new System.Windows.Forms.Button();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.SuspendLayout();
            // 
            // lstFiles
            // 
            this.lstFiles.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstFiles.FormattingEnabled = true;
            this.lstFiles.IntegralHeight = false;
            this.lstFiles.ItemHeight = 16;
            this.lstFiles.Location = new System.Drawing.Point(12, 174);
            this.lstFiles.Name = "lstFiles";
            this.lstFiles.Size = new System.Drawing.Size(525, 329);
            this.lstFiles.TabIndex = 0;
            // 
            // btnAddFiles
            // 
            this.btnAddFiles.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddFiles.Location = new System.Drawing.Point(10, 509);
            this.btnAddFiles.Name = "btnAddFiles";
            this.btnAddFiles.Size = new System.Drawing.Size(162, 45);
            this.btnAddFiles.TabIndex = 1;
            this.btnAddFiles.Text = "Add File...";
            this.btnAddFiles.UseVisualStyleBackColor = true;
            this.btnAddFiles.Click += new System.EventHandler(this.btnAddFiles_Click);
            // 
            // btnClearFiles
            // 
            this.btnClearFiles.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearFiles.Location = new System.Drawing.Point(178, 509);
            this.btnClearFiles.Name = "btnClearFiles";
            this.btnClearFiles.Size = new System.Drawing.Size(84, 45);
            this.btnClearFiles.TabIndex = 2;
            this.btnClearFiles.Text = "Clear";
            this.btnClearFiles.UseVisualStyleBackColor = true;
            this.btnClearFiles.Click += new System.EventHandler(this.btnClearFiles_Click);
            // 
            // cmbHeaderTemplate
            // 
            this.cmbHeaderTemplate.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.cmbHeaderTemplate.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbHeaderTemplate.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbHeaderTemplate.FormattingEnabled = true;
            this.cmbHeaderTemplate.Location = new System.Drawing.Point(11, 27);
            this.cmbHeaderTemplate.Name = "cmbHeaderTemplate";
            this.cmbHeaderTemplate.Size = new System.Drawing.Size(380, 26);
            this.cmbHeaderTemplate.TabIndex = 4;
            // 
            // lblCalculationCaption
            // 
            this.lblCalculationCaption.AutoSize = true;
            this.lblCalculationCaption.Location = new System.Drawing.Point(276, 30);
            this.lblCalculationCaption.Name = "lblCalculationCaption";
            this.lblCalculationCaption.Size = new System.Drawing.Size(73, 16);
            this.lblCalculationCaption.TabIndex = 9;
            this.lblCalculationCaption.Text = "Calculation";
            // 
            // cmbCalculation
            // 
            this.cmbCalculation.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbCalculation.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbCalculation.FormattingEnabled = true;
            this.cmbCalculation.Location = new System.Drawing.Point(363, 25);
            this.cmbCalculation.Name = "cmbCalculation";
            this.cmbCalculation.Size = new System.Drawing.Size(174, 26);
            this.cmbCalculation.TabIndex = 10;
            // 
            // lblPeriodCaption
            // 
            this.lblPeriodCaption.AutoSize = true;
            this.lblPeriodCaption.Location = new System.Drawing.Point(12, 63);
            this.lblPeriodCaption.Name = "lblPeriodCaption";
            this.lblPeriodCaption.Size = new System.Drawing.Size(47, 16);
            this.lblPeriodCaption.TabIndex = 11;
            this.lblPeriodCaption.Text = "Period";
            // 
            // cmbPeriod
            // 
            this.cmbPeriod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbPeriod.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbPeriod.FormattingEnabled = true;
            this.cmbPeriod.Location = new System.Drawing.Point(80, 58);
            this.cmbPeriod.Name = "cmbPeriod";
            this.cmbPeriod.Size = new System.Drawing.Size(178, 26);
            this.cmbPeriod.TabIndex = 12;
            // 
            // lblOutputFormatCaption
            // 
            this.lblOutputFormatCaption.AutoSize = true;
            this.lblOutputFormatCaption.Location = new System.Drawing.Point(276, 64);
            this.lblOutputFormatCaption.Name = "lblOutputFormatCaption";
            this.lblOutputFormatCaption.Size = new System.Drawing.Size(74, 16);
            this.lblOutputFormatCaption.TabIndex = 13;
            this.lblOutputFormatCaption.Text = "Format File";
            // 
            // cmbOutputFormat
            // 
            this.cmbOutputFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbOutputFormat.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbOutputFormat.FormattingEnabled = true;
            this.cmbOutputFormat.Location = new System.Drawing.Point(363, 58);
            this.cmbOutputFormat.Name = "cmbOutputFormat";
            this.cmbOutputFormat.Size = new System.Drawing.Size(174, 26);
            this.cmbOutputFormat.TabIndex = 14;
            // 
            // lblOutputBaseNameCaption
            // 
            this.lblOutputBaseNameCaption.AutoSize = true;
            this.lblOutputBaseNameCaption.Location = new System.Drawing.Point(12, 28);
            this.lblOutputBaseNameCaption.Name = "lblOutputBaseNameCaption";
            this.lblOutputBaseNameCaption.Size = new System.Drawing.Size(44, 16);
            this.lblOutputBaseNameCaption.TabIndex = 15;
            this.lblOutputBaseNameCaption.Text = "Name";
            // 
            // txtOutputBaseName
            // 
            this.txtOutputBaseName.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtOutputBaseName.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtOutputBaseName.Location = new System.Drawing.Point(80, 25);
            this.txtOutputBaseName.Name = "txtOutputBaseName";
            this.txtOutputBaseName.Size = new System.Drawing.Size(169, 24);
            this.txtOutputBaseName.TabIndex = 16;
            // 
            // btnMerge
            // 
            this.btnMerge.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnMerge.Location = new System.Drawing.Point(345, 509);
            this.btnMerge.Name = "btnMerge";
            this.btnMerge.Size = new System.Drawing.Size(192, 45);
            this.btnMerge.TabIndex = 17;
            this.btnMerge.Text = "Merge";
            this.btnMerge.UseVisualStyleBackColor = true;
            this.btnMerge.Click += new System.EventHandler(this.btnMerge_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.lblStatus);
            this.groupBox1.Location = new System.Drawing.Point(10, 566);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(527, 67);
            this.groupBox1.TabIndex = 19;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Status";
            // 
            // lblStatus
            // 
            this.lblStatus.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.Location = new System.Drawing.Point(15, 27);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(506, 27);
            this.lblStatus.TabIndex = 19;
            this.lblStatus.Text = "Ready.";
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.btnRefreshTemplates);
            this.groupBox2.Controls.Add(this.cmbHeaderTemplate);
            this.groupBox2.Location = new System.Drawing.Point(10, 99);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(527, 69);
            this.groupBox2.TabIndex = 20;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Header Template";
            // 
            // btnRefreshTemplates
            // 
            this.btnRefreshTemplates.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRefreshTemplates.Location = new System.Drawing.Point(400, 27);
            this.btnRefreshTemplates.Name = "btnRefreshTemplates";
            this.btnRefreshTemplates.Size = new System.Drawing.Size(115, 26);
            this.btnRefreshTemplates.TabIndex = 6;
            this.btnRefreshTemplates.Text = "Refresh";
            this.btnRefreshTemplates.UseVisualStyleBackColor = true;
            // 
            // MainForm
            // 
            this.ClientSize = new System.Drawing.Size(546, 645);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.btnMerge);
            this.Controls.Add(this.txtOutputBaseName);
            this.Controls.Add(this.lblOutputBaseNameCaption);
            this.Controls.Add(this.cmbOutputFormat);
            this.Controls.Add(this.lblOutputFormatCaption);
            this.Controls.Add(this.cmbPeriod);
            this.Controls.Add(this.lblPeriodCaption);
            this.Controls.Add(this.cmbCalculation);
            this.Controls.Add(this.lblCalculationCaption);
            this.Controls.Add(this.btnClearFiles);
            this.Controls.Add(this.btnAddFiles);
            this.Controls.Add(this.lstFiles);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MaximumSize = new System.Drawing.Size(564, 693);
            this.MinimumSize = new System.Drawing.Size(564, 692);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Foxify v2";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox2.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.Button btnRefreshTemplates;
    }
}
