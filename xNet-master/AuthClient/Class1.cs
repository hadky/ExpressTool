using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace xNet.AuthClient
{
    internal class AuthClient
    {
        private static bool bRun = true;
        private static bool bLogin = true;
        private static bool bTimeOut = true;
        private static bool bEncrypto = false;
        private static bool bHeart = true;
        private static long xhToken = 0;
        private static int nDYCode = 0;

        private static Socket m_Socket;
        private static string lpszUser = "123123aa";
        private static string lpszPass = "123123";
        private static string lpszSerial = "XAUTH-XYRYD-NONN5-FSM45-XBLAZ-23475-28MNL-VUTJD-32956-AKF24";
        private static string lpszEmail = "486179@qq.com";
        private static long nPhoneNumber = 1366666666;
        private static long nIDNumber = 511025111111111111; 
        private static void AuthClient_Thread()
        {
            var nTimeStart = DateTime.Now;
            while (bRun)
            {
                var buffer = new byte[4096];
                if (m_Socket.Available > 0)
                {
                    var bytesRead = m_Socket.Receive(buffer);
                    if (bytesRead > 0)
                    {
                        var receivedData = new byte[bytesRead];
                        Array.Copy(buffer, receivedData, bytesRead);

                        // Process protocol header (assuming first 16 bytes are header)
                        if (bytesRead >= 16)
                        {
                            // Parse header (simplified)
                            var unOperatorCode = BitConverter.ToInt32(receivedData, 4);
                            var xhToken = BitConverter.ToInt64(receivedData, 8);

                            if (unOperatorCode == 1001) // XENGINE_COMMUNICATION_PROTOCOL_OPERATOR_CODE_AUTH_REPLOGIN
                            {
                                bLogin = false;
                                int wReserve = BitConverter.ToInt16(receivedData, 14);
                                if (wReserve == 0)
                                {
                                    Console.WriteLine("登录成功");
                                    AuthClient.xhToken = xhToken;
                                }
                                else
                                {
                                    Console.WriteLine($"登录失败,错误:{wReserve}");
                                }
                            }
                            else if
                                (unOperatorCode == 1002) // XENGINE_COMMUNICATION_PROTOCOL_OPERATOR_CODE_AUTH_TIMEDOUT
                            {
                                bTimeOut = false;
                                Console.WriteLine("用户过期");
                            }
                            else
                            {
                                Console.WriteLine("不明白的类型");
                            }
                        }
                    }
                }

                if (bHeart && (DateTime.Now - nTimeStart).TotalSeconds > 2)
                {
                    // Send heartbeat
                    var heartbeat = new byte[16];
                    BitConverter.GetBytes(0x55AA55AA).CopyTo(heartbeat, 0); // Header
                    BitConverter.GetBytes(3).CopyTo(heartbeat, 4); // Heartbeat type
                    BitConverter.GetBytes(3001).CopyTo(heartbeat, 8); // Heartbeat code
                    BitConverter.GetBytes(0xAA55AA55).CopyTo(heartbeat, 12); // Tail

                    m_Socket.Send(heartbeat);
                    nTimeStart = DateTime.Now;
                }

                Thread.Sleep(10);
            }
        }

        private static string CalculateMD5(string input)
        {
            using (var md5 = MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = md5.ComputeHash(inputBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private static int AuthClient_Register()
        {
            var lpszUrl = "http://127.0.0.1:5302/auth/user/register";

            var st_JsonUserInfo = new JObject();
            var st_JsonUserTable = new JObject();
            var st_JsonRoot = new JObject();

            st_JsonUserInfo["tszUserPass"] = CalculateMD5(lpszPass);
            st_JsonUserInfo["tszUserName"] = lpszUser;
            st_JsonUserInfo["tszEMailAddr"] = lpszEmail;
            st_JsonUserInfo["nPhoneNumber"] = nPhoneNumber;
            st_JsonUserInfo["nIDNumber"] = nIDNumber;
            st_JsonUserInfo["nUserLevel"] = 1; // ENUM_XENGINE_PROTOCOLHDR_LEVEL_TYPE_USER

            st_JsonUserTable["tszHardCode"] = "2FDWAD02JD2091";
            st_JsonUserTable["st_UserInfo"] = st_JsonUserInfo;

            st_JsonRoot["st_UserTable"] = st_JsonUserTable;

            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                var response = client.UploadString(lpszUrl, "POST", st_JsonRoot.ToString());
                Console.WriteLine($"AuthClient_Register:\n{response}");
            }

            return 0;
        }

        private static int AuthClient_Pay()
        {
            var lpszUrl = "http://127.0.0.1:5302/auth/user/pay";

            var st_JsonObject = new JObject();
            var st_JsonRoot = new JObject();

            st_JsonObject["tszSerialNumber"] = lpszSerial;
            st_JsonObject["tszUserName"] = lpszUser;

            st_JsonRoot["st_UserPay"] = st_JsonObject;

            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                var response = client.UploadString(lpszUrl, "POST", st_JsonRoot.ToString());
                Console.WriteLine($"AuthClient_Pay:\n{response}");
            }

            return 0;
        }

        private static int AuthClient_DynamicCode()
        {
            var lpszUrl = "http://127.0.0.1:5302/api?function=dcode";

            using (var client = new WebClient())
            {
                var response = client.DownloadString(lpszUrl);
                var json = JObject.Parse(response);

                nDYCode = json["nDynamicCode"].Value<int>();
                xhToken = json["xhToken"].Value<long>();

                Console.WriteLine($"AuthClient_DynamicCode:\n{response}");
            }

            return 0;
        }

        private static int AuthClient_Login()
        {
            var tszMsgBuffer = new byte[2048];

            // Protocol header
            var header = new byte[16];
            BitConverter.GetBytes(0x55AA55AA).CopyTo(header, 0); // Header
            BitConverter.GetBytes(1).CopyTo(header, 4); // Auth type
            BitConverter.GetBytes(1001).CopyTo(header, 8); // Login code
            BitConverter.GetBytes(0xAA55AA55).CopyTo(header, 12); // Tail

            // Auth data
            var authData = new
            {
                enDeviceType = 1, // ENUM_PROTOCOL_FOR_DEVICE_TYPE_PC_WINDOWS
                tszUserName = lpszUser,
                tszUserPass = CalculateMD5(lpszPass),
                tszDCode = nDYCode > 0 ? nDYCode.ToString() : ""
            };

            var authJson = JsonConvert.SerializeObject(authData);
            var authBytes = Encoding.UTF8.GetBytes(authJson);

            // Combine header and data
            Array.Copy(header, 0, tszMsgBuffer, 0, header.Length);
            Array.Copy(authBytes, 0, tszMsgBuffer, header.Length, authBytes.Length);

            m_Socket.Send(tszMsgBuffer, header.Length + authBytes.Length, SocketFlags.None);

            while (bLogin) Thread.Sleep(100);

            return 0;
        }

        private static int AuthClient_Notice()
        {
            var tszURLStr = $"http://127.0.0.1:5302/api?function=notice&token={xhToken}";

            using (var client = new WebClient())
            {
                var response = client.DownloadString(tszURLStr);
                var json = JObject.Parse(response);

                foreach (var item in json["Array"])
                    Console.WriteLine($"AuthClient_Notice:\nID:{item["nID"]}:{item["tszContext"]}");
            }

            return 0;
        }

        private static int AuthClient_GetPass()
        {
            var lpszUrl = "http://127.0.0.1:5302/auth/user/pass";

            var st_JsonObject = new JObject();
            var st_JsonRoot = new JObject();

            st_JsonObject["tszUserPass"] = CalculateMD5(lpszPass);
            st_JsonObject["tszUserName"] = lpszUser;
            st_JsonObject["tszEMailAddr"] = lpszEmail;
            st_JsonObject["nPhoneNumber"] = nPhoneNumber;
            st_JsonObject["nIDNumber"] = nIDNumber;

            st_JsonRoot["st_UserInfo"] = st_JsonObject;

            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                var response = client.UploadString(lpszUrl, "POST", st_JsonRoot.ToString());
                Console.WriteLine($"AuthClient_GetPass:\n{response}");
            }

            return 0;
        }

        private static int AuthClient_GetTime()
        {
            var tszURLStr = $"http://127.0.0.1:5302/api?function=time&token={xhToken}";

            var st_JsonObject = new JObject();
            var st_JsonRoot = new JObject();

            st_JsonObject["tszUserName"] = lpszUser;
            st_JsonObject["tszUserPass"] = CalculateMD5(lpszPass);

            st_JsonRoot["st_UserAuth"] = st_JsonObject;

            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                var response = client.UploadString(tszURLStr, "GET", st_JsonRoot.ToString());
                Console.WriteLine($"AuthClient_GetTime:\n{response}");
            }

            return 0;
        }

        private static int AuthClient_Delete()
        {
            var lpszUrl = "http://127.0.0.1:5302/auth/user/delete";

            var st_JsonObject = new JObject();
            var st_JsonRoot = new JObject();

            st_JsonObject["tszUserPass"] = CalculateMD5(lpszPass);
            st_JsonObject["tszUserName"] = lpszUser;
            st_JsonObject["tszEMailAddr"] = lpszEmail;
            st_JsonObject["nPhoneNumber"] = nPhoneNumber;
            st_JsonObject["nIDNumber"] = nIDNumber;

            st_JsonRoot["st_UserInfo"] = st_JsonObject;

            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                var response = client.UploadString(lpszUrl, "POST", st_JsonRoot.ToString());
                Console.WriteLine($"AuthClient_Delete:\n{response}");
            }

            return 0;
        }

        private static int AuthClient_Try()
        {
            var lpszSerialNet = "cpuid:112233";
            var lpszUrl = "http://127.0.0.1:5302/auth/user/try";

            var st_JsonObject = new JObject();
            var st_JsonRoot = new JObject();

            st_JsonObject["tszVSerial"] = lpszSerialNet;
            st_JsonRoot["st_VERTemp"] = st_JsonObject;

            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                var response = client.UploadString(lpszUrl, "POST", st_JsonRoot.ToString());
                Console.WriteLine($"AuthClient_Try:\n{response}");
            }

            return 0;
        }

        private static void Main()
        {
            var lpszAddr = "127.0.0.1";
            var nPort = 5300;

            m_Socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            m_Socket.Connect(lpszAddr, nPort);

            var pSTDThread = new Thread(AuthClient_Thread);
            pSTDThread.Start();

            AuthClient_Register();
            AuthClient_Pay();
            AuthClient_DynamicCode();
            AuthClient_Login();
            AuthClient_Notice();
            AuthClient_GetPass();
            AuthClient_GetTime();

            Thread.Sleep(10000);
            AuthClient_Delete();
            AuthClient_Try();

            bRun = false;
            m_Socket.Close();
            pSTDThread.Join();
        }
    }
}