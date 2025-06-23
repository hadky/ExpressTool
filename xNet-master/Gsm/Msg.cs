using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace xNet.Gsm
{
    /// <summary>
    /// 短信猫串口接收到的短信息结构
    /// </summary>
    public class Msg
    {
        public Msg(String msgCenter, String phone, String text, DateTime time)
        {
            this.MsgCenter = msgCenter;
            this.Phone = phone;
            this.Text = text;
            this.Time = time;
        }
        public String MsgCenter { get; private set; }
        public String Phone { get; private set; }
        public String Text { get; private set; }
        public DateTime Time { get; private set; }

        public override string ToString()
        {
            return $"{this.Phone} : {this.Text}";
        }

        static string Decode7(String msg)
        {
            StringBuilder sb = new StringBuilder();
            string remind = "";
            for (int i = 0; i + 2 <= msg.Length; i += 2)
            {
                var s = msg.Substring(i, 2);
                int b = Convert.ToInt32(s, 16);
                var x2 = Convert.ToString(b, 2);
                while (x2.Length != 8)
                    x2 = "0" + x2;
                var v = x2.Substring(remind.Length + 1) + remind;
                if (remind.Length == 7) i -= 2;
                remind = x2.Substring(0, (remind.Length + 1) % 8);
                int b7 = Convert.ToInt32(v, 2);
                sb.Append((char)b7);
                if (remind.Length == 7)
                {
                    int b72 = Convert.ToInt32(remind, 2);
                    sb.Append((char)b72);
                    remind = "";
                }
            }
            if (remind.Length > 0)
            {
                int b73 = Convert.ToInt32(remind, 2);
                sb.Append((char)b73);
            }
            return sb.ToString();
        }

        static string Decode8(string msg)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i + 2 <= msg.Length; i += 2)
            {
                string s = msg.Substring(i, 2);
                int b = Convert.ToInt32(s, 16);
                sb.Append((char)b);
            }
            return sb.ToString();
        }

        static string Decode16(string msg)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i + 4 <= msg.Length; i += 4)
            {
                string s = msg.Substring(i, 4);
                int b = Convert.ToInt32(s, 16);
                sb.Append((char)b);
            }
            return sb.ToString();
        }

        private static string DecodeBytes(string msg, String scheme)
        {
            if (scheme == "00")
            {
                return Decode7(msg);
            }
            if (scheme == "04")
            {
                return Decode8(msg);
            }
            if (scheme == "08")
            {
                return Decode16(msg);
            }
            throw new Exception("unknown encoding scheme : " + scheme);
        }

        public static Msg Parse(String pdu)
        {
            pdu = Regex.Split(pdu, "OK").First();
            pdu = pdu.Replace("\r", "");
            int lenSCA = Convert.ToInt32(pdu.Substring(0, 2), 16) * 2;  //短消息中心占长度
            var msgCenter = ParityChange(pdu.Substring(4, lenSCA - 2))
                .TrimEnd('f', 'F');                                    //短信中心

            int lenOA = Convert.ToInt32(pdu.Substring(lenSCA + 4, 2), 16);
            lenOA += lenOA % 2;
            var phone = ParityChange(pdu.Substring(lenSCA + 8, lenOA))
                .TrimEnd('f', 'F');                                   //手机号码

            var timeStr = "20" + ParityChange(pdu.Substring(lenSCA + lenOA + 12, 12));
            var year = int.Parse(timeStr.Substring(0, 4));
            var month = int.Parse(timeStr.Substring(4, 2));
            var day = int.Parse(timeStr.Substring(6, 2));
            var hour = int.Parse(timeStr.Substring(8, 2));
            var min = int.Parse(timeStr.Substring(10, 2));
            var sec = int.Parse(timeStr.Substring(12, 2));
            string scheme = pdu.Substring(lenSCA + lenOA + 10, 2);
            var temp = pdu.Substring(lenSCA + lenOA+28);
            //var txt = DecodeBytes(pdu.Substring(lenSCA + lenOA + 28), scheme).TrimEnd('\0');//短信息内容
            var txt = DecodeBytes(temp, scheme).Replace('\0',' ');//短信息内容
            var dt = new DateTime(year, month, day, hour, min, sec);

            return new Msg(msgCenter, phone, txt, dt);
        }


        #region encoding


        /// <summary>
        /// 进行PUD USC2编码
        /// </summary>
        /// <param name="phone">手机号码</param>
        /// <param name="msg">短信内容</param>
        /// <returns>编码内容</returns>
        public static string EncodePDUUSC2(string phone, string msg)
        {
            if (msg.Length > 70)
                throw new Exception("短信长度超过70");
            string hexLen = phone.Length.ToString("X2");
            return "1100" + hexLen + "A1" + EncodePhone(phone) + "0008AA" + EncodeMsg(msg);
            //A1开始为91,这里替换为A1进行尝试
        }

        private static string EncodeMsg(string msg)
        {
            byte[] Bytes = Encoding.BigEndianUnicode.GetBytes(msg);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Bytes.Length; i++)
            {
                sb.Append(BitConverter.ToString(Bytes, i, 1));
            }
            var userData = sb.ToString();
            return (userData.Length / 2).ToString("X2") + userData;
        }

        private static string EncodePhone(string phone)
        {
            phone = phone.TrimStart('+');
            phone = ParityChange(phone);
            return phone;
        }

        private static string ParityChange(string str)
        {
            str += (str.Length % 2 == 1 ? "F" : "");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < str.Length; i += 2)
            {
                sb.Append(str[i + 1]);
                sb.Append(str[i]);
            }
            return sb.ToString();
        }

        #endregion
    }
}
