using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace authTest
{
    public partial class AuthForm : Form
    {
        private AuthClient _tcpClient;
        private AuthClient _wsClient;
        private AuthClient _httpClient;
        public AuthForm(Socket mSocket)
        {
            _mSocket = mSocket;
            InitializeComponent();
            InitializeControls();
        }


        public AuthForm( )
        { 
            InitializeComponent();
            InitializeControls();
        }

        public bool BRun = true;
        public bool BLogin = true;
        public bool BTimeOut = true;
        private readonly bool _bHeart = true;
        private long _xhToken = 0;
        private readonly int _nDyCode = 0;
        private Socket _mSocket;
        private Thread _clientThread;
   
 
        private void InitializeControls()
        {
            // Set default values
            txtUser.Text = "123123aa";
            txtPass.Text = "123123";
            txtSerial.Text = "XAUTH-XYRYD-NONN5-FSM45-XBLAZ-23475-28MNL-VUTJD-32956-AKF24";
            txtEmail.Text = "486179@qq.com";
            txtPhone.Text = "1366666666";
            txtID.Text = "511025111111111111";
            // Disable buttons that require connection first
            //  btnLogin.Enabled = false;
            btnNotice.Enabled = false;
            btnGetTime.Enabled = false;
        }

        private void Log(string message)
        {
            if (txtLog.InvokeRequired)
            {
                txtLog.Invoke(new Action(() => Log(message)));
                return;
            }

            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\r\n");
            txtLog.ScrollToCaret();
        }

        private string CalculateMd5(string input)
        {
            using (var md5 = MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = md5.ComputeHash(inputBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private void ClientThread()
        {
            var nTimeStart = DateTime.Now;
            while (BRun && _mSocket != null && _mSocket.Connected)
                try
                {
                    if (_mSocket.Available > 0)
                    {
                        var buffer = new byte[4096];
                        var bytesRead = _mSocket.Receive(buffer);
                        if (bytesRead > 0)
                        {
                            var receivedData = new byte[bytesRead];
                            Array.Copy(buffer, receivedData, bytesRead);

                            // Process protocol header (simplified)
                            if (bytesRead >= 16)
                            {
                                var unOperatorCode = BitConverter.ToInt32(receivedData, 4);
                                var token = BitConverter.ToInt64(receivedData, 8);
                                switch (unOperatorCode)
                                {
                                    // Login response
                                    case 1001:
                                    {
                                        BLogin = false;
                                        int wReserve = BitConverter.ToInt16(receivedData, 14);
                                        if (wReserve == 0)
                                        {
                                            _xhToken = token;
                                            Log("登录成功");
                                            Invoke(new Action(() =>
                                            {
                                                btnLogin.Enabled = false;
                                                btnNotice.Enabled = true;
                                                btnGetTime.Enabled = true;
                                            }));
                                        }
                                        else
                                        {
                                            Log($"登录失败, 错误: {wReserve}");
                                        }

                                        break;
                                    }
                                    // Timeout
                                    case 1002:
                                        BTimeOut = false;
                                        Log("用户过期");
                                        break;
                                    default:
                                        Log($"未知消息类型: {unOperatorCode}");
                                        break;
                                }
                            }
                        }
                    }

                    // Heartbeat
                    if (_bHeart && (DateTime.Now - nTimeStart).TotalSeconds > 2)
                    {
                        var heartbeat = new byte[16];
                        BitConverter.GetBytes(0x55AA55AA).CopyTo(heartbeat, 0);
                        BitConverter.GetBytes(3).CopyTo(heartbeat, 4);
                        BitConverter.GetBytes(3001).CopyTo(heartbeat, 8);
                        BitConverter.GetBytes(0xAA55AA55).CopyTo(heartbeat, 12);
                        _mSocket.Send(heartbeat);
                        nTimeStart = DateTime.Now;
                    }

                    Thread.Sleep(10);
                }
                catch (Exception ex)
                {
                    Log($"通信错误: {ex.Message}");
                    BRun = false;
                }

            if (_mSocket == null) return;
            _mSocket.Close();
            _mSocket = null;
        }

        private void ConnectToServer()
        {

         

            try
            {
                var serverIp = txtServerIP.Text;
                var port = int.Parse(txtPort.Text);
                BRun = true;
                _mSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                _mSocket.Connect(serverIp, port);

                if (_mSocket.Connected)
                {
                    Log("成功连接到服务器");
                    btnConnect.Enabled = false;
                    btnDisconnect.Enabled = true;
                    btnLogin.Enabled = true;
                    btnNotice.Enabled = true;
                    btnGetTime.Enabled = true;
                    _clientThread = new Thread(ClientThread)
                    {
                        IsBackground = true
                    };
                    _clientThread.Start();
                }
                else
                {
                    Log("连接服务器失败");
                }
            }
            catch (Exception ex)
            {
                Log($"连接错误: {ex.Message}");
            }
        }

        private void DisconnectFromServer()
        {
            BRun = false;
            if (_clientThread != null && _clientThread.IsAlive) _clientThread.Join(1000);

            if (_mSocket != null)
            {
                _mSocket.Close();
                _mSocket = null;
            }

            Log("已断开与服务器的连接");
            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            btnLogin.Enabled = false;
            btnNotice.Enabled = false;
            btnGetTime.Enabled = false;
        }

        private void SendLoginRequest()
        {
            try
            {
                var tszMsgBuffer = new byte[2048];

                // Protocol header
                var header = new byte[16];
                BitConverter.GetBytes(0x55AA55AA).CopyTo(header, 0);
                BitConverter.GetBytes(1).CopyTo(header, 4);
                BitConverter.GetBytes(1001).CopyTo(header, 8);
                BitConverter.GetBytes(0xAA55AA55).CopyTo(header, 12);

                // 动态码
                var authData = new
                {
                    enDeviceType = 1,
                    tszUserName = txtUser.Text,
                    tszUserPass = CalculateMd5(txtPass.Text), txtPass.Text,// ,
                  //  tszDCode = _nDyCode > 0 ? _nDyCode.ToString() : ""
                };
                var authJson = JsonConvert.SerializeObject(authData);
                var authBytes = Encoding.UTF8.GetBytes(authJson);
                Array.Copy(header, 0, tszMsgBuffer, 0, header.Length);
                Array.Copy(authBytes, 0, tszMsgBuffer, header.Length, authBytes.Length);
                _mSocket.Send(tszMsgBuffer, header.Length + authBytes.Length, SocketFlags.None);
                Log("登录请求已发送");
            }
            catch (Exception ex)
            {
                Log($"发送登录请求失败: {ex.Message}");
            }
        }


        private void MakeHttpRequest(string url, string method, JObject data)
        {
            try
            {
                using (var client = new WebClient())
                {
                    client.Headers[HttpRequestHeader.ContentType] = "application/json";
                    string response;

                    if (method == "GET")
                        response = client.DownloadString(url);
                    else
                        response = client.UploadString(url, method, data.ToString());

                    Log($"服务器响应:\n{response}");
                }
            }
            catch (Exception ex)
            {
                Log($"HTTP请求错误: {ex.Message}");
            }
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            ConnectToServer();
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            DisconnectFromServer();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {



            //http://IP:PORT/api?function=login&user=123123aa&pass=123123&device=36


            JObject userInfo = new JObject
            {
                ["tszUserName"] = txtUser.Text,
                ["tszUserPass"] = txtPass.Text,// CalculateMd5(txtPass.Text), // 如果需要加密
            };
            JObject userTable = new JObject
            {
                ["tszHardCode"] = "2FDWAD02JD20250615",
                ["st_UserInfo"] = userInfo
            };
            JObject root = new JObject
            {
                ["st_UserTable"] = userTable
            };
            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/api?function=login&user={txtUser.Text}&pass={txtPass.Text}&device=2FDWAD02JD20250615", "GET", userInfo);

        }
     


       

        private void btnRegister_Click(object sender, EventArgs e)
        {
            JObject userInfo = new JObject
            {
                ["tszUserName"] = txtUser.Text,
                ["tszUserPass"] = txtPass.Text,// CalculateMd5(txtPass.Text), // 如果需要加密
                ["tszEMailAddr"] = txtEmail.Text,
                ["nPhoneNumber"] = long.Parse(txtPhone.Text),
                ["nIDNumber"] = long.Parse(txtID.Text),
                ["nUserLevel"] =20 // 用户等级
            };
            JObject userTable = new JObject
            {
                ["tszHardCode"] = "2FDWAD02JD20250615",
                ["st_UserInfo"] = userInfo
            };
            JObject root = new JObject
            {
                ["st_UserTable"] = userTable
            }; 
            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/auth/user/register", "POST", root);
        }




        private void btnPay_Click(object sender, EventArgs e)
        {
            var stJsonObject = new JObject();
            var stJsonRoot = new JObject();

            stJsonObject["tszSerialNumber"] = txtSerial.Text;
            stJsonObject["tszUserName"] = txtUser.Text;

            stJsonRoot["st_UserPay"] = stJsonObject;

            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/auth/user/pay", "POST", stJsonRoot);
        }

        private void btnDynamicCode_Click(object sender, EventArgs e)
        {
            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/api?function=dcode", "GET", null);
        }

        private void btnNotice_Click(object sender, EventArgs e)
        {
            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/api?function=notice&token={_xhToken}", "GET", null);
        }

        private void btnGetPass_Click(object sender, EventArgs e)
        {
            var stJsonObject = new JObject();
            var stJsonRoot = new JObject();

            stJsonObject["tszUserPass"] = CalculateMd5(txtPass.Text);
            stJsonObject["tszUserName"] = txtUser.Text;
            stJsonObject["tszEMailAddr"] = txtEmail.Text;
            stJsonObject["nPhoneNumber"] = long.Parse(txtPhone.Text);
            stJsonObject["nIDNumber"] = long.Parse(txtID.Text);

            stJsonRoot["st_UserInfo"] = stJsonObject;

            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/auth/user/pass", "POST", stJsonRoot);
        }

        private void btnGetTime_Click(object sender, EventArgs e)
        {
            var stJsonObject = new JObject();
            var stJsonRoot = new JObject();

            stJsonObject["tszUserName"] = txtUser.Text;
            stJsonObject["tszUserPass"] = CalculateMd5(txtPass.Text);

            stJsonRoot["st_UserAuth"] = stJsonObject;
            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/api?function=time&token={_xhToken}", "GET", stJsonRoot);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            var stJsonObject = new JObject();
            var stJsonRoot = new JObject(); 
            stJsonObject["tszUserPass"] = CalculateMd5(txtPass.Text);
            stJsonObject["tszUserName"] = txtUser.Text;
            stJsonObject["tszEMailAddr"] = txtEmail.Text;
            stJsonObject["nPhoneNumber"] = long.Parse(txtPhone.Text);
            stJsonObject["nIDNumber"] = long.Parse(txtID.Text);
            stJsonRoot["st_UserInfo"] = stJsonObject;
            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/auth/user/delete", "POST", stJsonRoot);
        }

        private void btnTry_Click(object sender, EventArgs e)
        {
            var stJsonObject = new JObject();
            var stJsonRoot = new JObject();

            stJsonObject["tszVSerial"] = "cpuid:11ssss2233";
            stJsonRoot["st_VERTemp"] = stJsonObject;

            MakeHttpRequest($"http://{txtServerIP.Text}:{txtPort.Text}/auth/user/try", "POST", stJsonRoot);
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
        }

        private void AuthForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            BRun = false;
            if (_clientThread != null && _clientThread.IsAlive) _clientThread.Join(1000);

            if (_mSocket != null) _mSocket.Close();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            var serverIp = txtServerIP.Text;
            var port = int.Parse(txtPort.Text);

            //创建TCP客户端实例并连接（示例参数，根据实际调整）
            _tcpClient = new AuthClient(serverIp, port, NetType.TCP, true, "123456");
            _tcpClient.SetAuthInfo(txtUser.Text, txtPass.Text);
            _ = _tcpClient.ConnectAsync();
   
            _tcpClient.MessageReceived += (message) =>
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action<string>(Log), message);
                }
                else
                {
                    Log(message);
                }
            };


            _tcpClient.ErrorOccurred += (message) =>
                {
                    if (this.InvokeRequired)
                    {
                        this.Invoke(new Action<string>(Log), message);
                    }
                    else
                    {
                        Log(message);
                    }
                };

            _tcpClient.ConnectionDisconnect += (status) =>
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action<string>(Log), status);

                }
                else
                {

                    Log(status);
                }
            };

            _tcpClient.ConnectionSuccess += (status) =>
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action<string>(Log), status);
                  
                }
                else
                {
                    _tcpClient.SendLoginRequest(txtUser.Text, txtPass.Text, 1);

                    Log(status);
                }
              
            }; 

        }
    }
}