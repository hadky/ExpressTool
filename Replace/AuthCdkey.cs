using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using xNet.AuthClient;
using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
namespace ExpressTools
{
   

      public partial class AuthCdkey : Form
        {
            // 假设的加密函数（需要根据实际情况实现）
            private void Cryption_XCrypto_Encoder(byte[] input, int inputLength, byte[] output, string passwd)
            {
                // 这里只是一个占位实现，实际需要加密逻辑
                Array.Copy(input, output, inputLength);
            }

            private void Cryption_XCrypto_Decoder(byte[] input, int inputLength, byte[] output, string passwd)
            {
                // 这里只是一个占位实现，实际需要解密逻辑
                Array.Copy(input, output, inputLength);
            }

            // 创建CDKEY
            private bool Authorize_APPLocal_Create(string lpszKeyFile, string lpszPasswd)
            {
                try
                {
                    XENGINE_AUTHORIZE_LOCAL st_AuthLocal = new XENGINE_AUTHORIZE_LOCAL();
                    // 假设的获取硬件序列号方法（需要根据实际情况实现）
                    SYSTEMAPI_SERIAL_INFOMATION stSdkSerial = new SYSTEMAPI_SERIAL_INFOMATION();
                    // st_SDKSerial = GetHardwareSerial();  // 实际获取硬件序列号的方法
                    st_AuthLocal.nPort = 5302;
                    st_AuthLocal.tszAddr.Append("http://app.xyry.org");
                    st_AuthLocal.st_AuthAppInfo.bInit = false;
                    st_AuthLocal.st_AuthAppInfo.nExecTime = 0;
                    st_AuthLocal.st_AuthAppInfo.tszAppName.Append("XEngine_Authorize");
                    st_AuthLocal.st_AuthAppInfo.tszAppVer.Append("V1.0.0.1");
                    st_AuthLocal.st_AuthRegInfo.enHWType = 1; // ENUM_AUTHORIZE_MODULE_HW_TYPE_BIOS
                    st_AuthLocal.st_AuthRegInfo.enRegType = 1; // ENUM_AUTHORIZE_MODULE_CDKEY_TYPE_TRY
                    st_AuthLocal.st_AuthRegInfo.enSerialType = 1; // ENUM_AUTHORIZE_MODULE_SERIAL_TYPE_TIME
                    st_AuthLocal.st_AuthRegInfo.enVModeType = 1; // ENUM_AUTHORIZE_MODULE_VERMODE_TYPE_LOCAL
                    st_AuthLocal.st_AuthRegInfo.nHasTime = 0;
                    st_AuthLocal.st_AuthRegInfo.tszCreateTime.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    st_AuthLocal.st_AuthRegInfo.tszHardware.Append(stSdkSerial.tszBoardSerial);
                    st_AuthLocal.st_AuthRegInfo.tszLeftTime.Append("0");
                    int nSerialCount = 3;
                    string[] pptszSerialList = Authorize_Serial_Create(nSerialCount, 9); // 假设的创建序列号方法（需要实现）
                    string tszSerialStr = pptszSerialList[0];
                    st_AuthLocal.st_AuthSerial.st_TimeLimit.nTimeCount = 5;
                    st_AuthLocal.st_AuthSerial.st_TimeLimit.tszTimeSerial.Append(pptszSerialList[0]);

                    st_AuthLocal.st_AuthSerial.st_DataLimit.bTimeAdd = false;
                    st_AuthLocal.st_AuthSerial.st_DataLimit.tszDataSerial.Append(pptszSerialList[1]);
                    DateTime st_LibTime = DateTime.Now;
                    st_LibTime = st_LibTime.AddYears(1);
                    st_AuthLocal.st_AuthSerial.st_DataLimit.tszDataTime.Append(st_LibTime.ToString("yyyy-MM-dd HH:mm:ss"));

                    st_AuthLocal.st_AuthSerial.st_UNLimit.tszUNLimitSerial.Append(pptszSerialList[2]);

                    st_AuthLocal.st_AuthUserInfo.tszUserName.Append("qyt");
                    st_AuthLocal.st_AuthUserInfo.tszUserContact.Append("486179@qq.com");

                    byte[] tszDECodecBuffer = Encoding.Unicode.GetBytes(JsonConvert.SerializeObject(st_AuthLocal));
                    byte[] tszENCodecBuffer = new byte[tszDECodecBuffer.Length];
                    Cryption_XCrypto_Encoder(tszDECodecBuffer, tszDECodecBuffer.Length, tszENCodecBuffer, lpszPasswd);

                    using (FileStream fs = new FileStream(lpszKeyFile, FileMode.Create, FileAccess.Write))
                    {
                        fs.Write(tszENCodecBuffer, 0, tszENCodecBuffer.Length);
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"创建CDKEY失败: {ex.Message}");
                    return false;
                }
            }

