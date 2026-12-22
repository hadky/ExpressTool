using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Newtonsoft.Json;
using xNet.Extensions;
using xNet.Logging;
using xNet.Server;
using xNet.xNet.Helper;

namespace xNet.Helper
{
    public static class Utility
    {
        private const string //中国姓氏:
            CnlastNames =
                "王陈张李周杨吴黄刘徐朱胡沈潘章程方孙郑金叶汪何马赵林蒋俞姚许丁施高余谢董汤钱卢江蔡宋曹邱罗杜郭戴洪唐袁夏童肖姜傅范顾梅盛吕诸邵陆彭韩倪雷郎梁楼万龚储鲍严葛华应冯项崔魏毛阮邹喻曾邓熊任陶费凌虞裘涂苏翁莫卞史季康管黎孔田单娄宣钟饶鲁廖于韦甘石孟柳祝胥殷舒褚薛白向邬尚竺查谈贾温游谭开伍庄成沙柏郝秦尉麻詹赖裴颜尹巴乐厉谷易段钮骆笪阎缪臧樊操卜丰文水兰包平乔伊有牟邢劳来求沃芮闵欧郏柯贺闻桂耿戚符蓝路阚滕霍上卫干支牛计车左申艾仲刑匡印吉宇安戎毕池纪过佘冷时束花迟邰卓宓宗官庞於明练苗茅郁冒洑相郤郦钦奚席晋晏柴聂宿密屠常鄂惠琚窦简蒿阙穆濮";


        /// <summary>
        ///     男常用名
        /// </summary>
        private const string LastNameMale =
            "伟刚勇毅俊峰强军平保东文辉力明永健世广志义兴良海山仁波宁贵福生龙元全国胜学祥才发武新利清飞彬富顺信子杰涛昌成康星光天达安岩中茂进林有坚和彪博诚先敬震振壮会思群豪心邦承乐绍功松善厚庆磊民友裕河哲江超浩亮政谦亨奇固之轮翰朗伯宏言若鸣朋斌梁栋维启克伦翔旭鹏泽晨辰士以建家致树炎德行时泰盛雄琛钧冠策腾楠榕风航弘";

        /// <summary>
        ///     女常用名
        /// </summary>
        private const string LastNameFeMa =
            "秀娟英华慧巧美娜静淑惠珠翠雅芝玉萍红娥玲芬芳燕彩春菊兰凤洁梅琳素云莲真环雪荣爱妹霞香月莺媛艳瑞凡佳嘉琼勤珍贞莉桂娣叶璧璐娅琦晶妍茜秋珊莎锦黛青倩婷姣婉娴瑾颖露瑶怡婵雁蓓纨仪荷丹蓉眉君琴蕊薇菁梦岚苑婕馨瑗琰韵融园艺咏卿聪澜纯毓悦昭冰爽琬茗羽希宁欣飘育滢馥筠柔竹霭凝鱼晓欢霄枫芸菲寒伊亚宜可姬舒影荔枝思丽墨";


        private static object LockObj;

        private static string _mid;

        /// <summary>
        ///     随机因子
        /// </summary>
        private static readonly Random random;

        public static readonly string[] OrdinaryChinese;

        private static string _guid;

        private static List<Tuple<uint, uint>> _mainlandips;

        private static readonly string[] Phonestart =
        {
            "134", "135", "135", "135", "135", "135", "136", "137", "138", "138", "138", "138", "138", "138", "138",
            "138", "138", "138", "139", "150", "151", "152", "157", "158", "159", "187", "188", "130", "131", "132",
            "155", "156", "185", "186", "133", "153", "180", "189"
        };


        private static readonly string[] MailStrings =
        {
            "qq.com", "163.com", "foxmail.com", "hotmail.com", "126.com"
        };

        private static readonly string[] AddName =
        {
            "KTV", "书店", "俱乐部", "公司", "写字楼", "名烟名酒", "售后部", "商贸", "图书馆", "大厦", "大药房", "大酒店", "奶茶店",
            "实验小学", "家居", "家政", "宾馆", "小卖部", "小吃店", "山庄", "快餐店", "户外店", "拉面馆", "数码城", "文具店", "料理店",
            "旅馆", "旗舰店", "日化", "服装城", "水果店", "水果超市", "汽修", "汽车店", "汽配城", "泡菜馆", "洗浴", "洗车城", "游戏城",
            "理发店", "电器", "电子城", "电影院", "电玩城", "皮鞋城", "眼镜店", "维修店", "网吧", "羊肉馆", "美容院", "美食城", "茶庄",
            "药店", "超市", "足疗店", "酒吧", "酒店", "面馆", "鞋屋", "餐馆"
        };

        static Utility()
        {
            LockObj = new object();
            _mid = null;
            random = new Random((int) DateTime.Now.Ticks);
            OrdinaryChinese = GetOrdinaryChinese();
            _guid = "";
            _mainlandips = new List<Tuple<uint, uint>>();
        }

        #region 取新的Guid

        /// <summary>
        ///     取新的Guid
        /// </summary>
        /// <returns></returns>
        public static string NewGuid()
        {
            //return (Computer.Instance().GetCpuId() + "||" + Computer.Instance().MotboardModel + "||" +
            //        Computer.Instance().DiskId + "||" +
            //        Computer.Instance().MacAddress + "||" + Computer.Instance().ComputerName
            //    ).ToMD5();

            return Guid.NewGuid().ToString().ToUpper();
        }

        #endregion

        #region 等待指定的时间到达

        /// <summary>
        ///     等待指定的时间到达
        /// </summary>
        /// <param name="time"></param>
        /// <param name="f"></param>
        /// <param name="Msg"></param>
        public static void Wait(DateTime time, Action<string> f = null, string Msg = "")
        {
            while ((DateTime.Now - time).TotalMilliseconds < 0)
            {
                if (f != null)
                {
                    var dateTime = time - DateTime.Now;
                    var totalMilliseconds = dateTime.TotalMilliseconds/1000;
                    var hour = Convert.ToInt32(totalMilliseconds)/3600;
                    var num1 = Convert.ToInt32(totalMilliseconds - hour*3600)/60;
                    var num2 = Convert.ToInt32(totalMilliseconds - hour*3600 - num1*60);
                    var str = new[]
                    {Msg + "等待>>", hour.ToString("0"), "小时", num1.ToString("0"), "分", num2.ToString("0"), "秒"};

                    f(string.Concat(str));
                }
                Thread.Sleep(100);
            }
        }

        #endregion

        /// <summary>
        ///     将IP转化为数字表示
        /// </summary>
        /// <param name="ip"></param>
        /// <returns></returns>
        public static uint IPToUint(string ip)
        {
            var rs = ip.Split('.');
            if (rs.Count() != 4)
                throw new InvalidOperationException("ip格式不对");
            uint n = 0;
            for (var i = 0; i < 4; ++i)
            {
                n = n*255 + uint.Parse(rs[i]);
            }
            return n;
        }

        /// <summary>
        ///     将数字转结IP表示
        /// </summary>
        /// <param name="n"></param>
        /// <returns></returns>
        public static string UintToIP(uint n)
        {
            var ips = new string[4];
            for (var i = 0; i < 4; ++i)
            {
                ips[3 - i] = (n%255).ToString();
                n /= 255;
            }
            return string.Join(".", ips);
        }

