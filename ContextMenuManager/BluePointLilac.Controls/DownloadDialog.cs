using BluePointLilac.Methods;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace BluePointLilac.Controls
{
    sealed class DownloadDialog : CommonDialog
    {
        public string Text { get; set; }
        public string Url { get; set; }
        public string FilePath { get; set; }
        public string ExpectedSha256 { get; set; }
        public override void Reset() { }

        protected override bool RunDialog(IntPtr hwndOwner)
        {
            using(Process process = Process.GetCurrentProcess())
            using(DownloadForm frm = new DownloadForm())
            {
                frm.Url = this.Url;
                frm.Text = this.Text;
                frm.FilePath = this.FilePath;
                frm.ExpectedSha256 = this.ExpectedSha256;
                return frm.ShowDialog() == DialogResult.OK;
            }
        }

        sealed class DownloadForm : Form
        {
            UAWebClient client;
            string downloadTempPath;

            public DownloadForm()
            {
                this.SuspendLayout();
                this.Font = SystemFonts.MessageBoxFont;
                this.FormBorderStyle = FormBorderStyle.FixedSingle;
                this.MinimizeBox = this.MaximizeBox = this.ShowInTaskbar = false;
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                this.Controls.AddRange(new Control[] { pgbDownload, btnCancel });
                this.Load += (sender, e) => DownloadFile(Url, FilePath);
                this.InitializeComponents();
                this.ResumeLayout();
            }

            readonly ProgressBar pgbDownload = new ProgressBar
            {
                Width = 200.DpiZoom(),
                Maximum = 100
            };
            readonly Button btnCancel = new Button
            {
                DialogResult = DialogResult.Cancel,
                Text = ResourceString.Cancel,
                AutoSize = true
            };

            public string Url { get; set; }
            public string FilePath { get; set; }
            public string ExpectedSha256 { get; set; }

            private void InitializeComponents()
            {
                int a = 20.DpiZoom();
                pgbDownload.Left = pgbDownload.Top = btnCancel.Top = a;
                pgbDownload.Height = btnCancel.Height;
                btnCancel.Left = pgbDownload.Right + a;
                this.ClientSize = new Size(btnCancel.Right + a, btnCancel.Bottom + a);
            }

            private void DownloadFile(string url, string filePath)
            {
                try
                {
                    if(!Uri.TryCreate(url, UriKind.Absolute, out Uri downloadUri) ||
                        downloadUri.Scheme != Uri.UriSchemeHttps)
                    {
                        MessageBox.Show("The download address is invalid or insecure.", this.Text,
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        this.DialogResult = DialogResult.Cancel;
                        return;
                    }

                    string directory = Path.GetDirectoryName(filePath);
                    if(string.IsNullOrWhiteSpace(directory)) throw new IOException("The download path is invalid.");
                    Directory.CreateDirectory(directory);
                    downloadTempPath = Path.Combine(directory,
                        Path.GetFileName(filePath) + "." + Guid.NewGuid().ToString("N") + ".download");
                    client = new UAWebClient();
                    client.DownloadProgressChanged += (sender, e) =>
                    {
                        int value = Math.Max(0, Math.Min(100, e.ProgressPercentage));
                        this.Text = $"Downloading: {value}%";
                        pgbDownload.Value = value;
                    };
                    client.DownloadFileCompleted += (sender, e) =>
                    {
                        if(e.Cancelled || e.Error != null)
                        {
                            TryDeleteFile(downloadTempPath);
                            if(e.Error != null)
                            {
                                MessageBox.Show(e.Error.Message, this.Text,
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                            this.DialogResult = DialogResult.Cancel;
                            return;
                        }

                        if(!File.Exists(downloadTempPath) || new FileInfo(downloadTempPath).Length == 0)
                        {
                            TryDeleteFile(downloadTempPath);
                            MessageBox.Show("The downloaded file is empty.", this.Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            this.DialogResult = DialogResult.Cancel;
                            return;
                        }
                        if(!string.IsNullOrWhiteSpace(ExpectedSha256) &&
                            !HashMatches(downloadTempPath, ExpectedSha256))
                        {
                            TryDeleteFile(downloadTempPath);
                            MessageBox.Show("The downloaded file failed integrity verification.", this.Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            this.DialogResult = DialogResult.Cancel;
                            return;
                        }
                        try
                        {
                            if(File.Exists(filePath)) File.Replace(downloadTempPath, filePath, null);
                            else File.Move(downloadTempPath, filePath);
                        }
                        catch(Exception error)
                        {
                            TryDeleteFile(downloadTempPath);
                            MessageBox.Show(error.Message, this.Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            this.DialogResult = DialogResult.Cancel;
                            return;
                        }
                        this.DialogResult = DialogResult.OK;
                    };
                    client.DownloadFileAsync(downloadUri, downloadTempPath);
                }
                catch(Exception e)
                {
                    TryDeleteFile(downloadTempPath);
                    MessageBox.Show(e.Message, this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.DialogResult = DialogResult.Cancel;
                }
            }

            private static void TryDeleteFile(string filePath)
            {
                try
                {
                    if(File.Exists(filePath)) File.Delete(filePath);
                }
                catch { }
            }

            private static bool HashMatches(string filePath, string expectedHash)
            {
                string normalized = expectedHash.Trim();
                if(normalized.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    normalized = normalized.Substring("sha256:".Length);
                if(normalized.Length != 64) return false;
                using(SHA256 sha256 = SHA256.Create())
                using(FileStream stream = File.OpenRead(filePath))
                {
                    byte[] hash = sha256.ComputeHash(stream);
                    string actual = BitConverter.ToString(hash).Replace("-", "");
                    return string.Equals(actual, normalized, StringComparison.OrdinalIgnoreCase);
                }
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                if(client != null && client.IsBusy) client.CancelAsync();
                if(DialogResult != DialogResult.OK) TryDeleteFile(downloadTempPath);
                if(client != null) client.Dispose();
                base.OnFormClosing(e);
            }

            protected override void OnLoad(EventArgs e)
            {
                if(this.Owner == null && Form.ActiveForm != this) this.Owner = Form.ActiveForm;
                if(this.Owner == null) this.StartPosition = FormStartPosition.CenterScreen;
                else
                {
                    this.TopMost = this.Owner.TopMost;
                    this.StartPosition = FormStartPosition.CenterParent;
                }
                base.OnLoad(e);
            }
        }
    }
}