            // 打开CDKEY并且授权
            private bool Authorize_APPLocal_Auth(string lpszKeyFile, string lpszPasswd, string lpszSerialStr)
            {
                try
                {
                    XENGINE_AUTHORIZE_LOCAL stAuthLocal;
                    using (FileStream fs = new FileStream(lpszKeyFile, FileMode.Open, FileAccess.Read))
                    {
                        byte[] tszEnCodecBuffer = new byte[fs.Length];
                        fs.Read(tszEnCodecBuffer, 0, tszEnCodecBuffer.Length);

                        byte[] tszDeCodecBuffer = new byte[tszEnCodecBuffer.Length];
                        Cryption_XCrypto_Decoder(tszEnCodecBuffer, tszEnCodecBuffer.Length, tszDeCodecBuffer, lpszPasswd);

                        string json = Encoding.Unicode.GetString(tszDeCodecBuffer);
                        stAuthLocal = JsonConvert.DeserializeObject<XENGINE_AUTHORIZE_LOCAL>(json);
                    }

                    // 假设的用户注册验证方法（需要实现）
                    if (!Authorize_CDKey_UserRegister(stAuthLocal, lpszSerialStr))
                    {
                        Console.WriteLine($"序列号验证失败, 错误码: {Authorize_GetLastError()}");
                        return false;
                    }

                    byte[] tszDeCodecBufferAfter = Encoding.Unicode.GetBytes(JsonConvert.SerializeObject(stAuthLocal));
                    byte[] tszEnCodecBufferAfter = new byte[tszDeCodecBufferAfter.Length];
                    Cryption_XCrypto_Encoder(tszDeCodecBufferAfter, tszDeCodecBufferAfter.Length, tszEnCodecBufferAfter, lpszPasswd);

                    using (FileStream fs = new FileStream(lpszKeyFile, FileMode.Create, FileAccess.Write))
                    {
                        fs.Write(tszEnCodecBufferAfter, 0, tszEnCodecBufferAfter.Length);
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"授权CDKEY失败: {ex.Message}");
                    return false;
                }
            }

            // 验证CDkey
            private bool Authorize_APPLocal_Auth(string lpszKeyFile, string lpszPasswd)
            {
                try
                {
                    XENGINE_AUTHORIZE_LOCAL stAuthLocal;
                    using (FileStream fs = new FileStream(lpszKeyFile, FileMode.Open, FileAccess.Read))
                    {
                        byte[] tszEnCodecBuffer = new byte[fs.Length];
                        fs.Read(tszEnCodecBuffer, 0, tszEnCodecBuffer.Length);

                        byte[] tszDeCodecBuffer = new byte[tszEnCodecBuffer.Length];
                        Cryption_XCrypto_Decoder(tszEnCodecBuffer, tszEnCodecBuffer.Length, tszDeCodecBuffer, lpszPasswd);

                        string json = Encoding.Unicode.GetString(tszDeCodecBuffer);
                        stAuthLocal = JsonConvert.DeserializeObject<XENGINE_AUTHORIZE_LOCAL>(json);
                    }

                    // 假设的获取剩余时间方法（需要实现）
                    if (!Authorize_CDKey_GetLeftTimer(stAuthLocal))
                    {
                        byte[] tszDeCodecBufferAfter = Encoding.Unicode.GetBytes(JsonConvert.SerializeObject(stAuthLocal));
                        byte[] tszEnCodecBufferAfter = new byte[tszDeCodecBufferAfter.Length];
                        Cryption_XCrypto_Encoder(tszDeCodecBufferAfter, tszDeCodecBufferAfter.Length, tszEnCodecBufferAfter, lpszPasswd);

                        using (FileStream fs = new FileStream(lpszKeyFile, FileMode.Create, FileAccess.Write))
                        {
                            fs.Write(tszEnCodecBufferAfter, 0, tszEnCodecBufferAfter.Length);
                        }

                        Console.WriteLine("验证失败");
                        return false;
                    }

                    // 假设的获取硬件序列号方法（需要实现）
                    SYSTEMAPI_SERIAL_INFOMATION stSdkSerial = new SYSTEMAPI_SERIAL_INFOMATION();
                    // st_SDKSerial = GetHardwareSerial();

                    if (1 != stAuthLocal.st_AuthRegInfo.enVModeType) // ENUM_AUTHORIZE_MODULE_VERMODE_TYPE_LOCAL
                    {
                        Console.WriteLine("CDKEY不支持本地验证");
                        return false;
                    }

                    if (1 != stAuthLocal.st_AuthRegInfo.enHWType) // ENUM_AUTHORIZE_MODULE_HW_TYPE_BIOS
                    {
                        Console.WriteLine("CDKEY序列号类型不正确");
                        return false;
                    }

                    if (!Equals(stSdkSerial.tszBoardSerial, stAuthLocal.st_AuthRegInfo.tszHardware.ToString()))
                    {
                        Console.WriteLine("CDKEY序列号验证失败");
                        return false;
                    }

                    byte[] tszDeCodecBufferAfterFinal = Encoding.Unicode.GetBytes(JsonConvert.SerializeObject(stAuthLocal));
                    byte[] tszEnCodecBufferAfterFinal = new byte[tszDeCodecBufferAfterFinal.Length];
                    Cryption_XCrypto_Encoder(tszDeCodecBufferAfterFinal, tszDeCodecBufferAfterFinal.Length, tszEnCodecBufferAfterFinal, lpszPasswd);

                    using (FileStream fs = new FileStream(lpszKeyFile, FileMode.Create, FileAccess.Write))
                    {
                        fs.Write(tszEnCodecBufferAfterFinal, 0, tszEnCodecBufferAfterFinal.Length);
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"验证CDKEY失败: {ex.Message}");
                    return false;
                }
            }

