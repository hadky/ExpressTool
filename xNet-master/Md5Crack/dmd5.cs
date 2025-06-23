using System;
using System.Collections.Generic;
using xNet;
using xNet.Helper;
using xNet.Logging;

namespace Md5Crack
{
    public class Dmd5 : SiteCrack
    {
        public override List<string> Md5Crack(string md5)
        {
            var ret = new List<string>();
            var urlParams = new RequestParams
            {
                ["hash"] = md5
            };
            Function.IgnoreException(() =>
            {
                AddClientIp();
                var txt = _client
                    .Post(new Uri("http://www.dmd5.com/md5UtilForBatchCrack.jsp?hashtype=1&cracktype=normal"),
                        urlParams).ToString().Trim();
                //IP不行了
                if (txt ==
                    "193796e2190700ee97e97d4c9001c2ca5d101f78df7c9ee93d5bc7886d551a8766a34787e5becce423620b2fa8f778f97413"
                )
                {
                    Logger.Default.Info("ip超限");
                    return;
                }
                ;
                var urlParams2 = new RequestParams
                {
                    ["md5"] = md5,
                    ["result"] = txt
                };
                var text = _client.Post(new Uri("http://www.dmd5.com/batch-decrypter.jsp"), urlParams2).ToString();
                var text2 = Parser.Parse(text, "\"form-control\">(.*?)</textarea></td>");
                ret = Parser.ParseList(text2, "([a-z 0-9]{32}:.*)", 1, true, false);
            }, 2); 
            return ret;
        }
    }
}