using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using xNet;
using xNet.Extensions;
using xNet.Helper;

namespace Md5Crack
{
  public  class Smod5:SiteCrack
    {
        public override List<string> Md5Crack(string md5)
        {
          
           var proxy= ProxyManager.GetProxy();
            _client.Proxy = proxy;
            Lab1:
            AddClientIp();
            //   _client.Get("https://somd5.com/batch.html");
            _client.Referer = "https://somd5.com/batch.html";
            var rsp= _client.Get("https://somd5.com/captcha/clicaptcha.php?1505538910084");
            var captcha = string.Empty;
            if (rsp.ContentType.Equals("image/jpeg"))
            {
                var bytes = rsp.ToBytes();
                while (true)
                { 
                    var lst = ImageComparer.ImageCrack(bytes.ToImage());
                    if (lst.Count != 2)
                    {
                        Thread.Sleep(1000);
                        goto Lab1;
                    }
                    captcha = $"{lst[0].X}.39996337890625,{lst[0].Y}.80000114440918 - {lst[1].X}.39996337890625,{lst[1].Y}.80000114440918;350;200";
                    var urlParams = new RequestParams
                    {
                        ["do"] = "check",
                        ["info"] = captcha
                    };
                    AddClientIp();
                    _client.AddHeader("X-Requested-With", "XMLHttpRequest"); 
                    _client.Referer = "https://somd5.com/batch.html";
                    rsp = _client.Post(new Uri("https://somd5.com/captcha/clicaptcha.php"), urlParams);
                    if (rsp.ContentType.Equals("image/jpeg"))
                    {
                        bytes = rsp.ToBytes();
                        Thread.Sleep(1000);
                        continue;
                    }

                    var txt = rsp.ToString().Trim();
                    if (!txt.Equals("1"))
                    {
                        Thread.Sleep(1000);
                        goto Lab1;

                    }
                    else
                    {
                        break;
                    }
                }
            }

            else
            {
                var b = rsp.ToString();
                return new List<string>();
            }
          
            
            var retLst = new List<string>();
            if (md5.Length == 32)
            {
                _client.Referer = "https://somd5.com/";
                var urlParams2 = new RequestParams
                { 
                    ["t"] = "0", 
                    ["hash"] = md5,
                    ["captcha"] = captcha
                };
                AddClientIp();
                var text = _client.Post(new Uri("https://somd5.com/search.php "), urlParams2).ToString();
                var pass = Parser.Parse(text, @"\{""data"":""(.*?)"",""err"":0,""type"":""md5""\}");
                if (!pass.IsNullOrEmpty())
                {
                    retLst.Add(md5 + ":" + pass);
                } 
            }
            else
            {
                _client.Referer = "https://somd5.com/batch.html";
                var urlParams2 = new RequestParams
                {
                    ["web"] = "1",
                    ["hashtype"] = "0",
                    ["u"] = "1",
                    ["hash"] = md5,
                    ["captcha"] = captcha
                };
                AddClientIp();
                var text = _client.Post(new Uri("https://somd5.com/batch.php"), urlParams2).ToString();
                var lines = text.XSplit("\r", false).ToList();

                for (int i = 0; i < lines.Count - 2; i++)
                {
                    var pass = lines[i + 1].Trim();
                    if (pass.IsNullOrEmpty()) pass = "未查到";
                    retLst.Add(lines[i].Trim() + ":" + pass);
                    i++;
                }

                var last = lines[lines.Count - 2].XSplit(" ");
                var pass2 = "未查到";
                if (last.Length == 2)
                {
                    pass2 = last[1].Trim();
                }
                retLst.Add(last[0].Trim() + ":" + pass2);
            }
           
            return retLst;
        } 
        //
    }
}
