using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Register
{
    public partial class FrmRegister : Form
    {
        private readonly Validate _reg = new Validate();
        internal RegInfo RegInfo;

        public FrmRegister()
        {
            InitializeComponent();
        }

        private void FrmActive_Load(object sender, EventArgs e)
        {
            txtMachineCode.Text = _reg.MachineCode;
            openFileDialog1.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            Clipboard.SetDataObject(txtMachineCode.Text);
        }

        private void btnActive_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                var strReg = File.ReadAllText(openFileDialog1.FileName, Encoding.Default);
                if (!_reg.CheckReg(strReg, true, out RegInfo)) return;
                File.WriteAllText(AppDomain.CurrentDomain.BaseDirectory + "key.lic", strReg, Encoding.Default);
                MessageBox.Show("注册成功！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
        }

        private void btnHelp_Click(object sender, EventArgs e)
        {
            MessageBox.Show("请联系微信获取软件授权文件！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}