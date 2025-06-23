using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Ocrs.OcrProviders
{
    public class DaMa2 : OcrProviderBase
    {
        public DaMa2(string username, string userpass, string codeType = "200")
        {
            UserName = username;
            UserPass = userpass;
            CodeType = codeType;
            SoftId = "7073";
            Init("XRens云购", "b408850851b4cab8bde1181bcfcbedb7");
            ErrDef = new Dictionary<string, string>
                {
                    {"-1", "软件名错误"},
                    {"-2", "软件ID填写错误"},
                    {"-3", "验证码地址错误"},
                    {"-4", "Cookie参数错误"},
                    {"-5", "Referer参数错误"},
                    {"-6", "验证码长度错误"},
                    {"-7", "验证码类型ID错误"},
                    {"-8", "输出参数指针无效"},
                    {"-9", "超时参数设置错误"},
                    {"-10", "无效软件"},
                    {"-11", "缓冲区太小"},
                    {"-12", "其它参数错误"},
                    {"-100", "用户已存在"},
                    {"-101", "余额不足"},
                    {"-102", "用户名不存在"},
                    {"-103", "密码错误"},
                    {"-104", "QQ号填写错误"},
                    {"-105", "邮箱填写错误"},
                    {"-106", "电话号码错误"},
                    {"-107", "无效动态码发送模式"},
                    {"-108", "无效充值卡卡号"},
                    {"-109", "动态验证码当日发送次数超限"},
                    {"-110", "动态码过期"},
                    {"-111", "用户被禁止使用该软件"},
                    {"-112", "需要输入动态验证码"},
                    {"-201", "用户未登录"},
                    {"-202", "用户已登录"},
                    {"-203", "无效请求ID"},
                    {"-204", "无效验证码ID"},
                    {"-205", "超时没有取到验证码识别结果"},
                    {"-206", "未初始化"},
                    {"-207", "重复初始化"},
                    {"-208", "软件无效"},
                    {"-209", "需要重新登录"},
                    {"-210", "非法用户"},
                    {"-211", "请求太频繁"},
                    {"-301", "配置错误"},
                    {"-302", "网络错误"},
                    {"-303", "下载验证码文件失败"},
                    {"-304", "连接服务器失败"},
                    {"-305", "内存溢出"},
                    {"-306", "网络故障"},
                    {"-307", "服务器返回的错误"},
                    {"-308", "版本错误"},
                    {"-309", "打开文件失败"}
                };
            var rint = Login2(UserName, UserPass);
            if (rint == 0)
            {
                var result = 0u;
                QueryBalance(ref result);
                Logger.Default.Info($"打码兔登录成功>>余额{result}");
                Initialized = (int) result > 10; 
            }
            else
            {
                ThrowIfError(rint);
            }
        }

        public override string DoOcr(byte[] imageBytes, out string id)
        {
            var stringBuilder = new StringBuilder(255);
            var getImageFormat = imageBytes.ToImage().GetImageExtension();

            var num = DecodeBufSync(imageBytes, (uint) imageBytes.Length, getImageFormat, 120,
                (uint) CodeType.ToInt32(200), stringBuilder);
            id = num.ToString();
            ThrowIfError(num); 
            return stringBuilder.ToString();
        }


        public override void ReportError(string id)
        {
            if (id.ToInt32() != 0)
            {
                ReportResult((uint) id.ToLong(), 0);
            }
        }

        #region 错误代码

        #endregion

        #region Apis

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int Init(string softwareName, string softwareID);

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern void Uninit();

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int Login2(string pszUserName, string pszUserPassword);

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int Logoff();

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int ReadInfo(StringBuilder pszUserName, StringBuilder pszQQ,
            StringBuilder pszTelNo, StringBuilder pszEmail, ref int pDyncSendMode);

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int DecodeBuf(
            byte[] pImageData, uint dwDataLen, string pszExtName,
            byte ucVerificationCodeLen, ushort usTimeout,
            uint ulVCodeTypeID,
            ref uint pulRequestID);

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int DecodeBufSync(byte[] pImageData, uint dwDataLen, string pszExtName, ushort usTimeout,
            uint ulVCodeTypeID, StringBuilder pszVCodeText);

        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int ReportResult(uint ulVCodeID, int bCorrect);


        [DllImport("CrackCaptchaAPI.dll", CharSet = CharSet.Ansi)]
        public static extern int QueryBalance(ref uint pulBalance);

        #endregion
    }
}