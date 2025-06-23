// AuthClientExtensions.cs
using System;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace authTest
{
 

    // 扩展方法类，用于添加登录相关功能
    public static class AuthClientExtensions
    {
        // 发送登录请求的扩展方法
        public static async Task SendLoginRequest(this AuthClient client, string username, string password, int deviceType = 1)
        {
            try
            {
                var header = new byte[16];
                BitConverter.GetBytes(0x55AA55AA).CopyTo(header, 0);
                BitConverter.GetBytes(1).CopyTo(header, 4);
                BitConverter.GetBytes(1001).CopyTo(header, 8);
                BitConverter.GetBytes(0xAA55AA55).CopyTo(header, 12);
                var authData = new
                {
                    enDeviceType = deviceType,
                    tszUserName = username,
                    tszUserPass = CalculateMd5(password)
                };
                var authJson = JsonConvert.SerializeObject(authData);
                var authBytes = Encoding.UTF8.GetBytes(authJson);
                var message = new byte[header.Length + authBytes.Length];
                Array.Copy(header, 0, message, 0, header.Length);
                Array.Copy(authBytes, 0, message, header.Length, authBytes.Length);

                switch (client._netType)
                {
                    case NetType.TCP:
                        if (client._tcpClient.Connected)
                        {
                            await client._tcpStream.WriteAsync(message, 0, message.Length);
                            client.OnMessageReceived("登录请求已发送");
                        }
                        else
                        {
                            client.OnConnectionDisconnect("TCP客户端未连接，无法发送登录请求");
                        }
                        break;
                    case NetType.WebSocket:
                        if (client._webSocket.State == WebSocketState.Open)
                        {
                            await client._webSocket.SendAsync(new ArraySegment<byte>(message), WebSocketMessageType.Text, true, client._cts.Token);
                            client.OnMessageReceived("登录请求已发送");
                        }
                        else
                        {
                            client.OnConnectionDisconnect("WebSocket未连接，无法发送登录请求");
                        }
                        break;
                    case NetType.HTTP:
                        client.OnConnectionDisconnect("HTTP协议登录功能未实现");
                        break;
                }
            }
            catch (Exception ex)
            {
                client.OnMessageReceived($"发送登录请求失败: {ex.Message}");
            }
        }

        // 计算 MD5 值的方法
        private static string CalculateMd5(string input)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = md5.ComputeHash(inputBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
