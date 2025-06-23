using System;
using System.Drawing;
using System.Windows.Forms;

namespace xNet.Helper
{
    /// <summary>
    /// 界面控件操作工具
    /// </summary>
    public static class ControlHelper
    {
        /// <summary>
        /// 安全更新UI控件
        /// </summary>
        public static void SafeInvoke(this Control control, Action action)
        {
            if (control.IsDisposed || !control.IsHandleCreated) return;

            if (control.InvokeRequired)
                control.Invoke(action);
            else
                action();
        }

        /// <summary>
        /// 创建图片展示窗口
        /// </summary>
        public static Form CreateImagePreview(Image image)
        {
            var form = new Form
            {
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.SizableToolWindow
            };

            var pictureBox = new PictureBox
            {
                Image = image,
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            form.Controls.Add(pictureBox);
            form.ClientSize = new Size(800, 600);
            return form;
        }

        /// <summary>
        /// 创建用户控件窗口
        /// </summary>
        public static Form CreateControlForm(UserControl control, string title)
        {
            var form = new Form
            {
                Text = title,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterScreen
            };

            form.Size = control.Size;
            control.Dock = DockStyle.Fill;
            form.Controls.Add(control);

            return form;
        }
    }
}