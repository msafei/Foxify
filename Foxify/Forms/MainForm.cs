using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Foxify.Models;
using Foxify.Services;

namespace Foxify.Forms
{
    public partial class MainForm : Form
    {
        private readonly ConfigService _configSvc = new ConfigService();
        private MergeOptions _opt;
        private HeaderTemplateService _tplSvc;
        private List<HeaderTemplateInfo> _templates = new List<HeaderTemplateInfo>();

        private CancellationTokenSource _cts;
        private Thread _workerThread;
        private volatile bool _isRunning = false;

        // About popup flag (once per app run)
        private bool _aboutShown = false;

        public MainForm()
        {
            InitializeComponent();
            this.Load += MainForm_Load;
            this.FormClosing += MainForm_FormClosing;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            // Pasang global exception handlers lebih awal (agar crash startup ketangkap)
            InstallGlobalExceptionHandlers();

            // Load config
            _opt = _configSvc.LoadOptions();

            // Header templates (auto-create folder and list *.xlsx)
            _tplSvc = new HeaderTemplateService();
            ReloadHeaderTemplates();

            // Calculation modes
            cmbCalculation.Items.Clear();
            cmbCalculation.Items.Add("OnlyMerge");
            cmbCalculation.Items.Add("Sum");
            cmbCalculation.Items.Add("Average");
            cmbCalculation.Items.Add("Min");
            cmbCalculation.Items.Add("Max");
            cmbCalculation.SelectedIndex = ModeIndex(_opt.StatFunction);

            // Period (Monthly / Weekly)
            cmbPeriod.Items.Clear();
            cmbPeriod.Items.Add("Monthly");
            cmbPeriod.Items.Add("Weekly");
            cmbPeriod.SelectedIndex = string.Equals(_opt.PeriodMode, "Weekly", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

            // Output format
            cmbOutputFormat.Items.Clear();
            cmbOutputFormat.Items.Add("xlsx");
            cmbOutputFormat.Items.Add("csv");
            cmbOutputFormat.SelectedIndex = string.Equals(_opt.OutputFormat, "csv", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

            // Output base name (must be filled before merge)
            txtOutputBaseName.Text = _opt.OutputBaseName ?? "";

            // Initial state
            lblStatus.Text = "Ready.";
            btnMerge.Text = "Merge";

            // Show About once
            ShowAboutPopupOnce();
        }

        private void InstallGlobalExceptionHandlers()
        {
            // JANGAN memanggil Application.SetUnhandledExceptionMode di sini.
            // Di sini cukup pasang ulang handler saja (opsional).
            Application.ThreadException -= Application_ThreadException;
            Application.ThreadException += Application_ThreadException;

            AppDomain.CurrentDomain.UnhandledException -= CurrentDomain_UnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        }


        private void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            ShowExceptionDetails(e.Exception, "UI thread");
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            if (ex != null) ShowExceptionDetails(ex, "Background thread");
        }

        private void ShowExceptionDetails(Exception ex, string where)
        {
            // Tampilkan detail lengkap ke status + MessageBox supaya ketahuan asal DLL/method
            var details =
                "[Unhandled Exception] " + where + Environment.NewLine +
                ex.ToString() + Environment.NewLine +
                "--- Environment ---" + Environment.NewLine +
                "CLR: " + Environment.Version + ", OS: " + Environment.OSVersion + ", 64-bit: " + Environment.Is64BitProcess;

            SafeSetStatus("ERROR:\r\n" + details);

            try
            {
                MessageBox.Show(this, details, "Foxify Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { /* jangan sampai crash lagi saat menampilkan dialog */ }
        }

        private int ModeIndex(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            s = s.Trim().ToLowerInvariant();
            if (s == "sum") return 1;
            if (s == "average" || s == "avg") return 2;
            if (s == "min") return 3;
            if (s == "max") return 4;
            return 0; // OnlyMerge
        }

        private void ReloadHeaderTemplates()
        {
            cmbHeaderTemplate.Items.Clear();
            cmbHeaderTemplate.Items.Add("(None / use header from input file)"); // index 0

            _templates = _tplSvc.ListTemplates();
            foreach (var t in _templates) cmbHeaderTemplate.Items.Add(t.Name);

            cmbHeaderTemplate.SelectedIndex = 0;

            try
            {
                var lbl = this.Controls["lblTemplateFolder"] as Label;
                if (lbl != null) lbl.Text = _tplSvc.DirectoryPath;
            }
            catch { }
        }

        // ===== UI Events =====

        private void btnAddFiles_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Data files|*.xlsx;*.csv";
                ofd.Multiselect = true;
                ofd.Title = "Select .xlsx / .csv files to merge";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    foreach (var p in ofd.FileNames)
                    {
                        if (!lstFiles.Items.Contains(p))
                            lstFiles.Items.Add(p);
                    }
                }
            }
        }