        /// <summary>
        /// 弹出保存对话框，默认提供Excel和文本文件格式选项
        /// </summary>
        /// <param name="filter">文件筛选器字符串，默认为Excel和文本文件</param>
        /// <returns>用户选择的文件路径，取消操作则返回null</returns>
        public static string AskForSaveFile(string filter = "Excel文件(*.xlsx)|*.xlsx|文本文件(*.txt)|*.txt")
        {
            using (var saveDialog = new SaveFileDialog())
            {
                // 设置对话框属性
                saveDialog.Filter = filter;
                saveDialog.FilterIndex = 1; // 默认选择第一个筛选器
                saveDialog.RestoreDirectory = true; // 记住上次打开的目录
                saveDialog.OverwritePrompt = true; // 覆盖文件时提示

                //// 添加默认文件名（可选）
                //saveDialog.FileName = $"最优资费表_{DateTime.Now:yyyyMMdd}";

                // 显示对话框并返回结果
                return saveDialog.ShowDialog() == DialogResult.OK
                    ? saveDialog.FileName
                    : null;
            }
        }




        /// <summary>
        ///     弹出打开对话框 取消返回null
        /// </summary>
        /// <param name="title"></param>
        /// <param name="filter"></param>
        /// <returns></returns>
        public static string AskForOpenFile(string title, string filter = "文本文件(*.txt)|*.txt")
        {
            var dlg = new OpenFileDialog
            {
                Title = title,
                Filter = filter
            };
            return dlg.ShowDialog() == DialogResult.OK ? dlg.FileName : string.Empty;
        }

        /// <summary>
        ///     创新一个新的可以枚举的对象
        /// </summary>
        /// <param name="n"></param>
        /// <returns></returns>
        public static IEnumerable<int> Range(int n)
        {
            for (var i = 0; i < n; i++)
            {
                yield return i;
            }
        }

        /// <summary>
        ///     判断字符中是否存在指定的对象字符
        /// </summary>
        /// <param name="str"></param>
        /// <param name="ignoreCase"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        public static bool IsAny(string str, bool ignoreCase, params string[] args)
        {
            return IsAny(str, args.ToList(), ignoreCase);
        }

        /// <summary>
        ///     判断字符中是否存在指定的对象字符
        /// </summary>
        /// <param name="str"></param>
        /// <param name="ls"></param>
        /// <param name="ignoreCase"></param>
        /// <returns></returns>
        public static bool IsAny(string str, IEnumerable<string> ls, bool ignoreCase)
        {
            if (ignoreCase)
            {
                if (str != null)
                {
                    str = str.ToLower();
                }
                ls = from x in ls select x.ToLower();
            }
            if (ls.Any(l => l == str))
            {
                return true;
            }
            return false;
        }

        /// <summary>
        ///     检查数组里是否有参数为空
        /// </summary>
        /// <param name="strs"></param>
        /// <returns></returns>
        public static bool ContainsNullOrWhiteSpace(params string[] strs)
        {
            foreach (var str in strs)
            {
                if (string.IsNullOrWhiteSpace(str))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        ///     将传入的字符串中间部分字符替换成特殊字符
        /// </summary>
        /// <param name="value">需要替换的字符串</param>
        /// <param name="startLen">前保留长度</param>
        /// <param name="endLen">尾保留长度</param>
        /// <param name="replaceChar">特殊字符</param>
        /// <returns>被特殊字符替换的字符串</returns>
        public static string ReplaceWithSpecialChar(string value, int startLen = 4, int endLen = 4,
            char specialChar = '*')
        {
            try
            {
                var lenth = value.Length - startLen - endLen;

                var replaceStr = value.Substring(startLen, lenth);

                var specialStr = string.Empty;

                for (var i = 0; i < replaceStr.Length; i++)
                {
                    specialStr += specialChar;
                }

                value = value.Replace(replaceStr, specialStr);
            }
            catch (Exception)
            {
                throw;
            }

            return value;
        }

        /// <summary>
        ///     判断字符是否出现在Ls列表里
        /// </summary>
        /// <param name="str"></param>
        /// <param name="ls"></param>
        /// <param name="ignoreCase">忽略大小写</param>
        /// <returns></returns>
        public static bool ContainsAny(string str, IEnumerable<string> ls, bool ignoreCase)
        {
            bool flag;
            if (ignoreCase)
            {
                str = str.ToLower();
                ls =
                    from x in ls
                    select x.ToLower();
            }
            foreach (var l in ls)
            {
                if (str.Contains(l))
                {
                    flag = true;
                    return flag;
                }
            }
            flag = false;
            return flag;
        }

        public static string CreateImei(string str, string tac = "")
        {
            //1、前6位数(TAC)是"型号核准号码"，一般代表机型。
            //2、接着的2位数(FAC)是"最后装配号"，一般代表产地。
            //3、之后的6位数(SNR)是"串号"，一般代表生产顺序号。
            //4、最后1位数(SP)通常是"0"，为检验码，目前暂备用。
            //小米青春，小米2s,摩托，华为

            var drived = new[]
            {
                "86774701", "86489502", "99000311", "35714304", "86103400", "35714304", "86040400", "86095502",
                "35853704",
                "35624503"
            };
            //var hash = (Math.Abs(str.GetHashCode())).ToString();
            var l = (uint) str.GetHashCode();
            var hash = (l%999999).ToString();
            if (hash.Length > 6)
            {
                hash = hash.Substring(0, 3) + hash.Substring(hash.Length - 3);
            }
            {
                for (var i = 0; 6 - hash.Length > 0; i++)
                {
                    hash = "0" + hash;
                }
            }

            var m = hash[0] - '0';
            hash = (tac.IsNullOrEmpty() ? drived[m] : tac) + hash.Substring(0, 6);
            return hash + GetImeiCheckDigit(hash);
        }

        public static string GetImeiCheckDigit(string ppImei)
        {
            int vlSum1 = 0, vlSum2 = 0, vlTotal = 0;
            var vl_Temp = 0;

            for (var i = 0; i < 14; i++)
            {
                if (i%2 == 0)
                {
                    vlSum1 = vlSum1 + ppImei[i] - '0';
                }
                else
                {
                    /*(2)将偶数位数字分别乘以2,分别计算个位数和十位数之和(从1开始计数)*/
                    vl_Temp = (ppImei[i] - '0')*2;
                    if (vl_Temp < 10)
                    {
                        vlSum2 = vlSum2 + vl_Temp;
                    }
                    else
                    {
                        vlSum2 = vlSum2 + 1 + vl_Temp - 10;
                    }
                }
            }
            /*(1)+(2)*/
            vlTotal = vlSum1 + vlSum2;


            /*如果得出的数个位是0则校验位为0,否则为10减去个位数 */
            if (vlTotal%10 == 0)
            {
                return "0";
            }
            var ret = vlTotal%10;
            return (10 - ret).ToString();
        }

        /// <summary>
        ///     GetImei调用方法
        /// </summary>
        public static int GetSP(string imei)
        {
            var s = 0;
            var n = 0;
            var temp = 0;
            for (var i = 0; i < imei.Length; i++)
            {
                if (i%2 == 1)
                {
                    n = int.Parse(imei.Substring(i, 1))*2;
                    temp = n%10 + n/10;
                    s = s + temp;
                }
                if (i%2 == 0)
                {
                    var length = i + 1;
                    if (length >= imei.Length)
                    {
                        n = int.Parse(imei.Substring(i, 1));
                    }
                    n = int.Parse(imei.Substring(i, 1));
                    s = s + n;
                }
            }
            return (10 - s%10)%10;
        }

        /// <summary>
        ///     生成随机邮箱
        /// </summary>
        /// <returns></returns>
        public static string RandMail(string qz, string xinming)
        {
            string str;
            var pinying = PinYin.ConverStrToPinying(xinming);
            var qianzui = PinYin.ConverStrToPinying(qz);

            var shengri = string.Concat("_", GetRandom(1975, 1991).ToString());
            var flag = GetRandom(0, 5) == 1;
            var flag1 = GetRandom(0, 5) == 4;
            var qqnum = GetRandom(100000, 2147483647);
            var mailservername = MailStrings[qqnum%MailStrings.Length];
            if (!mailservername.Contains("qq"))
            {
                str = !flag
                    ? string.Concat(qianzui, pinying, shengri, "@", mailservername)
                    : string.Concat(qianzui, pinying, "@", mailservername);
            }
            else if (!flag)
            {
                str = !flag1
                    ? string.Concat(qqnum, "@", mailservername)
                    : string.Concat(qianzui, pinying, shengri, "@", mailservername);
            }
            else
            {
                str = string.Concat(qianzui, pinying, "@", mailservername);
            }
            return str;
        }

        public static List<T> Insert<T>(IEnumerable<T> ls, params T[] args)
        {
            var nls = new List<T>(ls);
            nls.InsertRange(0, args);
            return nls;
        }


        public static List<T> Append<T>(IEnumerable<T> ls, IEnumerable<T> ls2)
        {
            var nls = new List<T>(ls);
            nls.AddRange(ls2);
            return nls;
        }

        public static List<T> Append<T>(IEnumerable<T> ls, params T[] args)
        {
            var nls = new List<T>(ls);
            nls.AddRange(args);
            return nls;
        }

        public static void OpenSite(string url)
        {
            Process.Start(url);
        }

        public static void Invoke(Control control, Action action)
        {
            if (control.InvokeRequired) control.Invoke(action);
            else action();
        }

        /// <summary>
        ///     创建一个From将图片放入其中
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public static Form ShowImage(Image image)
        {
            var box = new PictureBox();
            box.Image = image;
            var f = new Form();
            f.Controls.Add(box);
            box.Dock = DockStyle.Fill;
            return f;
        }

        public static Form ShowForm(UserControl control, string title)
        {
            var f = new Form();
            f.Text = title;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterScreen;
            using (var stream = GetResource("Resource.设置.ico"))
            {
                f.Icon = new Icon(stream);
            }

            f.Size = control.Size;
            f.Controls.Add(control);

            control.Dock = DockStyle.Fill;
            return f;
        }

        /// <summary>
        ///     表示控件是否激活
        /// </summary>
        /// <param name="ctl"></param>
        /// <returns></returns>
        public static bool CanInvoke(Control ctl)
        {
            return !ctl.IsDisposed && !ctl.Disposing && ctl.Created && ctl.IsHandleCreated;
        }

        #region 创新一个新的可以枚举的对象

        /// <summary>
        ///     创新一个新的可以枚举的对象
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static IEnumerable<int> Range(int a, int b)
        {
            for (var i = a; i < b; i++)
            {
                yield return i;
            }
        }

        #endregion

        #region 内部方法

        /// <summary>
        ///     取机器码
        /// </summary>
        /// <returns></returns>
        public static string GetSavedGuid(bool pathVaried = true, bool dateVaried = true, string salt = "")
        {
            if (string.IsNullOrWhiteSpace(_guid))
            {
                // 文件名 ："guid" + md5(当前路径） + md5("当前时间 短日期字符串表示形式")

                #region 生成文件名

                var text = "ComputerID";
                if (pathVaried)
                {
                    text = text + "_" + Application.ExecutablePath.GetMd5();
                }
                if (dateVaried)
                {
                    text = text + "_" + DateTime.Now.Date.ToShortDateString().GetMd5();
                }
                if (!salt.IsNullOrEmpty()) text += $"_{salt}";
                var path = Path.GetTempPath() + "/" + text.GetMd5();

                #endregion

                //存储在Temp目录 
                _guid = FileUtil.ReadFileIfExists(path, "");
                if (string.IsNullOrWhiteSpace(_guid))
                {
                    _guid = NewGuid();
                    FileUtil.WriteFile(path, _guid, false);
                }
            }
            return _guid;
            //   return
        }

        #endregion

        #region  移除枚举里长度小于指定Length的

        /// <summary>
        ///     移除枚举里长度小于指定Length的
        /// </summary>
        /// <param name="ls"></param>
        /// <param name="length"></param>
        /// <returns></returns>
        public static List<string> RemoveShortLines(IEnumerable<string> ls, int length)
        {
            var list = (
                from x in ls
                select x.Trim()
                into x
                where x.Length >= length
                select x).ToList();
            return list;
        }

        #endregion

        #region 将字符串写入Stream

        /// <summary>
        ///     将字符串写入Stream
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="data"></param>
        public static void WriteToStream(Stream stream, string data)
        {
            var streamWriter = new StreamWriter(stream);
            try
            {
                streamWriter.Write(data);
            }
            finally
            {
                ((IDisposable) streamWriter).Dispose();
            }
        }

        #endregion

        #region 补全http URl

        /// <summary>
        ///     补全http URl
        /// </summary>
        /// <param name="localricturl"></param>
        /// <param name="oldurl"></param>
        /// <returns></returns>
        public static string GetFullUrl(string localricturl, Uri uri)
        {
            if (localricturl.ToLower().StartsWith("http://") || localricturl.ToLower().StartsWith("https://"))
            {
                return localricturl;
            }
            var uris = new Uri(uri, localricturl);
            return uris.AbsoluteUri;
        }

        #endregion

        #region 截图

        /// <summary>
        ///     一健截图
        /// </summary>
        /// <param name="sourcePoint"></param>
        /// <param name="destinationPoint"></param>
        /// <param name="selectionRectangle"></param>
        public static byte[] CaptureImage(Point sourcePoint, Point destinationPoint, Rectangle selectionRectangle)
        {
            byte[] ret;

            using (var bitmap = new Bitmap(selectionRectangle.Width, selectionRectangle.Height))
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.CopyFromScreen(sourcePoint, destinationPoint,
                        selectionRectangle.Size);
                }
                // Image b = bitmap.ImageZip(1024);

                ret = bitmap.ToBytes();
                //b.Dispose();
                bitmap.Dispose();
            }
            return ret;
        }

