using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace xNet.Ocrs.OcrProviders
{
    /// <summary>
    ///     手工打码信息
    /// </summary>
    public class FormOcr : IOcr
    {
        private static readonly object obj_lock = new object();
        private static readonly ManualResetEvent mre = new ManualResetEvent(false);
        private static frmVerifyCode view;
        private static string captcha;

        public FormOcr(string codeType = "9999")
        {
            CodeType = codeType;
            Initialized = true;
        }

        public string CodeType { get; }

        /// <summary>
        ///     手工输码
        /// </summary>
        /// <param name="imageBytes"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public string DoOcr(byte[] imageBytes, out string id)
        {
            // string data;
            id = "0";
            try
            {
                lock (obj_lock)
                {
                    if (view == null)
                    {
                        new Thread(ViewCreate).Start();
                        while (view == null || !view.IsLoaded)
                        {
                            Thread.Sleep(10);
                        }
                    }
                    mre.Reset();
                    view.Invoke(new Action<byte[]>(view.SetImage), imageBytes); 
                    mre.WaitOne();
                    //  data = captcha;
                }
            }
            catch (Exception ex)
            {
                view?.Invoke(new Action<string>(view.SetTitle), "其它平台已输入或者已经超时");
                Thread.Sleep(1500);
                view?.Invoke(new Action(view.Close));
            }
            return captcha;
        }

        public void ReportError(string id)
        {
        }

        public bool Initialized { get; set; }

        public int GetBalance()
        {
            throw new NotImplementedException();
        }

        private void ViewCreate()
        {
            view = new frmVerifyCode();
            view.FormClosing += delegate { view = null; };
            view.CaptchaCompleted += delegate(object s, EventArgs<string> e)
            {
                captcha = e.Data;
                mre.Set();
            };
            view.ShowDialog();
        }

        internal class frmVerifyCode : Form
        {
            private IContainer components;
            private int idleTickCount;
            private Label label1;
            private Label label2;
            private NumericUpDown nudTime;
            private Panel panel1;
            private PictureBox pictureBox1;
            private TableLayoutPanel tableLayoutPanel1;
            private TextBox textBox1;
            private Timer timer1;

            public frmVerifyCode()
            {
                InitializeComponent();
            }

            public bool IsLoaded { get; private set; }
            public event EventHandler<EventArgs<string>> CaptchaCompleted;

            protected override void OnLoad(EventArgs e)
            {
                base.OnLoad(e);
                IsLoaded = true;
                Activate();
                textBox1.Focus();
            }

            protected override void OnClosed(EventArgs e)
            {
                CaptchaCompleted?.Invoke(this, new EventArgs<string>(textBox1.Text));
                base.OnClosed(e);
            }

            private void timer1_Tick(object sender, EventArgs e)
            {
                if (IsForegroundWindow())
                {
                    idleTickCount = 0;
                    return;
                }
                if (idleTickCount == 0)
                {
                    idleTickCount = Environment.TickCount;
                    return;
                }
                if (Environment.TickCount > idleTickCount + nudTime.Value*1000m)
                {
                    Close();
                }
            }

            public void SetTitle(string name)
            {
                Text = name;
            }
            private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
            {
                if (pictureBox1.Image == null)
                {
                    e.Handled = true;
                    return;
                }
                if (e.KeyChar == '\r')
                {
                    CaptchaCompleted?.Invoke(this, new EventArgs<string>(textBox1.Text));
                    idleTickCount = Environment.TickCount;
                    pictureBox1.Image = null;
                    textBox1.Text = "";
                }
            }

            public void SetImage(byte[] image)
            {
                using (var memoryStream = new MemoryStream(image))
                {
                    textBox1.Text = "";
                    pictureBox1.Image = Image.FromStream(memoryStream);
                    if (pictureBox1.Image.Width < pictureBox1.Width && pictureBox1.Image.Height < pictureBox1.Height)
                    {
                        pictureBox1.SizeMode = PictureBoxSizeMode.CenterImage;
                    }
                    else
                    {
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                    Activate();
                }
            }

            /// <summary>
            ///     是否当前窗口
            /// </summary>
            /// <returns></returns>
            private bool IsForegroundWindow()
            {
                var value = IntPtr.Zero;
                try
                {
                    value = GetForegroundWindow();
                }
                catch
                {
                }
                return value == Handle;
            }

            [DllImport("user32.dll")]
            private static extern IntPtr GetForegroundWindow();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    components?.Dispose();
                }
                base.Dispose(disposing);
            }

            private void InitializeComponent()
            {
                components = new Container();
                pictureBox1 = new PictureBox();
                timer1 = new Timer(components);
                textBox1 = new TextBox();
                tableLayoutPanel1 = new TableLayoutPanel();
                panel1 = new Panel();
                label2 = new Label();
                nudTime = new NumericUpDown();
                label1 = new Label();
                ((ISupportInitialize) pictureBox1).BeginInit();
                tableLayoutPanel1.SuspendLayout();
                panel1.SuspendLayout();
                ((ISupportInitialize) nudTime).BeginInit();
                SuspendLayout();
                // 
                // pictureBox1
                // 
                pictureBox1.BorderStyle = BorderStyle.FixedSingle;
                pictureBox1.Dock = DockStyle.Fill;
                pictureBox1.Location = new Point(3, 3);
                pictureBox1.Name = "pictureBox1";
                pictureBox1.Size = new Size(366, 128);
                pictureBox1.SizeMode = PictureBoxSizeMode.CenterImage;
                pictureBox1.TabIndex = 5;
                pictureBox1.TabStop = false;
                // 
                // timer1
                // 
                timer1.Enabled = true;
                timer1.Interval = 1000;
                timer1.Tick += timer1_Tick;
                // 
                // textBox1
                // 
                textBox1.Dock = DockStyle.Top;
                textBox1.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
                textBox1.Location = new Point(3, 137);
                textBox1.Name = "textBox1";
                textBox1.Size = new Size(366, 26);
                textBox1.TabIndex = 6;
                textBox1.KeyPress += textBox1_KeyPress;
                // 
                // tableLayoutPanel1
                // 
                tableLayoutPanel1.ColumnCount = 1;
                tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                tableLayoutPanel1.Controls.Add(textBox1, 0, 1);
                tableLayoutPanel1.Controls.Add(pictureBox1, 0, 0);
                tableLayoutPanel1.Controls.Add(panel1, 0, 2);
                tableLayoutPanel1.Dock = DockStyle.Fill;
                tableLayoutPanel1.Location = new Point(0, 0);
                tableLayoutPanel1.Name = "tableLayoutPanel1";
                tableLayoutPanel1.RowCount = 3;
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
                tableLayoutPanel1.Size = new Size(372, 193);
                tableLayoutPanel1.TabIndex = 7;
                // 
                // panel1
                // 
                panel1.Controls.Add(label2);
                panel1.Controls.Add(nudTime);
                panel1.Controls.Add(label1);
                panel1.Dock = DockStyle.Fill;
                panel1.Location = new Point(3, 166);
                panel1.Name = "panel1";
                panel1.Size = new Size(366, 24);
                panel1.TabIndex = 7;
                // 
                // label2
                // 
                label2.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                label2.AutoSize = true;
                label2.Font = new Font("Microsoft Sans Serif", 10.5F, FontStyle.Regular, GraphicsUnit.Point, 0);
                label2.ForeColor = SystemColors.ControlText;
                label2.Location = new Point(226, 4);
                label2.Name = "label2";
                label2.Size = new Size(134, 17);
                label2.TabIndex = 10;
                label2.Text = @"秒内无操作自动关闭";
                label2.TextAlign = ContentAlignment.TopCenter;
                // 
                // nudTime
                // 
                nudTime.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                nudTime.Font = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
                nudTime.Location = new Point(180, 2);
                nudTime.Maximum = new decimal(new[]
                {
                    1000,
                    0,
                    0,
                    0
                });
                nudTime.Minimum = new decimal(new[]
                {
                    5,
                    0,
                    0,
                    0
                });
                nudTime.Name = "nudTime";
                nudTime.Size = new Size(45, 22);
                nudTime.TabIndex = 9;
                nudTime.Value = new decimal(new[]
                {
                    60,
                    0,
                    0,
                    0
                });
                // 
                // label1
                // 
                label1.AutoSize = true;
                label1.Font = new Font("Microsoft Sans Serif", 10.5F, FontStyle.Regular, GraphicsUnit.Point, 0);
                label1.ForeColor = Color.Blue;
                label1.Location = new Point(4, 5);
                label1.Name = "label1";
                label1.Size = new Size(120, 17);
                label1.TabIndex = 8;
                label1.Text = @"敲回车提交验证码";
                label1.TextAlign = ContentAlignment.TopCenter;
                // 
                // frmVerifyCode
                // 
                AutoScaleDimensions = new SizeF(6F, 12F);
                AutoScaleMode = AutoScaleMode.Font;
                ClientSize = new Size(372, 193);
                Controls.Add(tableLayoutPanel1);
                Location = new Point(360, 210);
                MaximizeBox = false;
                MaximumSize = new Size(380, 220);
                MinimizeBox = false;
                MinimumSize = new Size(380, 220);
                Name = "frmVerifyCode";
                Text = @"请输入验证码";
                TopMost = true;
                ((ISupportInitialize) pictureBox1).EndInit();
                tableLayoutPanel1.ResumeLayout(false);
                tableLayoutPanel1.PerformLayout();
                panel1.ResumeLayout(false);
                panel1.PerformLayout();
                ((ISupportInitialize) nudTime).EndInit();
                ResumeLayout(false);
                StartPosition = FormStartPosition.CenterScreen;
            }
        }
    }

    public class EventArgs<T> : EventArgs
    {
        public EventArgs(T data)
        {
            Data = data;
        }

        public T Data { get; }
    }
}