        private void btnClearFiles_Click(object sender, EventArgs e)
        {
            lstFiles.Items.Clear();
        }

        private void btnOpenTemplateFolder_Click(object sender, EventArgs e)
        {
            try
            {
                var path = _tplSvc.DirectoryPath;
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch { }
        }

        private void btnRefreshTemplates_Click(object sender, EventArgs e)
        {
            ReloadHeaderTemplates();
        }

        private void btnMerge_Click(object sender, EventArgs e)
        {
            if (_isRunning)
            {
                // Cancel
                SafeSetStatus("Attempting to cancel...");
                if (_cts != null) _cts.Cancel();
                return;
            }

            // Validate Output Base Name (required)
            var baseName = (txtOutputBaseName.Text ?? "").Trim();
            if (string.IsNullOrEmpty(baseName))
            {
                MessageBox.Show(this, "Output Base Name is required before merging.", "Foxify",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtOutputBaseName.Focus();
                return;
            }

            // Collect input files
            var inputFiles = new List<string>();
            foreach (var it in lstFiles.Items) inputFiles.Add(Convert.ToString(it));

            if (inputFiles.Count == 0)
            {
                MessageBox.Show(this, "Please add at least one .xlsx or .csv input file.", "Foxify",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Apply UI -> options
            _opt.OutputBaseName = baseName;
            _opt.StatFunction = Convert.ToString(cmbCalculation.SelectedItem) ?? "OnlyMerge";
            _opt.PeriodMode = Convert.ToString(cmbPeriod.SelectedItem) ?? "Monthly";
            _opt.OutputFormat = Convert.ToString(cmbOutputFormat.SelectedItem) ?? "xlsx";

            // Header template selection
            _opt.SelectedHeaderTemplateName = null;
            _opt.SelectedHeaderTemplatePath = null;
            if (cmbHeaderTemplate.SelectedIndex > 0)
            {
                var info = _templates[cmbHeaderTemplate.SelectedIndex - 1]; // index 0 = None
                _opt.SelectedHeaderTemplateName = info.Name;
                _opt.SelectedHeaderTemplatePath = info.Path;
            }

            // Toggle UI to running mode
            SetRunning(true);

            _cts = new CancellationTokenSource();

            // Run in a background thread to keep UI responsive
            _workerThread = new Thread(() =>
            {
                string resultPathOrFolder = null;
                try
                {
                    var merger = new MergeService(_opt);
                    resultPathOrFolder = merger.Merge(
                        inputFiles,
                        _opt.OutputBaseName,
                        _opt.PeriodMode,
                        _opt.OutputFormat,
                        msg => SafeSetStatus(msg),
                        _cts.Token
                    );

                    SafeSetStatus("Completed: " + resultPathOrFolder);

                    // Smart open (folder or file)
                    OpenPathSmart(resultPathOrFolder);
                }
                catch (OperationCanceledException)
                {
                    SafeSetStatus("Canceled by user.");
                }
                catch (Exception ex)
                {
                    // Tampilkan detail lengkap (pesan + stack trace) supaya ketahuan DLL & method pemicu
                    SafeSetStatus("ERROR:\r\n" + ex.ToString());
                    try
                    {
                        MessageBox.Show(this, ex.ToString(), "Foxify Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                }
                finally
                {
                    try
                    {
                        this.BeginInvoke((Action)(() => SetRunning(false)));
                    }
                    catch { }
                }
            });

            _workerThread.IsBackground = true;
            _workerThread.Name = "FoxifyMergeWorker";
            _workerThread.Start();
        }

        // ===== UI/Thread Helpers =====

        private void SetRunning(bool running)
        {
            _isRunning = running;
            btnMerge.Text = running ? "Cancel" : "Merge";

            btnAddFiles.Enabled = !running;
            btnClearFiles.Enabled = !running;
            cmbHeaderTemplate.Enabled = !running;
            btnRefreshTemplates.Enabled = !running;

            cmbCalculation.Enabled = !running;
            cmbPeriod.Enabled = !running;
            cmbOutputFormat.Enabled = !running;
            txtOutputBaseName.Enabled = !running;
            lstFiles.Enabled = !running;
        }

        private void SafeSetStatus(string text)
        {
            if (this.IsHandleCreated)
            {
                try
                {
                    this.BeginInvoke((Action)(() =>
                    {
                        // Label support newline → tampilkan multi-line status
                        lblStatus.Text = text;
                    }));
                }
                catch { }
            }
        }

        /// <summary>
        /// Open a path: if folder → open Explorer to the folder; if file → open Explorer and select the file.
        /// If missing, try opening its parent folder.
        /// </summary>
        private void OpenPathSmart(string path)
        {
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                if (Directory.Exists(path))
                {
                    Process.Start("explorer.exe", "\"" + path + "\"");
                    return;
                }

                if (File.Exists(path))
                {
                    Process.Start("explorer.exe", "/select,\"" + path + "\"");
                    return;
                }

                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    Process.Start("explorer.exe", "\"" + dir + "\"");
                }
            }
            catch
            {
                try { Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isRunning)
            {
                var r = MessageBox.Show(this, "A merge is still running. Cancel and exit?", "Confirm",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes)
                {
                    try { _cts?.Cancel(); } catch { }
                }
                else
                {
                    e.Cancel = true;
                }
            }
        }

        // ===== About (English, neat layout, uses Resources/Foxify.png) =====

        private void ShowAboutPopupOnce()
        {
            if (_aboutShown) return;
            _aboutShown = true;

            using (var dlg = new Form())
            using (var header = new Panel())
            using (var pic = new PictureBox())
            using (var title = new Label())
            using (var subtitle = new Label())
            using (var body = new TableLayoutPanel())
            using (var line = new Panel())
            using (var creditWrap = new FlowLayoutPanel())
            using (var credit = new Label())
            using (var linkSafei = new LinkLabel())
            using (var bullets = new Label())
            using (var footer = new Panel())
            using (var version = new Label())
            using (var ok = new Button())
            {
                // ===== Dialog =====
                dlg.Text = "About Foxify";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MinimizeBox = false; dlg.MaximizeBox = false; dlg.ShowInTaskbar = false;
                dlg.BackColor = Color.White;
                dlg.ClientSize = new Size(600, 400);
                try { dlg.Icon = this.Icon; } catch { }

                // ===== Header (accent) =====
                header.Dock = DockStyle.Top;
                header.Height = 120;
                header.Padding = new Padding(16);
                header.BackColor = Color.FromArgb(20, 35, 54); // deep blue

                // Logo
                pic.Size = new Size(84, 84);
                pic.Location = new Point(16, 16);
                pic.SizeMode = PictureBoxSizeMode.Zoom;
                try { pic.Image = global::Foxify.Properties.Resources.Foxify; } catch { }

                // Title
                title.AutoSize = true;
                title.Location = new Point(116, 22);
                title.ForeColor = Color.White;
                title.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
                title.Text = "Foxify";

                // Subtitle
                subtitle.AutoSize = true;
                subtitle.Location = new Point(118, 64);
                subtitle.ForeColor = Color.Gainsboro;
                subtitle.Font = new Font("Segoe UI", 10.5f);
                subtitle.Text = "Streaming Excel/CSV Merger with filters, and per-day analytics.";

                header.Controls.Add(pic);
                header.Controls.Add(title);
                header.Controls.Add(subtitle);

                // ===== Body =====
                body.Dock = DockStyle.Fill;
                body.Padding = new Padding(20, 12, 20, 0);
                body.ColumnCount = 1;
                body.RowCount = 5;
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));   // spacer
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 2));   // divider
                body.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));  // spacer
                body.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // credit line
                body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // bullets

                // Divider
                line.Height = 2;
                line.Dock = DockStyle.Top;
                line.BackColor = Color.FromArgb(230, 235, 240);

                // Credit
                creditWrap.Dock = DockStyle.Fill;
                creditWrap.AutoSize = true;
                creditWrap.FlowDirection = FlowDirection.LeftToRight;
                creditWrap.WrapContents = true;
                creditWrap.Margin = new Padding(0, 0, 0, 8);

                credit.AutoSize = true;
                credit.Font = new Font("Segoe UI", 10f);
                credit.Text = "Foxify is built by ";

                linkSafei.AutoSize = true;
                linkSafei.Font = new Font("Segoe UI", 10f, FontStyle.Underline);
                linkSafei.LinkBehavior = LinkBehavior.HoverUnderline;
                linkSafei.Text = "Muhamad Safei";
                linkSafei.Links.Clear();
                linkSafei.Links.Add(0, linkSafei.Text.Length, "https://www.linkedin.com/in/msafei/");
                linkSafei.LinkClicked += (s, e2) =>
                {
                    try
                    {
                        var target = e2.Link.LinkData?.ToString();
                        if (!string.IsNullOrWhiteSpace(target))
                            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                    }
                    catch { }
                };

                creditWrap.Controls.Add(credit);
                creditWrap.Controls.Add(linkSafei);

                // Bullets
                bullets.AutoSize = false;
                bullets.Dock = DockStyle.Fill;
                bullets.Font = new Font("Segoe UI", 10f);
                bullets.Padding = new Padding(0, 6, 0, 0);
                bullets.Text =
                    "What is Foxify?\n" +
                    "Foxify is a streaming merge & analytics tool for .xlsx and .csv files. It works with low memory usage,\n" +
                    "supports multi-line headers, flexible filtering, and daily statistics.\n\n" +
                    "Key features:\n" +
                    "• Streaming merge for .xlsx & .csv (low memory, no large in-RAM buffers)\n" +
                    "• Multi-row headers + Header Templates (.xlsx) — auto folder: HeaderTemplates\n" +
                    "• Symbol cleaning on DATA rows only (headers remain intact)\n" +
                    "• Flexible date parsing & normalized output date format\n" +
                    "• Periodic outputs: Monthly (single file) or Weekly (split Monday–Sunday, W1..Wn)\n" +
                    "• Data-driven filenames (MMM.yyyy-BaseName-Calc[-Wn]) + auto open result\n" +
                    "• Per-day calculations: OnlyMerge, Sum, Average, Min, Max\n" +
                    "• Multi-column filtering (exact / contains / startsWith)\n" +
                    "• Output column selection (DateIndex is always included)\n" +
                    "• Composite Unique Key (overrides DateIndex uniqueness)\n" +
                    "• Cancel button during processing, live status, optional GC flush";

                // Add to body
                body.Controls.Add(new Panel()); // spacer
                body.Controls.Add(line);
                body.Controls.Add(new Panel()); // spacer
                body.Controls.Add(creditWrap);
                body.Controls.Add(bullets);

                // ===== Footer =====
                footer.Dock = DockStyle.Bottom;
                footer.Height = 58;
                footer.Padding = new Padding(20, 8, 20, 12);
                footer.BackColor = Color.FromArgb(248, 250, 252);

                version.AutoSize = true;
                version.Font = new Font("Segoe UI", 9f);
                version.ForeColor = Color.DimGray;
                version.Text = "Version " + Application.ProductVersion;
                version.Location = new Point(20, 18);

                ok.Text = "OK";
                ok.Width = 110; ok.Height = 34;
                ok.Anchor = AnchorStyles.Right | AnchorStyles.Top;
                ok.Location = new Point(dlg.ClientSize.Width - ok.Width - 20, 12);
                ok.BackColor = Color.FromArgb(33, 150, 243);
                ok.ForeColor = Color.White;
                ok.FlatStyle = FlatStyle.Flat;
                ok.FlatAppearance.BorderSize = 0;
                ok.DialogResult = DialogResult.OK;

                footer.Controls.Add(version);
                footer.Controls.Add(ok);
                footer.Resize += (s, e3) =>
                {
                    ok.Left = footer.Width - ok.Width - 20;
                    ok.Top = (footer.Height - ok.Height) / 2;
                };

                // Compose
                dlg.Controls.Add(body);
                dlg.Controls.Add(footer);
                dlg.Controls.Add(header);
                dlg.AcceptButton = ok;

                dlg.ShowDialog(this);
            }
        }
    }
}
