using System;
using System.Net;
using System.Net.WebSockets;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace authTest
{
    // 定义网络类型枚举
    public enum NetType
    {
        TCP,
        WebSocket,
        HTTP
    }

    // AuthClient 类，实现 IDisposable 接口以便资源清理
    public class AuthClient : IDisposable
    {
        // 服务器地址
        private readonly string _serverAddress;

        // 服务器端口
        private readonly int _port;

        // 网络类型
        internal readonly NetType _netType;

        // 是否启用加密
        private readonly bool _enableCrypto;

        // 加密密码
        private readonly string _cryptoPassword;

        // WebSocket 客户端实例
        internal ClientWebSocket _webSocket;

        // TCP 客户端实例
        internal TcpClient _tcpClient;

        // TCP 网络流
        internal NetworkStream _tcpStream;

        // HTTP 头部信息字典
        private readonly Dictionary<string, string> _httpHeaders = new Dictionary<string, string>();

        // 取消令牌源
        internal readonly CancellationTokenSource _cts = new CancellationTokenSource();

        // 客户端地址标识
        private string _clientAddr;

        // 认证令牌
        private string _token;

        // 用户名
        internal string _userName;

        // 心跳定时器
        private Timer _heartbeatTimer;

        // 记录最后一次心跳响应时间
        private DateTime _lastHeartbeatAckTime = DateTime.MinValue;

        // 消息接收事件委托
        public delegate void MessageReceivedEventHandler(string message);

        // 消息接收事件
        public event MessageReceivedEventHandler MessageReceived;

        // 连接成功事件委托
        public delegate void ConnectionSuccessEventHandler(string connectionInfo);

        // 连接成功事件
        public event ConnectionSuccessEventHandler ConnectionSuccess;

        // 连接断开事件委托
        public delegate void ConnectionDisconnectEventHandler(string disconnectReason);

        // 连接断开事件
        public event ConnectionDisconnectEventHandler ConnectionDisconnect;

        // 错误消息事件委托
        public delegate void ErrorOccurredEventHandler(string errorMessage);

        // 错误状态改变事件
        public event ErrorOccurredEventHandler ErrorOccurred;

        // 处理消息接收事件，触发订阅的方法
        internal void OnMessageReceived(string message)
        {
            MessageReceived?.Invoke(message);
        }

        // 处理连接成功事件，触发订阅的方法
        internal void OnConnectionSuccess(string connectionInfo)
        {
            ConnectionSuccess?.Invoke(connectionInfo);
        }

        // 处理连接断开事件，触发订阅的方法
        internal void OnConnectionDisconnect(string disconnectReason)
        {
            ConnectionDisconnect?.Invoke(disconnectReason);
        }

        // 错误消息事件委托，触发订阅的方法
        internal void OnErrorOccurred(string errorMessage)
        {
            ErrorOccurred?.Invoke(errorMessage);
        }

        // 构造函数，初始化 AuthClient 实例
        public AuthClient(string serverAddress, int port, NetType netType, bool enableCrypto = false, string cryptoPassword = "")
        {
            _serverAddress = serverAddress;
            _port = port;
            _netType = netType;
            _enableCrypto = enableCrypto;
            _cryptoPassword = cryptoPassword;
            _clientAddr = $"{Guid.NewGuid()}";
        }

        // 连接到服务器的异步方法
        public async Task ConnectAsync()
        {
            switch (_netType)
            {
                case NetType.TCP:
                    await ConnectTcpAsync();
                    break;
                case NetType.WebSocket:
                    await ConnectWebSocketAsync();
                    break;
                case NetType.HTTP:
                    // HTTP不需要保持连接，此处不做处理
                    break;
            }

           // StartHeartbeat();
        }

        // TCP 连接的异步方法
        private async Task ConnectTcpAsync()
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(_serverAddress, _port);
            _tcpStream = _tcpClient.GetStream();
            string connectionInfo = $"TCP客户端：{_clientAddr}，进入服务器";
            OnConnectionSuccess(connectionInfo);
            //_ = ReceiveTcpMessagesAsync();
        }

        // WebSocket 连接的异步方法
        private async Task ConnectWebSocketAsync()
        {
            _webSocket = new ClientWebSocket();
            var uri = new Uri($"ws://{_serverAddress}:{_port}");
            await _webSocket.ConnectAsync(uri, _cts.Token);
            string connectionInfo = $"WS客户端：{_clientAddr}，握手成功";
            OnConnectionSuccess(connectionInfo);
            _ = ReceiveWebSocketMessagesAsync();
        }

        // 接收 TCP 消息的异步方法
        private async Task ReceiveTcpMessagesAsync()
        {
            var buffer = new byte[4096];
            try
            {
                while (_tcpClient.Connected)
                {
                    var bytesRead = await _tcpStream.ReadAsync(buffer, 0, buffer.Length, _cts.Token);
                    if (bytesRead == 0) break;

                    var message = ProcessReceivedMessage(buffer, bytesRead);
                    if (message == "HEARTBEAT_ACK")
                    {
                        _lastHeartbeatAckTime = DateTime.Now;
                        OnMessageReceived("心跳响应已收到" + "HEARTBEAT_ACK");
                    }
                    else
                    {
                        OnMessageReceived("心跳响应已收到" +message);
                    }
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"TCP连接错误: {ex.Message}");
            }
            finally
            {
                string disconnectReason = $"TCP连接断开（可能因错误：{"未知原因"}）";
                OnConnectionDisconnect(disconnectReason);
                await DisconnectAsync(1);
            }
        }

        // 接收 WebSocket 消息的异步方法
        private async Task ReceiveWebSocketMessagesAsync()
        {
            var buffer = new byte[4096];
            try
            {
                while (_webSocket.State == WebSocketState.Open)
                {
                    var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        string disconnectReason = "WebSocket收到关闭请求";
                        OnConnectionDisconnect(disconnectReason);
                        await DisconnectAsync(1);
                        break;
                    }

                    var message = ProcessReceivedMessage(buffer, result.Count);
                    if (message == "HEARTBEAT_ACK")
                    {
                        _lastHeartbeatAckTime = DateTime.Now;
                        OnMessageReceived("心跳响应已收到");
                    }
                    else
                    {
                        OnMessageReceived(message);
                    }
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"WebSocket连接错误: {ex.Message}");
            }
            finally
            {
                string disconnectReason = $"WebSocket连接断开（可能因错误：{  "未知原因"}）";
                OnConnectionDisconnect(disconnectReason);
                await DisconnectAsync(1);
            }
        }

        // 处理接收到的消息（包括解密）
        private string ProcessReceivedMessage(byte[] buffer, int length)
        {
            if (_enableCrypto)
            {
                var decrypted = XCryptoDecrypt(buffer, length, _cryptoPassword);
                return Encoding.UTF8.GetString(decrypted);
            }

            return Encoding.UTF8.GetString(buffer, 0, length);
        }

        // 发送消息的异步方法
        public async Task SendAsync(string message)
        {
            switch (_netType)
            {
                case NetType.TCP:
                    await SendTcpAsync(message);
                    break;
                case NetType.WebSocket:
                    await SendWebSocketAsync(message);
                    break;
                case NetType.HTTP:
                    await SendHttpAsync(message);
                    break;
            }
        }

        // 发送 TCP 消息的异步方法
        private async Task SendTcpAsync(string message)
        {
            if (!_tcpClient.Connected)
            {
                OnErrorOccurred("TCP客户端未连接");
                return;
            }

            try
            {
                var (data, length) = PrepareSendData(message);
                await _tcpStream.WriteAsync(data, 0, length, _cts.Token);
                OnMessageReceived($"TCP发送成功: {message}");
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"TCP发送失败: {ex.Message}");
            }
        }

        // 发送 WebSocket 消息的异步方法
        private async Task SendWebSocketAsync(string message)
        {
            if (_webSocket?.State != WebSocketState.Open)
            {
                OnErrorOccurred("WebSocket未连接");
                return;
            }

            try
            {
                var (data, length) = PrepareSendData(message);
                await _webSocket.SendAsync(new ArraySegment<byte>(data, 0, length), WebSocketMessageType.Text, true, _cts.Token);
                OnMessageReceived($"WebSocket发送成功: {message}");
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"WebSocket发送失败: {ex.Message}");
            }
        }

        // 发送 HTTP 消息的异步方法
        private async Task SendHttpAsync(string message)
        {
            try
            {
                var (data, length) = PrepareSendData(message);
                using (var client = new WebClient())
                {
                    foreach (var header in _httpHeaders) client.Headers.Add(header.Key, header.Value);

                    var response = await client.UploadDataTaskAsync(
                        $"http://{_serverAddress}:{_port}", "POST", data);

                    var responseText = _enableCrypto
                        ? Encoding.UTF8.GetString(XCryptoDecrypt(response, response.Length, _cryptoPassword))
                        : Encoding.UTF8.GetString(response);

                    OnMessageReceived($"HTTP发送成功，响应: {responseText}");
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"HTTP发送失败: {ex.Message}");
            }
        }

        // 准备要发送的数据（包括加密）
        private (byte[] data, int length) PrepareSendData(string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            if (_enableCrypto)
            {
                var encrypted = XCryptoEncrypt(bytes, bytes.Length, _cryptoPassword);
                return (encrypted, encrypted.Length);
            }

            return (bytes, bytes.Length);
        }

        // 启动心跳定时器
        private void StartHeartbeat()
        {
            _heartbeatTimer = new Timer(async _ =>
            {
                try
                {
                    await SendAsync("HEARTBEAT");
                    OnMessageReceived("心跳发送成功");

                    if (_lastHeartbeatAckTime == DateTime.MinValue ||
                        (DateTime.Now - _lastHeartbeatAckTime).TotalSeconds > 60)
                    {
                        OnConnectionDisconnect("心跳超时"); 
                        await ReconnectAsync();
                    }
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"心跳发送失败: {ex.Message}");
                }
            }, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        }

        // 断开连接的异步方法
        public async Task DisconnectAsync(int leaveType = 0)
        {
            _heartbeatTimer?.Dispose();

            string leaveReason;
            // 修改为传统 switch 语句以解决 C# 版本问题
            switch (leaveType)
            {
                case 0:
                    leaveReason = "正常断开";
                    break;
                case 1:
                    leaveReason = "心跳断开";
                    break;
                default:
                    leaveReason = "未知断开原因";
                    break;
            }

            try
            {
                switch (_netType)
                {
                    case NetType.TCP:
                        _tcpStream?.Dispose();
                        _tcpClient?.Dispose();
                        break;
                    case NetType.WebSocket:
                        if (_webSocket?.State == WebSocketState.Open)
                            await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, leaveReason, CancellationToken.None);
                        _webSocket?.Dispose();
                        break;
                }

                string disconnectInfo = $"客户端：{_clientAddr}，离开服务器，离开方式: {leaveReason}";
                OnConnectionDisconnect(disconnectInfo);
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"断开连接时出错: {ex.Message}");
            }
        }

        // 重新连接的异步方法
        private async Task ReconnectAsync()
        {
            await DisconnectAsync(1);
            await ConnectAsync();
        }

        // 使用 AES 加密数据
        private byte[] XCryptoEncrypt(byte[] data, int length, string password)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(password.PadRight(32, ' ').Substring(0, 32));
                aes.IV = new byte[16];

                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(data, 0, length);
                }
            }
        }

        // 使用 AES 解密数据
        private byte[] XCryptoDecrypt(byte[] data, int length, string password)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(password.PadRight(32, ' ').Substring(0, 32));
                aes.IV = new byte[16];

                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(data, 0, length);
                }
            }
        }

        // 设置认证信息
        public void SetAuthInfo(string token, string userName)
        {
            _token = token;
            _userName = userName;
            _httpHeaders["X-Token"] = token;
            _httpHeaders["X-User"] = userName;
        }

        // 实现 IDisposable 接口的 Dispose 方法，清理资源
        public void Dispose()
        {
            _heartbeatTimer?.Dispose();
            _tcpStream?.Dispose();
            _tcpClient?.Dispose();
            _webSocket?.Dispose();
            _cts.Dispose();
        }
    }
}