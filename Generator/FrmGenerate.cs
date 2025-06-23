using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using CustomSkin.Windows.Forms;
using Register;

namespace Generator
{
    public partial class FrmGenerate : FormBase
    {
        private RSACryption rsa = new RSACryption();
        private JavaScriptSerializer convert = new JavaScriptSerializer();

        //此处私钥需要通过rsa.RSAKey()来进行生成，与Register项目中公钥是一对
        private readonly string privateKey = @"
<RSAKeyValue><Modulus>1UjkZCJnqYpMOpTg4bLQxxfc1l4y1Avw2BFZ16spueeVv6bEG/7vJdLSG/gB/5kadEwC5B/JfpHJYrFLYMsrL82qzsi9d12+wmqyW4olo1ctRUxw7DA40woGhzDO0CujDx+SR1+sZFo4+6O43g2gr83IhGA/aom/0J3a5cFC3Ek=</Modulus><Exponent>AQAB</Exponent><P>9+YCMgvV6NE99OEVpEcOv6XozTofZbA/kJzSSJfGLWY5xRjbX/pDuWCmPYimIN/72U81NI25IjU/EYX6vzTX8w==</P><Q>3EFLfi0afk0Vn5p0esY5ifKKT8nrK+31cZ0yD91KSGbtKgt2DlAbE9sqWjfzCfe4pCgHco9A+j1INqWRBPZl0w==</Q><DP>hpClinMgR8QlhKMWM1mbKO8vow+08Wct6hsmjt9MZWKDY3ktxDi+wIc1VluyClBrjrfPYtq3r1kGBkYbKeXOfw==</DP><DQ>c9UbALZzsmyTrKYsD81jwTp+psuIFEhGxoNnKpS0VjNbEruIUKqsMtsWAPBfrqRKxHoQwJy6DWBhM+wKwlNa5Q==</DQ><InverseQ>3QtGi0Pj/S6x4WRu8fr7N1CWQ2Mk7alwjOFVaGH2vs69inQP8WbbWj8rv8Eh+uwUJDnFYi6xtkHds8Z6Q45o5g==</InverseQ><D>DE+710fhIfk4szz6yixvPr7S4ZDocDMMQPynafqYWwHSNBDlSxRpK47C0Bh9zQpCa6ojlJV9JRA3RrojNsAjivDXNXF73OqJkjxNR8Nd0Yu0JnnUWCW2mR6sIHVqoNVXNqLtBgBb/yQHTR/QwfExVshpGLHIGiNFDdGjYJdqcJ0=</D></RSAKeyValue>
";

        public FrmGenerate()
        {
            InitializeComponent();
        }

        private void FrmGenerate_Load(object sender, EventArgs e)
        {
          // string privateKey, publicKey;
          //rsa.RSAKey(out privateKey, out publicKey);
            dateTimePicker1.Value = DateTime.Now;
            saveFileDialog1.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
        }

        private void btnGenerateFile_Click(object sender, EventArgs e)
        {
            if (saveFileDialog1.ShowDialog(this) == DialogResult.OK)
            {
                RegInfo regInfo = new RegInfo();
                RegBaseInfo baseInfo = new RegBaseInfo
                {
                    MachineCode = txtMachineCode.Text,
                    OrganizationCode = txtOrgCode.Text,
                    OrganizationName = txtOrganization.Text,
                    ExpiryDate = dateTimePicker1.Value.ToString("yyyy-MM-dd HH:mm:ss")
                };
                regInfo.RegBase = baseInfo;
                regInfo.Signature = rsa.SignatureFormatter(privateKey, rsa.GetHash(convert.Serialize(baseInfo)));
                File.WriteAllText(saveFileDialog1.FileName,
                    Convert.ToBase64String(Encoding.Default.GetBytes(convert.Serialize(regInfo))),
                    Encoding.Default);
                CustomSkin.Windows.Forms.MessageBox.Show("生成成功！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
