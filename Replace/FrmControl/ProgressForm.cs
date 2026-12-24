using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ExpressTools.UI;

namespace ExpressTools
{
    public partial class ProgressForm : Form
    {
        private volatile bool _isCancellationRequested;

        public bool IsCancellationRequested => _isCancellationRequested;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TitlePrefix { get; set; } = "导入进度";

        public event Action CancellationRequested;

        public ProgressForm()
        {
            InitializeComponent();
            SetupAdditionalSettings();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (!_isCancellationRequested)
            {
                _isCancellationRequested = true;
                btnCancel.Enabled = false;
                btnCancel.Text = "取消中...";
                CancellationRequested?.Invoke();
            }
        }

        public void ResetCancellation()
        {
            _isCancellationRequested = false;
            btnCancel.Enabled = true;
            btnCancel.Text = "取消";
        }

        private void SetupAdditionalSettings()
        {
            progressBar1.Minimum = 0;
            progressBar1.Maximum = 100;
            progressBar1.Value = 0;
            Font = UiTheme.FontBody;
            lblPercentage.Font = UiTheme.FontBodyBold;
            UiTheme.StyleSecondaryButton(btnCancel, 30);
        }

        public void UpdateProgress(int percentage, string status)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<int, string>(UpdateProgress), percentage, status);
                return;
            }

            percentage = Math.Max(0, Math.Min(100, percentage));
            progressBar1.Value = percentage;
            lblStatus.Text = status;
            lblPercentage.Text = $"{percentage}%";
            Text = $"{TitlePrefix} - {percentage}%";
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !_isCancellationRequested)
            {
                _isCancellationRequested = true;
                CancellationRequested?.Invoke();
            }
            base.OnFormClosing(e);
        }

        public void Complete(string message = "导入完成")
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Complete), message);
                return;
            }

            lblStatus.Text = message;
            btnCancel.Text = "关闭";
            btnCancel.Enabled = true;
            DialogResult = DialogResult.OK;
        }
    }
}
