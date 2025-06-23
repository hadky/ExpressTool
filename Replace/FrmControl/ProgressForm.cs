 

    using System;
using System.Drawing;
using System.Windows.Forms;

namespace ExpressTools
{
    public partial class ProgressForm : Form
    {

        private volatile bool _isCancellationRequested;

        public bool IsCancellationRequested => _isCancellationRequested;

        public event Action CancellationRequested;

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

        // 添加此方法以重置取消状态
        public void ResetCancellation()
        {
            _isCancellationRequested = false;
            btnCancel.Enabled = true;
            btnCancel.Text = "取消";
        }



        public ProgressForm()
        {
            InitializeComponent();
            SetupAdditionalSettings();
        }

        private void SetupAdditionalSettings()
        {
            // 设置进度条范围
            progressBar1.Minimum = 0;
            progressBar1.Maximum = 100;
            progressBar1.Value = 0;

 
            // 设置字体（可选）
            this.Font = new Font("Microsoft YaHei", 9F, FontStyle.Regular, GraphicsUnit.Point);
        }

        /// <summary>
        /// 更新进度显示
        /// </summary>
        /// <param name="percentage">进度百分比(0-100)</param>
        /// <param name="status">状态描述</param>
        public void UpdateProgress(int percentage, string status)
        {
            // 确保线程安全
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int, string>(UpdateProgress), percentage, status);
                return;
            }

            // 限制百分比范围
            percentage = Math.Max(0, Math.Min(100, percentage));

            // 更新控件
            progressBar1.Value = percentage;
            lblStatus.Text = status;
            lblPercentage.Text = $"{percentage}%";
            this.Text = $"导入进度 - {percentage}%";

            // 强制刷新界面
            this.Update();
        }


       

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 如果用户点击关闭按钮，视为取消操作
            if (e.CloseReason == CloseReason.UserClosing)
            {
                _isCancellationRequested = true;
            }
            base.OnFormClosing(e);
        }

        /// <summary>
        /// 完成时调用的方法
        /// </summary>
        public void Complete(string message = "导入完成")
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<string>(Complete), message);
                return;
            }

            lblStatus.Text = message;
            btnCancel.Text = "关闭";
            this.DialogResult = DialogResult.OK;
        }
    }
}