            // 假设的获取硬件序列号方法（需要根据实际情况实现）
            private SYSTEMAPI_SERIAL_INFOMATION GetHardwareSerial()
            {
                SYSTEMAPI_SERIAL_INFOMATION st_SDKSerial = new SYSTEMAPI_SERIAL_INFOMATION();
                // 实际获取硬件序列号的逻辑
                st_SDKSerial.tszBoardSerial = new StringBuilder("1234567890");
                return st_SDKSerial;
            }

            // 假设的创建序列号方法（需要实现）
            private string[] Authorize_Serial_Create(int nSerialCount, int nLength)
            {
                string[] serialList = new string[nSerialCount];
                // 实际创建序列号的逻辑
                for (int i = 0; i < nSerialCount; i++)
                {
                    serialList[i] = "XAUTH" + i.ToString();
                }
                return serialList;
            }

            // 假设的用户注册验证方法（需要实现）
            private bool Authorize_CDKey_UserRegister(XENGINE_AUTHORIZE_LOCAL st_AuthLocal, string lpszSerialStr)
            {
                return true; // 占位实现
            }

            // 假设的获取剩余时间方法（需要实现）
            private bool Authorize_CDKey_GetLeftTimer(XENGINE_AUTHORIZE_LOCAL st_AuthLocal)
            {
                return true; // 占位实现
            }

            // 假设的获取最后错误码方法（需要实现）
            private long Authorize_GetLastError()
            {
                return 0; // 占位实现
            }

            public AuthCdkey()
            {
                InitializeComponent();
            }

            private void AuthCdkey_Load(object sender, EventArgs e)
            {
                // 测试代码
                string lpszFileStr = @"D:\XEngine_Authorize\XEngine_Apps\Debug\cd.key";
                string lpszPasswd = "123123";

                if (!Authorize_APPLocal_Create(lpszFileStr, lpszPasswd))
                {
                    MessageBox.Show("创建CDKEY失败");
                    return;
                }

                if (!Authorize_APPLocal_Auth(lpszFileStr, lpszPasswd))
                {
                    MessageBox.Show("授权CDKEY失败");
                    return;
                }

                for (int i = 0; i < 10; i++)
                {
                    if (!Authorize_APPLocal_Auth(lpszFileStr, lpszPasswd))
                    {
                        break;
                    }
                    Console.WriteLine("ok");
                }
            }
        }

        public class SYSTEMAPI_SERIAL_INFOMATION
        {
            public StringBuilder tszBoardSerial;

            public SYSTEMAPI_SERIAL_INFOMATION()
            {
                tszBoardSerial = new StringBuilder(256);
            }
        }
}