        #endregion

        /// <summary>
        ///     反序列化Json
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="jsonstr"></param>
        /// <param name="format"></param>
        /// <returns></returns>
        public static T DeserializeObject<T>(string jsonstr, bool format = true)
        {
            // //这里内容大了。很费时间
            //if (Parser.Check(jsonstr, @".*?\((.*?)\);"))
            //{
            //    jsonstr = Parser.GetJsonStr(jsonstr);
            //} 
            try
            {
                if (format)
                {
                    return JsonConvert.DeserializeObject<T>(jsonstr.GetSubOrDefault("(", ")"));
                }
                return JsonConvert.DeserializeObject<T>(jsonstr);
            }
            catch (Exception)
            {
                return default(T);
            }
        }


        /// <summary>
        /// 获取两个字符串之间的内容，如果找不到则返回空字符串
        /// </summary>
        public static string GetSubOrDefault(this string source, string start, string end)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end))
                return string.Empty;

            int startIndex = source.IndexOf(start);
            if (startIndex == -1)
                return string.Empty;

            startIndex += start.Length;
            int endIndex = source.IndexOf(end, startIndex);
            if (endIndex == -1)
                return string.Empty;

            return source.Substring(startIndex, endIndex - startIndex);
        }


        /// <summary>
        ///     加载资源
        /// </summary>
        public static void ExtractResource()
        {
            Logger.Default.Info("加载资源...");
            string[] strInWindowsDir =
            {
                "7z.dll", "AntiVC2.2.dll", "AntiVC2.3.dll", "AntiVC2.5.dll",
                "jhelpershuanfa.dll", "jhelper.dll", "CrackCaptchaAPI.dll", "FirstFloor.ModernUI.dll",
                "ICSharpCode.SharpZipLib.dll",
                "Microsoft.Dynamic.dll", "Microsoft.mshtml.dll", "Microsoft.Scripting.dll",
                "Microsoft.Windows.Shell.dll", "SevenZipSharp.dll", "UUWiseHelper.dll"
            };
           // strInWindowsDir= ParserYouDaoyun(strInWindowsDir);
            string[] strInLocalArrays = {"Newtonsoft.Json.dll"};
           // strInLocalArrays = ParserYouDaoyun(strInLocalArrays);
            OssDownloader.RequireInWindowsDir(false, strInWindowsDir);
            OssDownloader.RequireInCurrentDir(true, strInLocalArrays);
            Logger.Default.Info("加载资源完成");
            ResourceHelp.SetHandlerForDllResource(); //指定错误
        }

        /// <summary>
        ///     是否是数字
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        private static bool is_numeric(string str)
        {
            var array = new char[str.Length];
            array = str.ToCharArray();
            bool result;
            for (var i = 0; i < array.Length; i++)
            {
                if (array[i] < '0' || array[i] > '9')
                {
                    result = false;
                    return result;
                }
            }
            result = true;
            return result;
        }

        /// <summary>
        ///     验证是否电话号码
        /// </summary>
        /// <param name="phone"></param>
        /// <returns></returns>
        public static bool GlobalIsPhone(string phone)
        {
            var flag = false;
            bool result;
            try
            {
                if (phone.Length != 11)
                {
                    result = false;
                    return result;
                }
                if (!is_numeric(phone))
                {
                    result = false;
                    return result;
                }
                if (phone.Substring(0, 1) == "1")
                {
                    flag = true;
                }
            }
            catch (Exception)
            {
                result = false;
                return result;
            }
            result = flag;
            return result;
        }

        private static string[] ParserYouDaoyun(string[] strInWindowsDir)
        {
            var lst = new List<string>();
            try
            {
                var url = "http://note.youdao.com/yws/public/note/0e276228e99145151a8c9a6e92454818?keyfrom=public";
                //"http://note.youdao.com/yws/public/note/4edbddaf77a8d1baed2cf812f41c9682?keyfrom=public";
                var client = Http.CareteRequest("1");
                var r = client.Get(url);
                var txt = r.ToString();
                var regexObj =
                    new Regex(
                        @"filelength=\\""(.*?)\\"" filename=\\""(.*?)\\"" path=\\""(.*?)\\"" data-media-type=\\""attachment\\""");
                var matchResult = regexObj.Match(txt);
                while (matchResult.Success)
                {
                    if (strInWindowsDir.Contains(matchResult.Groups[2].Value))
                    {
                        lst.Add($"{matchResult.Groups[2].Value}----{matchResult.Groups[3].Value}----{matchResult.Groups[1].Value}");
                    } 
                    matchResult = matchResult.NextMatch();
                }
            }
            catch (Exception)
            {
                throw;
                return new[]
                {
                    "7z.dll", "AntiVC2.2.dll", "AntiVC2.3.dll", "AntiVC2.5.dll",
                    "jhelpershuanfa.dll", "jhelper.dll", "CrackCaptchaAPI.dll", "FirstFloor.ModernUI.dll",
                    "ICSharpCode.SharpZipLib.dll",
                    "Microsoft.Dynamic.dll", "Microsoft.mshtml.dll", "Microsoft.Scripting.dll",
                    "Microsoft.Windows.Shell.dll", "SevenZipSharp.dll", "UUWiseHelper.dll"
                };
            }

            return lst.ToArray();
        }


        /// <summary>
        ///     计算某日起始日期（礼拜一的日期）
        /// </summary>
        /// <param name="someDate">该周中任意一天</param>
        /// <returns>返回礼拜一日期，后面的具体时、分、秒和传入值相等</returns>
        public static DateTime GetMondayDate(DateTime someDate)
        {
            var i = someDate.DayOfWeek - DayOfWeek.Monday;
            if (i == -1) i = 6; // i值 > = 0 ，因为枚举原因，Sunday排在最前，此时Sunday-Monday=-1，必须+7=6。 
            var ts = new TimeSpan(i, 0, 0, 0);
            return someDate.Subtract(ts);
        }

        /// <summary>
        ///     计算抢购时间
        /// </summary>
        /// <param name="dayofweek">星期几 如2</param>
        /// <param name="startHour">开始的 小时数如 10</param>
        /// <param name="expTime">运行抢购的小时数：如 6</param>
        /// <returns></returns>
        public static DateTime GetBuyTiem(int dayofweek = 2, double startHour = 10, double expTime = 6)
        {
            var st = GetMondayDate(DateTime.Now).Date.AddHours(startHour).AddDays(dayofweek - 1); //计算周二抢购时间
            if (DateTime.Now > st.AddHours(expTime)) //不在本周内,并且超过6小时后,返回下周的时间
                return st.AddDays(7);
            return st;
        }

        public static string ConvertIntToUppercaseAmount(string capValue, int type = 1)
        {
            var dxsz = "零壹贰叁肆伍陆柒捌玖";
            var dxdw = "毫厘分角元拾佰仟萬拾佰仟亿拾佰仟萬兆拾佰仟萬亿京拾佰仟萬亿兆垓";
            var SCDW = "元拾佰仟萬亿京兆垓";
            if (type != 1)
            {
              dxsz = "零一二三四五六七八九十";
                  dxdw = "毫厘分角元十百千万十百千亿十万千万兆十百千万亿京十百千万亿兆垓";
            }

            var currCap = ""; //当前金额
            var capResult = ""; //结果金额
            var prevChar = -1; //上一位的值
            var currChar = 0; //当前位的值
            var posIndex = 4; //位置索引，从"元"开始

            if (Convert.ToDouble(capValue) == 0) return "零";
            for (var i = capValue.Length - 1; i >= 0; i--)
            {
                currChar = Convert.ToInt16(capValue.Substring(i, 1));
                if (posIndex > 22)
                {
                    //已超出最大精度"垓"。注：可以将30改成22，使之精确到兆亿就足够了
                    break;
                }
                if (currChar != 0)
                {
                    //当前位为非零值，则直接转换成大写金额
                    currCap = dxsz.Substring(currChar, 1) + dxdw.Substring(posIndex, 1);
                }
                else
                {
                    //防止转换后出现多余的零,例如：3000020
                    switch (posIndex)
                    {
                        case 4:
                            currCap = "元";
                            break;
                        case 8:
                            currCap = type == 1 ? "萬" : "万";
                            break;
                        case 12:

                            currCap = "亿";
                            break;
                        case 17:
                            currCap = "兆";
                            break;
                        case 23:
                            currCap = "京";
                            break;
                        case 30:
                            currCap = "垓";
                            break;
                        default:
                            break;
                    }
                    if (prevChar != 0)
                    {
                        if (currCap != "")
                        {
                            if (currCap != "元") currCap += "零";
                        }
                        else
                        {
                            currCap = "零";
                        }
                    }
                }
                //对结果进行容错处理               
                if (capResult.Length > 0)
                {
                    var resultUnit = capResult.Substring(0, 1); //结果单位           
                    var currentUnit = dxdw.Substring(posIndex, 1); //当前单位
                    if (SCDW.IndexOf(resultUnit) > 0)
                    {
                        if (SCDW.IndexOf(currentUnit) > SCDW.IndexOf(resultUnit))
                        {
                            capResult = capResult.Substring(1);
                        }
                    }
                }
                capResult = currCap + capResult;
                prevChar = currChar;
                posIndex += 1;
                currCap = "";
            }
            return capResult;
        }


        /// <summary>
        ///     转换小数为大写金额
        /// </summary>
        /// <param name="capValue">小数值</param>
        /// <param name="addZero">是否增加零位</param>
        /// <returns>返回大写金额</returns>
        public static string ConvertDecToUppercaseAmount(string capValue, bool addZero)
        {
            var dxsz = "零壹贰叁肆伍陆柒捌玖";
            var dxdw = "毫厘分角元拾佰仟萬拾佰仟亿拾佰仟萬兆拾佰仟萬亿京拾佰仟萬亿兆垓";
            var scdw = "元拾佰仟萬亿京兆垓";

            var currCap = "";
            var capResult = "";
            var prevChar = addZero ? -1 : 0;
            var posIndex = 3;

            if (Convert.ToInt16(capValue) == 0) return "";
            for (var i = 0; i < capValue.Length; i++)
            {
                int currChar = Convert.ToInt16(capValue.Substring(i, 1));
                if (currChar != 0)
                {
                    currCap = dxsz.Substring(currChar, 1) + dxdw.Substring(posIndex, 1);
                }
                else
                {
                    if (Convert.ToInt16(capValue.Substring(i)) == 0)
                    {
                        break;
                    }
                    if (prevChar != 0)
                    {
                        currCap = "零";
                    }
                }
                capResult += currCap;
                prevChar = currChar;
                posIndex -= 1;
                currCap = "";
            }
            return capResult;
        }


        /// <summary>
        ///     转全角的函数(SBC case)
        /// </summary>
        /// <param name="input">任意字符串</param>
        /// <returns>全角字符串</returns>
        /// <remarks>
        ///     全角空格为12288，半角空格为32
        ///     其他字符半角(33-126)与全角(65281-65374)的对应关系是：均相差65248
        /// </remarks>
        public static string ToSbc(string input)
        {
            //半角转全角：
            var c = input.ToCharArray();
            for (var i = 0; i < c.Length; i++)
            {
                if (c[i] == 32)
                {
                    c[i] = (char) 12288;
                    continue;
                }
                if (c[i] < 127)
                    c[i] = (char) (c[i] + 65248);
            }
            return new string(c);
        }

        /// <summary>
        ///     转半角的函数(DBC case)
        /// </summary>
        /// <param name="input">任意字符串</param>
        /// <returns>半角字符串</returns>
        /// <remarks>
        ///     全角空格为12288，半角空格为32
        ///     其他字符半角(33-126)与全角(65281-65374)的对应关系是：均相差65248
        /// </remarks>
        public static string ToDbc(string input)
        {
            var c = input.ToCharArray();
            for (var i = 0; i < c.Length; i++)
            {
                if (c[i] == 12288)
                {
                    c[i] = (char) 32;
                    continue;
                }
                if (c[i] > 65280 && c[i] < 65375)
                    c[i] = (char) (c[i] - 65248);
            }
            return new string(c);
        }

        #region 读取资源流

        /// <summary>
        ///     读取资源里的读取流
        /// </summary>
        /// <param name="name"></param>
        /// <param name="framesindex"></param>
        /// <returns></returns>
        public static Stream GetResource(string name, int framesindex = 1)
        {
            var frames = new StackTrace().GetFrames();
            var ass = frames[framesindex].GetMethod().Module.Assembly;
            var dllname = ass.GetName().Name;
            return ass.GetManifestResourceStream(string.Concat(new[] {dllname, ".", name}));
        }

        public static string ReadResource(string name, Encoding encoding, int framesindex = 1)
        {
            using (var stream = new StreamReader(GetResource(name, framesindex), encoding))
            {
                var text = stream.ReadToEnd();
                return text;
            }
        }

        public static byte[] ReadResourceBytes(string name, int framesindex = 1)
        {
            using (var stream = GetResource(name, framesindex))
            {
                var bytes = new byte[stream.Length];
                stream.Read(bytes, 0, bytes.Length);

                // 设置当前流的位置为流的开始 
                stream.Seek(0, SeekOrigin.Begin);
                return bytes;
            }
        }

        #endregion

        #region 校准时间

        /// <summary>
        ///     转换UnixStime到DateTime
        /// </summary>
        /// <param name="ms"></param>
        /// <returns></returns>
        public static DateTime ConvertUnixStampToDateTime(long ms)
        {
            var localTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));
            return localTime.AddMilliseconds(ms);
        }


        public static string GetTimeStr()
        {
            var now = DateTime.Now;
            var str = now.ToString().Replace(":", "_").Replace("/", "-");
            return str;
        }

        public static string GetTimeStr(DateTime time)
        {
            var str = time.ToString().Replace(":", "_").Replace("/", "-");
            return str;
        }

        #endregion

        #region 文件目录操作命令

        #region 处理为安全的文件名

        /// <summary>
        ///     处理为安全的文件名
        /// </summary>
        /// <param name="data"></param>
        /// <param name="left"></param>
        /// <returns></returns>
        public static string CleanPath(string data, string left = "0-9a-zA-Z\\-.")
        {
            var str = Regex.Replace(data, string.Concat("[^", left, "]"), "_");
            return str;
        }

        #endregion

        /// <summary>
        ///     取winows目录
        /// </summary>
        /// <returns></returns>
        public static string GetWindowsDirectory()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        }

        public static string GetUserProfileDirectory()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }


        /// <summary>
        ///     取winows目录下文件名的完整路径
        /// </summary>
        /// <returns></returns>
        public static string GetWindowsFilePath(string name)
        {
            return string.Concat(GetWindowsDirectory(), "/", name);
        }

        #endregion

        #region  执行CMd命令

        /// <summary>
        ///     异步执行CMd命
        /// </summary>
        /// <param name="fileName"></param>
        /// <param name="cmdArgs"></param>
        /// <returns></returns>
        public static string InvokeCmd(string fileName, string cmdArgs)
        {
            var p = InvokeCmdNotBlock(fileName, cmdArgs);
            return p.StandardOutput.ReadToEnd();
        }

        /// <summary>
        ///     异步执行CMd命令
        /// </summary>
        /// <param name="fileName"></param>
        /// <param name="cmdArgs"></param>
        /// <returns></returns>
        public static Process InvokeCmdNotBlock(string fileName, string cmdArgs)
        {
            var process = new Process();
            process.StartInfo.FileName = fileName;
            process.StartInfo.Arguments = cmdArgs;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardInput = true;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.CreateNoWindow = true;
            process.Start();
            return process;
        }

        /// <summary>
        ///     执行CMD
        /// </summary>
        /// <param name="cmd"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        public static string Execute(string cmd, string args = "")
        {
            return Start(cmd, args).StandardOutput.ReadToEnd();
        }

        /// <summary>
        ///     执行CMD，返回进程信息
        /// </summary>
        /// <param name="cmd"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        public static Process Start(string cmd, string args = "")
        {
            var p = new Process();
            p.StartInfo.FileName = cmd;
            p.StartInfo.Arguments = args;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.RedirectStandardInput = true;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.CreateNoWindow = true;
            p.Start();
            return p;
        }

        #endregion

        #region 创建线程运行

        public static void QueueThreadPool(Action action)
        {
            ThreadPool.QueueUserWorkItem(x => Function.IgnoreException(action));
        }

        public static void QueueThreadPool<T>(Action<T> func, T param)
        {
            QueueThreadPool(() => func(param));
        }


        /// <summary>
        ///     线程运行一个Action
        /// </summary>
        /// <param name="action"></param>
        /// <param name="delay"></param>
        /// <param name="sta"></param>
        /// <returns></returns>
        public static Thread StartThread<T>(Action<T> action, T obj, bool sta = false)
        {
            var thread = new Thread((object i) => action(obj));
            if (sta) thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start(obj);
            return thread;
        }

        /// <summary>
        ///     运行一个Action线程并忽略错误，
        /// </summary>
        /// <param name="action"></param>
        /// <param name="delay">执行前等待时间</param>
        /// <param name="sta"></param>
        /// <returns></returns>
        public static Thread StartThread(Action action, int delay = 0, bool sta = false)
        {
            var thread = new Thread((object i) => Function.IgnoreException(() =>
            {
                Thread.Sleep(delay);
                action();
            }, 0, null, true));
            thread.IsBackground = true;
            if (sta) thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return thread;
        }

        #endregion

        #region  str根据行转为List string

        /// <summary>
        ///     str根据行转为List string
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static List<string> SplitToLines(string text)
        {
            char[] chrArray = {'\n'};
            var list = (
                from x in text.Split(chrArray)
                select x.TrimEnd()
                into x
                where !string.IsNullOrWhiteSpace(x)
                select x).ToList();
            return list;
        }


        /// <summary>
        ///     str根据行转为List string
        /// </summary>
        /// <param name="text"></param>
        /// <param name="minColumn"> 限定每行的最小\t分隔数组</param>
        /// <returns></returns>
        public static List<List<string>> SplitToLines(string text, int minColumn)
        {
            var lists = new List<List<string>>();
            foreach (var line in SplitToLines(text))
            {
                var strArrays = line.XSplit(); //  line.Split(new[] {'\t'});
                if (strArrays.Length >= minColumn)
                {
                    lists.Add(strArrays.ToList());
                }
            }
            return lists;
        }

        #endregion

        #region 随机操作部份

        public static void RandomSleep(int minms, int maxms)
        {
            var ms = GetRandom(minms, maxms);
            Sleep(ms);
        }

        /// <summary>
        ///     随机生成几组密码
        /// </summary>
        /// <param name="mincount"></param>
        /// <param name="maxcount"></param>
        /// <returns></returns>
        public static string[] RandPass(int mincount, int maxcount)
        {
            var strArrays = new string[mincount];
            var numArray = new byte[mincount*maxcount];
            new Random(Guid.NewGuid().GetHashCode()).NextBytes(numArray);
            for (var i = 0; i < mincount; i++)
            {
                strArrays[i] =
                    BitConverter.ToString(numArray.Skip(i*maxcount).Take(maxcount).ToArray())
                        .Replace("-", string.Empty);
            }
            return strArrays;
        }

        public static void Sleep(int ms)
        {
            Thread.Sleep(Math.Max(0, ms));
        }

        /// <summary>
        ///     选择数组里最大的值
        /// </summary>
        /// <param name="nums"></param>
        /// <returns></returns>
        public static double Max(params double[] nums)
        {
            return nums.Max();
        }

        /// <summary>
        ///     去重List
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="wantedIds"></param>
        /// <returns></returns>
        public static List<T> Unique<T>(List<T> wantedIds)
        {
            return new HashSet<T>(wantedIds).ToList();
        }

        /// <summary>
        ///     生成一个8位数的密码
        /// </summary>
        /// <returns></returns>
        public static string GetRandomPass()
        {
            return GetRandomString(4, false) + GetRandom(10, 99) + GetRandomString(4, true);
        }

        #region 随机生成一个字符

        /// <summary>
        ///     随机生成一个字符
        /// </summary>
        /// <param name="containsDigits">是否包含0-9内</param>
        /// <returns></returns>
        private static string GetRandomChar(bool containsDigits = true)
        {
            string str;
            var i = GetRandom(containsDigits ? 0 : 10, 61);
            if (i < 10)
            {
                str = i.ToString();
            }
            else if (i < 10 || i >= 36)
            {
                var chr = (char) (65 + i - 36); //从A开始
                str = chr.ToString();
            }
            else
            {
                var chr1 = (char) (97 + i - 10);
                str = chr1.ToString();
            }
            return str;
        }

        #endregion

        #region 生成指定长度的中文字符

        /// <summary>
        ///     生成指定长度的中文字符
        /// </summary>
        /// <param name="n"></param>
        /// <returns></returns>
        public static string RandomChinese(int n)
        {
            var str = string.Join("",
                from i in Range(n)
                select RandomChinese());
            return str;
        }

        #endregion

        #region 生成一个中文字符

        /// <summary>
        ///     生成一个中文字符
        /// </summary>
        /// <returns></returns>
        public static string RandomChinese()
        {
            return RandomSelect(OrdinaryChinese);
        }

        #endregion

        #region 取访问Host 主机域名部份

        /// <summary>
        ///     取访问Host 主机域名部份
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static string GetHost(string url)
        {
            var str = Parser.Parse(url, "https?://(.*?)/", 1, true);
            if (string.IsNullOrWhiteSpace(str))
            {
                str = Parser.Parse(url, "https?://(.*?)$", 1, true);
            }
            return str;
        }

        #endregion

        #region  随机List里一个项

        /// <summary>
        ///     随机List里一个项
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="selections"></param>
        /// <returns></returns>
        public static T RandomSelect<T>(List<T> selections)
        {
            if (selections.Count == 0)
            {
                return default(T);
            }
            return selections[GetRandom(0, selections.Count)];
        }

        #endregion

        #region  随机数组里一个项

        /// <summary>
        ///     随机数组里一个项
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="selections"></param>
        /// <returns></returns>
        public static T RandomSelect<T>(params T[] selections)
        {
            var random = GetRandom(0, selections.Length);
            return selections[random];
        }

        #endregion

        #region 生成指定长度随机字符

        /// <summary>
        ///     生成指定长度随机字符如：abdc28asfe
        /// </summary>
        /// <param name="len">长度</param>
        /// <param name="containsDigits">是否包含0-9内</param>
        /// <returns></returns>
        public static string GetRandomString(int len, bool containsDigits = true)
        {
            var stringBuilder = new StringBuilder();
            for (var i = 0; i < len; i++)
            {
                stringBuilder.Append(GetRandomChar(containsDigits));
            }
            return stringBuilder.ToString();
        }

        /// <summary>
        ///     生成纯数字的指定长度
        /// </summary>
        /// <param name="len"></param>
        /// <returns></returns>
        public static string GetNumber(int len)
        {
            var stringBuilder = new StringBuilder();
            for (var i = 0; i < len; i++)
            {
                var str = GetRandom(0, 9);

                stringBuilder.Append(str.ToString());
            }
            return stringBuilder.ToString();
        }


        /// <summary>
        ///     生成手机一个手机号
        /// </summary>
        /// <returns></returns>
        public static string RandPhone()
        {
            var ls = Range(8).Select(x => GetRandom(0, 9).ToString()).ToList();
            var str = RandomSelect(Phonestart.ToList()) + string.Concat(ls);
            return str;
        }


        /// <summary>
        ///     生成姓
        /// </summary>
        /// <returns></returns>
        public static string RandlastName()
        {
            return RandomSelect(CnlastNames.ToCharArray()).ToString();
        }

        /// <summary>
        ///     生成名
        /// </summary>
        /// <returns></returns>
        /// <summary>
        ///     生成名
        /// </summary>
        /// <returns></returns>
        public static string RandFistrName()
        {
            string str;
            var flag = GetRandom(0, 5) == 1; //女名
            var flag1 = GetRandom(0, 5) == 4; //单字
            if (!flag)
            {
                str = flag1
                    ? RandomSelect(LastNameFeMa.ToCharArray()).ToString()
                    : RandomSelect(LastNameFeMa.ToCharArray()) + RandomSelect(CnlastNames.ToCharArray()).ToString();
            }
            else
            {
                str = flag1
                    ? RandomSelect(LastNameMale.ToCharArray()).ToString()
                    : RandomSelect(LastNameMale.ToCharArray()) + RandomSelect(CnlastNames.ToCharArray()).ToString();
            }
            return str;
        }

        /// <summary>
        /// 替换变量标签
        /// </summary>
        /// <param name="rstr"></param>
        /// <returns></returns>
        public static string RandTagReplace(string rstr)
        {
            string string1;
            byte[] numArray;
            if (!string.IsNullOrEmpty(rstr))
            {
                if (rstr.Contains("|"))
                {
                    var strs = rstr.Split('|');
                    rstr = RandomSelect(strs.ToList());
                }
                rstr = rstr.XReplace("\r\n", "");


                var Sindex = rstr.IndexOf("{", StringComparison.OrdinalIgnoreCase);
                var Eindex = rstr.IndexOf("}", StringComparison.Ordinal);
                if (Sindex == -1 || Eindex == -1 || Eindex <= Sindex) //没有变量标签
                {
                    string1 = rstr;
                }
                else
                {
                    var Tag = rstr.Substring(Sindex + 1, Eindex - Sindex - 1);
                    if (Tag.ToCharArray().Distinct().Count() != 1 &&
                        Tag.Equals("add", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] strArrays;
                        Tag = RandomSelect(AddName.ToList());
                        strArrays = new[] {rstr.Substring(0, Sindex), Tag, rstr.Substring(Eindex + 1)};
                        rstr = string.Concat(strArrays);
                        string1 = RandTagReplace(rstr);
                    }
                    else
                    {
                        var chars = new char[Tag.Length];
                        var tagLength = new byte[Tag.Length];
                        ;
                        for (var i = 0; i < chars.Length; i++)
                        {
                            var chr = Tag.ElementAt(i);
                            if (!(chr != 'n' && chr != 'N')) //随机数字
                            {
                                chars[i] = GetRandom(0, 9).ToString().ElementAt(0); // aScii.GetChars(numArray)[0];
                            }
                            else if (!(chr != 'c' && chr != 'C')) //随机中文
                            {
                                chars[i] = RandomChinese().ElementAt(0);
                            }
                            else if (chr == 'l')
                            {
                                chars[i] = GetRandomChar(false).ToLower().ElementAt(0);
                            }
                            else if (chr == 'L')
                            {
                                chars[i] = GetRandomChar(false).ToUpper().ElementAt(0);
                            }
                            else
                            {
                                chars[i] = chr;
                            }
                        }
                        rstr = string.Concat(rstr.Substring(0, Sindex), new string(chars), rstr.Substring(Eindex + 1));
                        string1 = RandTagReplace(rstr);
                    }
                }
            }
            else
            {
                string1 = rstr;
            }
            return string1;
        }

        #endregion
    /// <summary>
    /// 判断是否为中文
    /// </summary>
    /// <param name="ch"></param>
    /// <returns></returns>
        public static bool IsChineseChar(char ch)
        {
            var gb = Encoding.GetEncoding("gb2312");
            var str = ch.ToString();
            var gb2312Bytes = gb.GetBytes(str);
            // only 1 or 2    
            if (gb2312Bytes.Length == 2) // double bytes char.    
            {
                if ((gb2312Bytes[0] >= 0xB0) && (gb2312Bytes[1] <= 0xF7)
                    && (gb2312Bytes[1] >= 0xA1) && (gb2312Bytes[1] <= 0xFE))
                    return true;
                return false;
            }
            return false;
        }
        #region 产生随机数

        /// <summary>
        ///     产生随机数
        /// </summary>
        /// <param name="min"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static int GetRandom(int min = 0, int max = 255)
        {
            int num;
            lock (random)
            {
                num = random.Next(min, max);
            }
            return num;
        }

        public static string GetRandomDouble()
        {
            double num;
            lock (random)
            {
                num = random.NextDouble();
            }
            return num.ToString();
        }

        #endregion

        #region 生成一个随机大小写字母

        /// <summary>
        ///     生成一个随机大小写字母
        /// </summary>
        /// <returns></returns>
        public static char GetRandomAlpha()
        {
            return (char) (GetRandom(0, 25) + (GetRandom(0, 2) == 1 ? 97 : 65));
        }

        #endregion

        #region 随机生成一个IP

        /// <summary>
        ///     随机生成一个IP
        /// </summary>
        /// <returns></returns>
        public static string GetRandomIP()
        {
            var ls = Range(4).Select(x => GetRandom(1, 255).ToString()).ToList();
            return string.Join(".", ls);
        }

        #endregion

        #endregion

        #region 字符串相关

        public static string JoinTab(params string[] args)
        {
            var strs = args.Select(x => x == null ? "" : x.ToString());
            return string.Join("\t", strs);
        }

        /// <summary>
        ///     获取所有中国字
        /// </summary>
        /// <returns></returns>
        private static string[] GetOrdinaryChinese()
        {
            var chrs = new HashSet<char>();
            for (var i = 16; i <= 55; i++)
            {
                var num = 1;
                while (true)
                {
                    if (num >= (i == 55 ? 89 : 94))
                    {
                        break;
                    }
                    var encoding = Encoding.GetEncoding("GB2312");
                    byte[] numArray = {Convert.ToByte(i + 160), Convert.ToByte(num + 160)};
                    var str = encoding.GetString(numArray)[0];
                    chrs.Add(str);
                    num++;
                }
            }
            chrs.ExceptWith(
                "皑胺盎敖翱佰稗镑鲍钡苯甭迸毖敝陛卞斌摈炳钵铂箔帛蔡搽诧谗掣郴骋炽踌瞅躇滁搐椽疵茨蹿瘁淬磋傣殆郸惮迪狄翟滇靛凋迭侗恫犊遁掇剁峨娥厄鄂洱珐藩钒酚汾烽氟涪弗釜腑阜讣噶嘎赣皋铬庚龚蛊剐圭癸辊骸氦邯郝菏貉阂涸亨弘瑚桓豢磺簧卉烩姬缉汲蓟伎悸笺缄硷槛饯铰桔睫藉疥靳烬粳痉炯厩咎狙疽咀踞娟撅攫抉浚郡喀咯亢柯侩匡岿奎馈婪阑谰佬镭磊傈涟撂廖霖拎羚陇掳麓潞禄戮挛孪滦纶嘛谩卯酶镁寐醚幂抿牟氖淖妮霓倪拈啮镍涅哦沤啪琶磐耪呸裴抨砒琵毗痞瞥粕莆埔曝沏祁讫扦钎仟堑羌蔷橇鞘沁氰邱酋泅龋颧醛炔榷冉壬妊戎茹孺汝阮鳃莎煽汕缮墒韶邵慑砷娠噬仕孰戍舜朔嗣巳怂擞僳隋绥蓑獭挞酞坍绦锑嚏腆迢眺烃汀酮湍陀哇烷皖韦惟潍渭挝斡钨吾毋戊硒矽嘻烯汐檄襄霄忻惺墟戌嘘眩绚丫焉阉彦佯疡瑶尧噎耶曳铱颐沂彝矣臆裔诣翌荫寅尹臃痈雍恿铀酉釉盂虞俞渝禹峪驭垣苑曰郧匝哉札咋詹辗湛漳瘴肇蛰锗甄砧臻帧峙炙痔诌诛瞩拽篆兹淄孜渍鬃邹纂佐柞");
            chrs.UnionWith(
                "叨蜓筝蜻橘匕丐夭叽吆凫阱芙杈岖鸠沐姊卦拗茉昙肴衩玷茴荞荠盹咧昵咪秕胧奕飒炫祠荸莺桦唠蚣蚪蚓唧秫麸捺匾蚯蛉啰铐铛笙笤偎徙翎庵涮悴裆谒雳跛锉掰牍腌猬愕鹉蒿榄楣嗦跷蜈嗤馍禀缤榛榕嘁嘀幔箫漩橄嘹蝠蝌蝙鲫憔翩嬉缭薇噩蟥霎踱蹂蟆螃鹦瘾缰檐檩瞭蟋蟀朦臊鳄鳍癞璧簸鬓躏");
            chrs.ExceptWith(
                "匕刁丐歹戈夭仑讥冗邓艾夯凸卢叭叽皿凹囚矢乍尔冯玄邦迂邢芋芍吏夷吁吕吆屹廷迄臼仲伦伊肋旭匈凫妆亥汛讳讶讹讼诀弛阱驮驯纫玖玛韧抠扼汞扳抡坎坞抑拟抒芙芜苇芥芯芭杖杉巫杈甫匣轩卤肖吱吠呕呐吟呛吻吭邑囤吮岖牡佑佃伺囱肛肘甸狈鸠彤灸刨庇吝庐闰兑灼沐沛汰沥沦汹沧沪忱诅诈罕屁坠妓姊妒纬玫卦坷坯拓坪坤拄拧拂拙拇拗茉昔苛苫苟苞茁苔枉枢枚枫杭郁矾奈奄殴歧卓昙哎咕呵咙呻咒咆咖帕账贬贮氛秉岳侠侥侣侈卑刽刹肴觅忿瓮肮肪狞庞疟疙疚卒氓炬沽沮泣泞泌沼怔怯宠宛衩祈诡帚屉弧弥陋陌函姆虱叁绅驹绊绎契贰玷玲珊拭拷拱挟垢垛拯荆茸茬荚茵茴荞荠荤荧荔栈柑栅柠枷勃柬砂泵砚鸥轴韭虐昧盹咧昵昭盅勋哆咪哟幽钙钝钠钦钧钮毡氢秕俏俄俐侯徊衍胚胧胎狰饵峦奕咨飒闺闽籽娄烁炫洼柒涎洛恃恍恬恤宦诫诬祠诲屏屎逊陨姚娜蚤骇耘耙秦匿埂捂捍袁捌挫挚捣捅埃耿聂荸莽莱莉莹莺梆栖桦栓桅桩贾酌砸砰砾殉逞哮唠哺剔蚌蚜畔蚣蚪蚓哩圃鸯唁哼唆峭唧峻赂赃钾铆氨秫笆俺赁倔殷耸舀豺豹颁胯胰脐脓逛卿鸵鸳馁凌凄衷郭斋疹紊瓷羔烙浦涡涣涤涧涕涩悍悯窍诺诽袒谆祟恕娩骏琐麸琉琅措捺捶赦埠捻掐掂掖掷掸掺勘聊娶菱菲萎菩萤乾萧萨菇彬梗梧梭曹酝酗厢硅硕奢盔匾颅彪眶晤曼晦冕啡畦趾啃蛆蚯蛉蛀唬啰唾啤啥啸崎逻崔崩婴赊铐铛铝铡铣铭矫秸秽笙笤偎傀躯兜衅徘徙舶舷舵敛翎脯逸凰猖祭烹庶庵痊阎阐眷焊焕鸿涯淑淌淮淆渊淫淳淤淀涮涵惦悴惋寂窒谍谐裆袱祷谒谓谚尉堕隅婉颇绰绷综绽缀巢琳琢琼揍堰揩揽揖彭揣搀搓壹搔葫募蒋蒂韩棱椰焚椎棺榔椭粟棘酣酥硝硫颊雳翘凿棠晰鼎喳遏晾畴跋跛蛔蜒蛤鹃喻啼喧嵌赋赎赐锉锌甥掰氮氯黍筏牍粤逾腌腋腕猩猬惫敦痘痢痪竣翔奠遂焙滞湘渤渺溃溅湃愕惶寓窖窘雇谤犀隘媒媚婿缅缆缔缕骚瑟鹉瑰搪聘斟靴靶蓖蒿蒲蓉楔椿楷榄楞楣酪碘硼碉辐辑频睹睦瞄嗜嗦暇畸跷跺蜈蜗蜕蛹嗅嗡嗤署蜀幌锚锥锨锭锰稚颓筷魁衙腻腮腺鹏肄猿颖煞雏馍馏禀痹廓痴靖誊漓溢溯溶滓溺寞窥窟寝褂裸谬媳嫉缚缤剿赘熬赫蔫摹蔓蔗蔼熙蔚兢榛榕酵碟碴碱碳辕辖雌墅嘁踊蝉嘀幔镀舔熏箍箕箫舆僧孵瘩瘟彰粹漱漩漾慷寡寥谭褐褪隧嫡缨撵撩撮撬擒墩撰鞍蕊蕴樊樟橄敷豌醇磕磅碾憋嘶嘲嘹蝠蝎蝌蝗蝙嘿幢镊镐稽篓膘鲤鲫褒瘪瘤瘫凛澎潭潦澳潘澈澜澄憔懊憎翩褥谴鹤憨履嬉豫缭撼擂擅蕾薛薇擎翰噩橱橙瓢蟥霍霎辙冀踱蹂蟆螃螟噪鹦黔穆篡篷篙篱儒膳鲸瘾瘸糙燎濒憾懈窿缰壕藐檬檐檩檀礁磷瞭瞬瞳瞪曙蹋蟋蟀嚎赡镣魏簇儡徽爵朦臊鳄糜癌懦豁臀藕藤瞻嚣鳍癞瀑襟璧戳攒孽蘑藻鳖蹭蹬簸簿蟹靡癣羹鬓攘蠕巍鳞糯譬霹躏髓蘸镶瓤矗");
            var array = (
                from x in chrs
                select x.ToString()).ToArray();
            return array;
        }


        /// <summary>
        ///     ls里的移除空白行
        /// </summary>
        /// <param name="ls"></param>
        /// <returns></returns>
        public static List<string> RemoveEmptyLines(IEnumerable<string> ls)
        {
            var list = (
                from x in ls
                where !string.IsNullOrWhiteSpace(x)
                select x.Trim()).ToList();
            return list;
        }

        /// <summary>
        ///     获取html源码里的代理
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static List<string> GetProxyList(string text)
        {
            var ips = new List<string>();
            try
            {
                var regexObj = new Regex(@"(\b(?:[0-9]{1,3}\.){3}[0-9]{1,3})[^\d]+(\d+)");
                var matchResult = regexObj.Match(text);
                while (matchResult.Success)
                {
                    ips.Add(matchResult.Groups[1].Value + ":" + matchResult.Groups[2].Value);
                    matchResult = matchResult.NextMatch();
                }
            }
            catch (ArgumentException ex)
            {
                // Syntax error in the regular expression
            }

            return ips;
        }

        /// <summary>
        ///     拆分任意类型数组
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="data"></param>
        /// <param name="size"></param>
        /// <returns></returns>
        public static List<T[]> SplitArray<T>(T[] data, int size)
        {
            var list = new List<T[]>();
            for (var i = 0; i < data.Length/size; i++)
            {
                var r = new T[size];
                Array.Copy(data, i*size, r, 0, size);
                list.Add(r);
            }

            if (data.Length % size == 0) return list;
            {
                var r = new T[data.Length%size];
                Array.Copy(data, data.Length - data.Length%size, r, 0, data.Length%size);
                list.Add(r);
            }
            return list;
        }

        //合并任意类型数据
        public static T[] MergeArray<T>(List<T[]> arraies)
        {
            var list = new List<T>();
            foreach (var item in arraies)
            {
                for (var i = 0; i < item.Length; i++) list.Add(item[i]);
            }
            var r = new T[list.Count];
            var n = 0;
            foreach (var x in list)
            {
                r[n++] = x;
            }
            return r;
        }

        /// <summary>
        ///     除除Ls里超长字符串
        /// </summary>
        /// <param name="ls"></param>
        /// <param name="length"></param>
        /// <returns></returns>
        public static List<string> RemoveLongLines(IEnumerable<string> ls, int length)
        {
            var list = (
                from x in ls
                select x.Trim()
                into x
                where x.Length <= length
                select x).ToList();
            return list;
        }


        /// <summary>
        ///     移除HTML标签
        /// </summary>
        /// <param name="html"></param>
        /// <returns></returns>
        public static string HtmlRemoveTags(string html)
        {
            while (true)
            {
                var num = html.IndexOf("<");
                if (num == -1)
                {
                    break;
                }
                var num2 = html.IndexOf(">", num);
                if (num2 == -1)
                {
                    break;
                }
                html = html.Remove(num, num2 - num + 1);
            }
            return html;
        }

        /// <summary>
        ///     获取文件MD5 Hash
        /// </summary>
        /// <param name="filepath"></param>
        /// <returns></returns>
        public static string GetFileHash(string filepath)
        {
            string result = null;
            try
            {
                if (File.Exists(filepath))
                {
                    var fileStream = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    return fileStream.GetMd5();
                }
            }
            catch
            {
                result = "";
            }
            return result;
        }

        #endregion
    }
}