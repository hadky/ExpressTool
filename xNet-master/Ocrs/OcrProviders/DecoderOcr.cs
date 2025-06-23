using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using xNet.Extensions;
using xNet.Helper;

namespace xNet.Ocrs.OcrProviders
{
    public class DecoderOcr : IOcr

    {
        private readonly string _password = "xifan";
        private readonly string _username = "1055329123@qq.com";
        public string Baseurl = "http://api.decoder.so:1234/";

        public DecoderOcr(string codetype = "9999")
        { 
            CodeType = codetype;
            Initialized = true;
        }
       
        public string DoOcr(byte[] imageBytes, out string id)
        { 
            id = "0";
            var hash = GetMD5(_username + "|" + _password);
            var url = $"http://api.decoder.so:1234/ocr?usr={_username.UrlEncode()}&pwdhash={hash}&source=unknown3";
            var req = (HttpWebRequest) WebRequest.Create(url);
            req.Method = "POST";
            req.ContentLength = imageBytes.Length;
            req.GetRequestStream().Write(imageBytes, 0, imageBytes.Length);
            using (var rsp = (HttpWebResponse) req.GetResponse())
            {
                using (var reader = new StreamReader(rsp.GetResponseStream()))
                {
                    id = "1";
                    var json = reader.ReadToEnd();
                    var errortext = Parser.Parse(json, "\"error\" : \"(.*?)\"");

                    var text = Parser.Parse(json, "\"Text\":\"(.*?)\"");
                    id = "0";
                    return text;
                }
            }
        }

        public void ReportError(string id)
        {
        }

        public string CodeType { get; }

        public bool Initialized { get; private set; }

 
        public int GetBalance()
        {
            return 999999;
        }

        private string GetMD5(string txt)
        {
            var result = Encoding.Default.GetBytes(txt);
            MD5 md5 = new MD5CryptoServiceProvider();
            var output = md5.ComputeHash(result);
            return BitConverter.ToString(output).Replace("-", "").ToLower();
        }
    }
}