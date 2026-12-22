using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using System.Windows.Forms;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using xNet.Helper;
using xNet.xNet.Helper;
using Image = System.Drawing.Image;
using ListBox = System.Windows.Forms.ListBox;
using Panel = System.Windows.Forms.Panel;

namespace xNet.Extensions
{
    public static class Extensions
    {


 
        public static string Psrsername(this Type type)
        {
            var typename = type.Name;

            if (typename == "DaMa2")
            {
                return "打码兔";
            }
            if (typename == "UUCloudOcr")
            {
                return "优优云";
            }
            if(typename== "UuCloud")
            {
                return "优优云";
            }
            if (typename == "FormOcr")
            {
                return "手工打码";
            }
            if (typename == "AliOcrWrapper")
            {
                return "云端加速识别";
            }

            if (typename == "BaXianOcr")
            {
                return "云端加速识别1";
            }

            if (typename == "AliOcr")
            {
                return "云端加速识别2";
            }

            if (typename.StartsWith("AntiVcOcr"))
            {
                return "本地验证码识别";
            }
            return typename;
        }


        ///// <summary>
        /////     识别验证码码,返回结果
        ///// </summary>
        ///// <param name="client"></param>
        ///// <param name="url"></param>
        ///// <returns></returns>
        //public static TskState AutoOcr(this IClient client, string url,string referer="")
        //{
        //    TskState r = Function.RetryIfWebError(() =>
        //    {
        //        byte[] bytes = client.GetBytes(url, referer);
        //        if (bytes == null) throw new RetryException("下载出错");
        //        return bytes.AutoOcr();
        //    }, 60, e => Thread.Sleep(1000));
        //    return r;
        //}

        ///// <summary>
        /////     识别验证码码,返回结果
        ///// </summary>
        ///// <param name="client"></param>
        ///// <param name="url"></param>
        ///// <param name="image"></param>
        ///// <returns></returns>
        //public static TskState AutoOcr(this IClient client, string url, out Image image)
        //{
        //    return client.AutoOcr(url, "", out image);
        //}
        //public static TskState AutoOcr(this IClient client, string url, string referer, out Image image)
        //{
        //lab1:
        //    try
        //    {
        //        HttpResult res = client.Get(url, referer);
        //        byte[] bytes = res.Bytes;
        //        image = bytes.ToImage();
        //        return bytes.AutoOcr();
        //    }
        //    catch (RetryException)
        //    {
        //        goto lab1;
        //    }

        //    catch (Exception ex)
        //    {
        //        throw new RetryException("下载出错" + ex);
        //    }
        //}
        //public static TskState AutoOcr(this byte[] bytes)
        //{
        //    return OcrService.AutoOcr(bytes);
        //}


        /// <summary>
        ///     获取图片Md5码
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public static string GetMd5(this Image image)
        {
            return image.ToBytes().GetMd5();
        }

        /// <summary>
        ///     byte[]转换成Image
        /// </summary>
        /// <param name="byteArrayIn">二进制图片流</param>
        /// <returns>Image</returns>
        public static Image ToImage(this byte[] byteArrayIn)
        {
            if (byteArrayIn == null)
                return null;
            using (var ms = new MemoryStream(byteArrayIn))
            {
                var returnImage = Image.FromStream(ms);
                ms.Flush();
                return returnImage;
            }
        }

        /// <summary>
        ///     返回字符串的 Utf-8模式
        /// </summary>
        /// <param name="str"></param>
        /// <param name="encodeing"></param>
        /// <returns></returns>
        public static string GetMd5(this string str, string encodeing = "")
        {
            if (encodeing.IsNullOrEmpty())
            {
                return Encoding.UTF8.GetBytes(str).GetMd5();
            }
            return Encoding.GetEncoding(encodeing).GetBytes(str).GetMd5();
        }


        public static bool IsNullOrEmpty(this string str)
        {
            return String.IsNullOrEmpty(str);
        }

        public static bool IsNullOrWhiteSpace(this string str)
        {
            return String.IsNullOrWhiteSpace(str);
        }

        public static bool IndexOf(this string str, string[] patterns, bool allMatch)
        {
            var count = 0;
            foreach (var pattern in patterns)
            {
                if (str.Contains(pattern))
                {
                    if (!allMatch) return true;
                    count++;
                }
            }
            return count == patterns.Length;
        }

        public static byte[] ToHMACSHA256(this string macData, string macKey)
        {
            var secretBytes = Encoding.UTF8.GetBytes(macKey);
            var dataBytes = Encoding.UTF8.GetBytes(macData);
            var mac = new HMACSHA256(secretBytes);
            return mac.ComputeHash(dataBytes);
        }

        public static byte[] ToSHA1(this string source)
        {
            var sha1 = new SHA1CryptoServiceProvider();
            return sha1.ComputeHash(Encoding.UTF8.GetBytes(source));
        }

        public static string Hash4SHA1(this string source)
        {
            return source.ToSHA1().ToBase64();
        }

        public static string ToBase64(this byte[] source)
        {
            return Convert.ToBase64String(source);
        }

        /// <summary>
        ///     utf-8方式base64
        /// </summary>
        /// <param name="encode"></param>
        /// <param name="source"></param>
        /// <returns></returns>
        public static string ToBase64(this string source, string encodeing = "")
        {
            if (encodeing.IsNullOrEmpty())
            {
                return Encoding.UTF8.GetBytes(source).ToBase64();
            }
            return Encoding.GetEncoding(encodeing).GetBytes(source).ToBase64();
        }

        //public static string GetIParea(this string ip)
        //{
        //    string result = "未知";


        //    Function.IgnoreException(() =>
        //    {
        //        string url = string.Format("http://ip.taobao.com/service/getIpInfo.php?ip={0}", ip);
        //        string text = new Client().Get(url).Text; //   url.GetHtml(null);

        //        text = text.DecodeStr();
        //        object addrJsonObj = xEngine.Commons.Json.DecodeJson(text);
        //        var data = xEngine.Commons.Json.GetNode<object>(addrJsonObj, "data") as Dictionary<string, object>;
        //        var country = xEngine.Commons.Json.GetNode<string>(data, "country");
        //        var region = xEngine.Commons.Json.GetNode<string>(data, "region");
        //        var city = xEngine.Commons.Json.GetNode<string>(data, "city");
        //        var isp = xEngine.Commons.Json.GetNode<string>(data, "isp");
        //        var area = xEngine.Commons.Json.GetNode<string>(data, "area");
        //        result = string.Concat(country, region, city, isp, "[", area, "]");
        //    }, 0, false);


        //    return result;
        //}

        /// <summary>
        ///     倒序字符串
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static string DescStr(this string str)
        {
            var sb = new StringBuilder();
            var tmp = str.ToArray();
            for (var i = tmp.Length - 1; i >= 0; i--)
            {
                sb.Append(tmp[i]);
            }
            return sb.ToString();
        }

        /// <summary>
        ///     字符对调换位
        /// </summary>
        /// <param name="str"></param>
        /// <param name="f">需要换位的起始位置,从1计数</param>
        /// <param name="l">另外一个位置</param>
        /// <returns></returns>
        public static string TP(this string str, int f, int l)
        {
            if (f <= str.Length && l <= str.Length)
            {
                f += 1;
                l += 1;
                var chars = str.ToArray();
                var tmp = chars[f];
                var tmp1 = chars[l];
                chars[l] = tmp;
                chars[f] = tmp1;
                str = String.Empty;
                foreach (var item in chars)
                {
                    str += item;
                }
                return str;
            }
            return str;
        }

        /// <summary>
        ///     返回字节Md5
        /// </summary>
        /// <param name="bytes"></param>
        /// <returns></returns>
        public static string GetMd5(this byte[] bytes)
        {
            return new MemoryStream(bytes).GetMd5();
        }


        /// <summary>
        ///     字符转int    转换失败时返回的id为0
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static int StrToInt(this string s)
        {
            int id;
            Int32.TryParse(s, out id); //这里当转换失败时返回的id为0
            return id;
        }

        /// <summary>
        /// 从指定的关健字位置 截取前面字符
        /// </summary>
        /// <param name="tips">原字符</param>
        /// <param name="indexof">要截的第一个字符位置</param>
        /// <returns></returns>
        public static string SubIndexOf(this string tips,string indexof)
        {
            if (tips.IsNullOrEmpty() || !tips.Contains(indexof))
                return tips;
           return tips.Substring(0, tips.IndexOf(indexof, StringComparison.Ordinal));
        }
        /// <summary>
        /// 从指定的关健字位置 截取后面的字符
        /// </summary>
        /// <param name="tips"></param>
        /// <param name="indexof"></param>
        /// <param name="pos"></param>
        /// <returns></returns>
        public static string SubAnyStrRight(this string tips, string indexof,int pos=1)
        {
            if (tips.IsNullOrEmpty() || !tips.Contains(indexof))
                return tips;
            var posleft = tips.IndexOf(indexof, StringComparison.Ordinal);
            var plsright = tips.IndexOf(indexof, StringComparison.Ordinal) + indexof.Length ;
            return tips.Substring(plsright, pos);
        }


         

        /// <summary>
        /// 获取汉字笔画数
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static int BiHua(this string s)
        { 
           var id=  GetGb2312StrokeCount.GetAllStrokeCount(s); //这里当转换失败时返回的id为0
          return id;
        }

        /// 获取汉字拼音首字母
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static string PinYinSzm(this string s)
        {
            var id = PinYin.ConverStrToPinying(s, true); 
            return id;
        }
        /// 获取汉字拼音首字母
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static string PinYinZm(this string s)
        {
            var id = PinYin.ConverStrToPinying(s);
            return id;
        }
        /// <summary>
        /// 使用字符分隔,并移险空行
        /// </summary>
        /// <param name="s"></param>
        /// <param name="defstr"></param>
        /// <returns></returns>
        public static string[] XSplit(this string s, string defstr, bool removeEmpty = true)
        {
            return XSplit(s, new[] {defstr}, removeEmpty);
        }

        /// <summary>
        ///     分离字符
        /// </summary>
        /// <param name="s"></param>
        /// <param name="defStr">默认为",",", ","----"</param>
        /// <returns></returns>
        public static string[] XSplit(this string s, string[] defStr = null, bool removeEmpty=true)
        {
            if (defStr == null)
            {
                defStr = new[]
                {
                    ",",
                    "，",
                    "----",
                    "\t",
                    " ",
                    ";",
                    "\r\n",
                    "\n",
                    ":"
                };
            } 
            var array = removeEmpty?s.Split(defStr, StringSplitOptions.RemoveEmptyEntries): s.Split(defStr,StringSplitOptions.None);
            return array;
        }


        /// <summary>
        ///     不区分大小写的字符替换
        /// </summary>
        /// <param name="source"></param>
        /// <param name="oldstr"></param>
        /// <param name="newstr"></param>
        /// <returns></returns>
        public static string XReplace(this string source, string oldstr, string newstr="")
        {
            if (String.IsNullOrEmpty(source))
            {
                return String.Empty;
            }
            if (oldstr.IsNullOrEmpty()) return source;
            return Strings.Replace(source, oldstr, newstr, 1, -1, CompareMethod.Text);
        }


        /// <summary>
        ///     List随机排序
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputList"></param>
        /// <returns></returns>
        public static List<T> RandomList<T>(this List<T> inputList)
        {
            //Copy to a array
            var copyArray = new T[inputList.Count];
            inputList.CopyTo(copyArray);
            //Add range
            var copyList = new List<T>();
            copyList.AddRange(copyArray);

            //Set outputList and random
            var outputList = new List<T>();
            var rd = new Random(DateTime.Now.Millisecond);

            while (copyList.Count > 0)
            {
                //Select an index and item
                var rdIndex = rd.Next(0, copyList.Count - 1);
                var remove = copyList[rdIndex];

                //remove it from copyList and add it to output
                copyList.Remove(remove);
                outputList.Add(remove);
            }
            return outputList;
        }


        /// <summary>
        ///     返回流的Md5
        /// </summary>
        /// <param name="stream"></param>
        /// <returns></returns>
        public static string GetMd5(this Stream stream)
        {
            var strs =
                from x in (IEnumerable<byte>) MD5.Create().ComputeHash(stream)
                select x.ToString("X").PadLeft(2, '0');
            return String.Join("", strs);
        }


        /// <summary>
        ///     委托跨线程写UI
        /// </summary>
        /// <param name="control"></param>
        /// <param name="func"></param>
        public static void Invoke(this Control control, Action action)
        {
            if (control.InvokeRequired) control.Invoke(action);
            else action();
            //control.Invoke(new MethodInvoker(action));
        }


        /// <summary>
        ///     设置控件Text内容
        /// </summary>
        /// <param name="control"></param>
        /// <param name="text"></param>
        public static void SetText(this Control control, string text)
        {
            var action = new Action(() => { control.Text = text; });
            Invoke(control, action);
        }

        /// <summary>
        ///     设置控件开关
        /// </summary>
        /// <param name="control"></param>
        /// <param name="enabled"></param>
        public static void setEnabled(this Control control, bool enabled)
        {
            var action = new Action(() => { control.Enabled = enabled; });
            Invoke(control, action);
        }

        /// <summary>
        ///     根据key设置Combox选择的项
        /// </summary>
        /// <param name="combox"></param>
        /// <param name="name"></param>
        public static void SelectForKey(this ComboBox combox, string name)
        {
            foreach (dynamic item in combox.Items)
            {
                if (item.Key == name)
                {
                    combox.SelectedItem = item;
                }
            }
        }

        /// <summary>
        ///     根据value设置Combox选择的项
        /// </summary>
        /// <param name="combox"></param>
        /// <param name="value"></param>
        public static void SelectForValue(this ComboBox combox, string value)
        {
            if (combox != null)
            {
                foreach (dynamic item in combox.Items)
                {
                    if (item.Value == value)
                    {
                        combox.SelectedItem = item;
                    }
                }
            }
        }

        /// <summary>
        ///     设置显示的是key,Value是值
        /// </summary>
        /// <param name="combox"></param>
        /// <param name="desc"></param>
        public static void SetMember(this ComboBox combox, bool desc = true)
        {
            if (desc)
            {
                combox.ValueMember = "Value";
                combox.DisplayMember = "Key";
            }
            else
            {
                combox.ValueMember = "Key";
                combox.DisplayMember = "Value";
            }
        }


        /// <summary>
        ///     设置显示的是值，value是key
        /// </summary>
        /// <param name="controls"></param>
        public static void SetControlComboxMember(this Control.ControlCollection controls)
        {
            foreach (var control in controls)
            {
                (control as UserControl)?.Controls.SetControlComboxMember();
                (control as GroupBox)?.Controls.SetControlComboxMember();
                (control as TabControl)?.Controls.SetControlComboxMember();
                (control as TabPage)?.Controls.SetControlComboxMember();
                (control as Panel)?.Controls.SetControlComboxMember();
                (control as SplitterPanel)?.Controls.SetControlComboxMember();
                (control as SplitContainer)?.Controls.SetControlComboxMember();
                var box = control as ComboBox;
                if (box != null)
                {
                    box.ValueMember = "Key";
                    box.DisplayMember = "Value";
                }
                var listBox = control as ListBox;
                if (listBox != null)
                {
                    listBox.ValueMember = "Key";
                    listBox.DisplayMember = "Value";
                }
            }
        }

        /// <summary>
        ///     GetImei调用方法
        /// </summary>
        private static int GetSP(string imei)
        {
            var s = 0;
            var n = 0;
            var temp = 0;
            for (var i = 0; i < imei.Length; i++)
            {
                if (i%2 == 1)
                {
                    n = Int32.Parse(imei.Substring(i, 1))*2;
                    temp = n%10 + n/10;
                    s = s + temp;
                }
                if (i%2 == 0)
                {
                    var length = i + 1;
                    if (length >= imei.Length)
                    {
                        n = Int32.Parse(imei.Substring(i, 1));
                    }
                    n = Int32.Parse(imei.Substring(i, 1));
                    s = s + n;
                }
            }
            return (10 - s%10)%10;
        }

        /// <summary>
        ///     生成小米手机IMEI码
        /// </summary>
        /// <param name="rm">随机实例</param>
        /// <param name="randInt">randInt随机范围:1,999999</param>
        /// <returns>IMEI</returns>
        public static string GetImei(this Random rm, int rand = 0)
        {
            var Tac = "860139";
            var Fac = "02";
            var temp = String.Empty;
            var mei = String.Empty;
            var text = String.Empty;
            for (var i = 0; i < 1; i++)
            {
                if (rand == 0)
                    temp = rm.Next(1, 999999).ToString();
                else temp = rand.ToString();
                for (var j = 0; 6 - temp.Length > 0; j++)
                {
                    temp += "0";
                }
                mei = Tac + Fac + temp;
                var sp = GetSP(mei).ToString();
                text = mei + sp;
            }
            return text;
        }

        public static long NextLong(this Random rand)
        {
            long tmp = rand.Next(Int32.MaxValue);
            tmp = tmp << 32;
            tmp += rand.Next(Int32.MaxValue);
            return tmp;
        }

        #region 图像处理部份

        /// <summary>
        ///     根据图形获取图形的扩展名
        /// </summary>
        /// <param name="image">图形</param>
        /// <returns>扩展名</returns>
        public static string GetImageExtension(this Image image)
        {
            var type = typeof (ImageFormat);
            var imageFormatList = type.GetProperties(BindingFlags.Static | BindingFlags.Public);
            for (var i = 0; i != imageFormatList.Length; i++)
            {
                var formatClass = (ImageFormat) imageFormatList[i].GetValue(null, null);
                if (formatClass.Guid.Equals(image.RawFormat.Guid))
                {
                    return imageFormatList[i].Name.ToLower();
                }
            }
            return "";
        }

        /// <summary>
        ///     获取Gif里最长的一帧
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        private static int GetGifMaxdelay(Image image)

        {
            var dim = new FrameDimension(image.FrameDimensionsList[0]);
            var count = image.GetFrameCount(dim);
            var maxdelay = 0;
            var maxdim = 0;

            #region 遍历图像帧

            for (var i = 0; i < count; i++)
            {
                image.SelectActiveFrame(dim, i); //激活当前帧 
                for (var j = 0; j < image.PropertyIdList.Length; j++) //遍历帧属性
                {
                    if ((int) image.PropertyIdList.GetValue(j) == 0x5100) //如果是延迟时间
                    {
                        var pItem = (PropertyItem) image.PropertyItems.GetValue(j); //获取延迟时间属性

                        var delayByte = new byte[4]; //延迟时间，以1/100秒为单位

                        delayByte[0] = pItem.Value[i*4];
                        delayByte[1] = pItem.Value[1 + i*4];
                        delayByte[2] = pItem.Value[2 + i*4];
                        delayByte[3] = pItem.Value[3 + i*4];
                        var delay = BitConverter.ToInt32(delayByte, 0)*10; //乘以10，获取到毫秒
                        if (delay > maxdelay) //记下最大帧
                        {
                            maxdelay = delay;
                            maxdim = i;
                        }
                        break;
                    }
                }
            }

            #endregion

            return maxdim;
        }


        /// <summary>
        ///     字节转成图像文件
        /// </summary>
        /// <param name="bytes"></param>
        /// <returns></returns>
        public static Image GetImage(this byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes))
            {
                return Image.FromStream(stream);
            }
        }

        /// <summary>
        ///     根据一个固定值生成伸缩图片的大小
        /// </summary>
        /// <param name="oldWidth"></param>
        /// <param name="oldHeight"></param>
        /// <param name="fixedValue"></param>
        /// <returns></returns>
        private static Size CalculateNetImageSize(int oldWidth, int oldHeight, double fixedValue)
        {
            var temp = oldWidth >= oldHeight ? oldWidth : oldHeight;
            var percent = fixedValue/temp;
            var newWidth = Convert.ToInt32(oldWidth*percent);
            var newHeight = Convert.ToInt32(oldHeight*percent);
            return new Size(newWidth, newHeight);
        }

        /// <summary>
        ///     自动提取Gif图片里最长的一个，并压缩处理
        /// </summary>
        /// <param name="image"></param>
        /// <param name="zip"></param>
        /// <returns></returns>
        public static Image GifTojpge(this Image image, bool zip = true)
        {
            var imgHeight = image.Height;
            var imgWidth = image.Width;
            string formetType = image.GetImageExtension();

            if (formetType.ToLower() == "gif")
            {
                var dim = new FrameDimension(image.FrameDimensionsList[0]);
                var maxdim = GetGifMaxdelay(image); //选择时间最长的帧
                image.SelectActiveFrame(dim, maxdim);
            }

            #region 压缩图片算法

            if (zip)
            {
                if (imgWidth > 180 || imgHeight > 180)
                {
                    // 计算伸缩图的宽、高
                    var newSize = CalculateNetImageSize(imgWidth, imgHeight, 180);
                    imgWidth = newSize.Width;
                    imgHeight = newSize.Height;
                }
            }

            #endregion

            #region 画图工作

            var image2 = new Bitmap(imgWidth, imgHeight);
            var graphics = Graphics.FromImage(image2);
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(image, new Rectangle(0, 0, imgWidth, imgHeight)); //开始画画
            graphics.Dispose();
            image.Dispose();

            #endregion

            return image2;
        }

        public static Image ImageZip(this Image image, int fixedvalue = 180)
        {
            #region 压缩图片算法

            var imgHeight = image.Height;
            var imgWidth = image.Width;
            if (imgWidth > 180 || imgHeight > 180)
            {
                // 计算伸缩图的宽、高
                var newSize = CalculateNetImageSize(imgWidth, imgHeight, fixedvalue);
                imgWidth = newSize.Width;
                imgHeight = newSize.Height;
            }

            #endregion

            #region 画图工作

            var image2 = new Bitmap(imgWidth, imgHeight);
            var graphics = Graphics.FromImage(image2);
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(image, new Rectangle(0, 0, imgWidth, imgHeight)); //开始画画
            graphics.Dispose();
            image.Dispose();

            #endregion

            return image2;
        }

        /// <summary>
        ///     将图片Image转换成Byte[]
        /// </summary>
        /// <param name="image">image对象</param>
        /// <returns></returns>
        public static byte[] ToBytes(this Image image)
        {
            if (image == null)
            {
                return null;
            }
            byte[] data = null;
            var imageFormat = GetImageFormat(image);
            using (var ms = new MemoryStream())
            {
                using (var bitmap = new Bitmap(image))
                {
                    bitmap.Save(ms, imageFormat);
                    ms.Position = 0;
                    data = new byte[ms.Length];
                    ms.Read(data, 0, Convert.ToInt32(ms.Length));
                    ms.Flush();
                }
            }
            return data;
        }

        /// <summary>
        ///     获取图像类型
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public static ImageFormat GetImageFormat(this Image image)
        {
            var hzm = GetImageExtension(image);
            switch (hzm)
            {
                //JPG格式 
                case "jpg":
                    return ImageFormat.Jpeg;
                //GIF格式 
                case "gif":
                    return ImageFormat.Gif;
                //BMP格式 
                case "bmp":
                    return ImageFormat.Bmp;
                //PNG格式 
                case "png":
                    return ImageFormat.Png;
                case "icon":
                    return ImageFormat.Icon;
                //其他格式 
                default:
                    return ImageFormat.Jpeg;
            }
        }

        #endregion

        #region 时间操作扩展


        /// <summary>取得某月的第一天</summary>
        /// <param name="datetime">要取得月份第一天的时间</param>
        /// <returns></returns>
        public static DateTime FirstDayOfMonth(this DateTime datetime)
        {
            DateTime dateTime = datetime.AddDays((double)(1 - datetime.Day));
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 0, 0, 0);
        }

        public static DateTime LastDayOfMonth(this DateTime datetime)
        {
            DateTime dateTime1 = datetime.AddDays((double)(1 - datetime.Day));
            dateTime1 = dateTime1.AddMonths(1);
            DateTime dateTime2 = dateTime1.AddDays(-1.0);
            return new DateTime(dateTime2.Year, dateTime2.Month, dateTime2.Day, 23, 59, 59);
        }

        public static DateTime FirstDayOfPreviousMonth(this DateTime datetime)
        {
            DateTime dateTime = datetime.AddDays((double)(1 - datetime.Day)).AddMonths(-1);
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 0, 0, 0);
        }

        public static DateTime LastDayOfPrdviousMonth(this DateTime datetime)
        {
            DateTime dateTime = datetime.AddDays((double)(1 - datetime.Day)).AddDays(-1.0);
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 23, 59, 59);
        }

        /// <summary>
        ///     返回时间的简写
        /// </summary>
        /// <param name="time"></param>
        /// <returns></returns>
        public static string SimpleHms(this DateTime time)
        {
            return time.ToString("HH:mm:ss.ff ");
        }


        public static DateTime? FormatDate(this string strDate)
        {
            if (String.IsNullOrEmpty(strDate))
            {
                return null;
            }
            DateTime value;
            if (DateTime.TryParseExact(strDate, "yyyy年MM月dd日 HH时mm分", null, DateTimeStyles.None, out value))
            {
                return value;
            }
            return null;
        }

        public static DateTime? FormatDate(this string strDate, string format)
        {
            if (String.IsNullOrEmpty(strDate))
            {
                return null;
            }
            DateTime value;
            if (DateTime.TryParseExact(strDate, format, null, DateTimeStyles.None, out value))
            {
                return value;
            }
            return null;
        }

        public static string DateTimeToString(this DateTime date, string format)
        {
            return date.ToString(format);
        }

        public static string DateTimeToString(this DateTime date)
        {
            return date.ToString("yyyy年MM月dd日 HH时mm分ss秒");
        }

        /// <summary>
        ///     取0.xxxxx类时间
        /// </summary>
        /// <param name="date"></param>
        /// <returns></returns>
        public static string GetJsRandom(this DateTime date)
        {
            return String.Concat("0.", date.JsTime());
        }

        /// <summary>
        ///     取Ulinx时间戳
        /// </summary>
        /// <param name="time"></param>
        /// <returns></returns>
        public static string JsTime(this DateTime time)
        {
            var totalMilliseconds = (long) 0;
            var dateTime = new DateTime(1970, 1, 1);
            var universalTime = time.ToUniversalTime() - dateTime;
            totalMilliseconds = (long) (universalTime.TotalMilliseconds + 0.5);
            return totalMilliseconds.ToString();
        }


        /// <summary>
        ///     取小米类长Ulinx时间戳
        /// </summary>
        /// <returns></returns>
        public static long JsLongTime(this DateTime time)
        {
            var dateTime = new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc);
            return (long) (time.Subtract(dateTime).TotalSeconds*1000);
        }

        #endregion

        #region NXVF扩展类

        /// <summary>
        ///     加密
        /// </summary>
        /// <param name="n">密钥</param>
        /// <returns></returns>
        public static string ToMD5(this string n)
        {
            var result = Encoding.Default.GetBytes(n);
            MD5 md5 = new MD5CryptoServiceProvider();
            var output = md5.ComputeHash(result);
            md5.Clear();
            return BitConverter.ToString(output).Replace("-", "");
        }

        /// <summary>
        ///     utf-8方式base64
        /// </summary>
        /// <param name="encode"></param>
        /// <param name="source"></param>
        /// <returns></returns>
        public static string ToBase64(this string source)
        {
            var bytes = Encoding.UTF8.GetBytes(source);
            return Convert.ToBase64String(bytes);
        }

        public static string NxEncrypt(this string content, string desKey)
        {
            try
            {
                var des = new DESCryptoServiceProvider();
                des.Mode = CipherMode.ECB;
                var keys = new byte[8];
                if (desKey.Length < 8)
                {
                    var tmpkeys = Encoding.UTF8.GetBytes(desKey);
                    for (var i = 0; i < keys.Length; i++)
                    {
                        if (tmpkeys.Length > i)
                            keys[i] = tmpkeys[i];
                        else
                            keys[i] = 0;
                    }
                }
                else
                    keys = Encoding.UTF8.GetBytes(desKey.Substring(0, 8));

                des.Key = keys;
                des.IV = des.Key;
                var inputByteArray = Encoding.UTF8.GetBytes(content);
                var ms = new MemoryStream();
                var cs = new CryptoStream(ms, des.CreateEncryptor(), CryptoStreamMode.Write);
                cs.Write(inputByteArray, 0, inputByteArray.Length);
                cs.FlushFinalBlock();
                var sb = new StringBuilder();
                foreach (var item in ms.ToArray())
                {
                    sb.Append(item.ToString());
                    sb.Append("_");
                }
                if (sb.Length > 0)
                {
                    sb = sb.Remove(sb.Length - 1, 1);
                }
                return sb.ToString();
            }
            catch (Exception e)
            {
                return content;
            }
        }

        /// <summary>
        ///     标准DES解密
        /// </summary>
        /// <param name="content">密文以下划线链接的byte值数据</param>
        /// <param name="desKey">密匙</param>
        /// <returns>明文</returns>
        public static string NxDecrypt(this string content, string desKey)
        {
            try
            {
                var des = new DESCryptoServiceProvider();
                des.Mode = CipherMode.ECB;
                var keys = new byte[8];
                if (desKey.Length < 8)
                {
                    var tmpkeys = Encoding.UTF8.GetBytes(desKey);
                    for (var i = 0; i < keys.Length; i++)
                    {
                        if (tmpkeys.Length > i)
                            keys[i] = tmpkeys[i];
                        else
                            keys[i] = 0;
                    }
                }
                else
                    keys = Encoding.UTF8.GetBytes(desKey.Substring(0, 8));

                des.Key = keys;
                des.IV = des.Key;
                var data = content.Split('_');
                var inputByteArray = new byte[data.Length];
                ; //Convert.FromBase64String(encryptText);
                for (var i = 0; i < data.Length; i++)
                {
                    inputByteArray[i] = Convert.ToByte(data[i]);
                }
                var ms = new MemoryStream();
                var cs = new CryptoStream(ms, des.CreateDecryptor(), CryptoStreamMode.Write);
                cs.Write(inputByteArray, 0, inputByteArray.Length);
                cs.FlushFinalBlock();
                Encoding encoding = new UTF8Encoding();
                return encoding.GetString(ms.ToArray());
            }
            catch (Exception e)
            {
                return content;
            }
        }

        /// <summary>
        ///     转换boolean
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static bool ToBoolean(this string str)
        {
            if (String.IsNullOrEmpty(str)) return false;
            return Convert.ToBoolean(str);
        }

        /// <summary>
        ///     将string类型转为long型
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static long ToLong(this string str)
        {
            if (str == null || str.Equals("") || !str.IsNum()) return 0;
            return Int64.Parse(str);
        }

        /// <summary>
        ///     将string字符串转换成int型
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static int ToInt32(this string str)
        {
            if (str == null || str.Equals("") || !str.IsNum()) return 0;
            return Convert.ToInt32(str);
        }

        /// <summary>
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static decimal ToDecimal(this string str)
        {
            try
            {
                if (String.IsNullOrEmpty(str)) return 0;
                return Decimal.Parse(str);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static double ToDouble(this string str)
        {
            try
            {
                if (String.IsNullOrEmpty(str)) return 0;
                return Double.Parse(str);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static double ToDouble(this decimal n)
        {
            try
            {
                return Convert.ToDouble(n);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static int ToInt32(this decimal n)
        {
            try
            {
                return Convert.ToInt32(n);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        ///     是否是Email地址
        /// </summary>
        /// <param name="email"></param>
        /// <returns></returns>
        public static bool IsEmail(this string email)
        {
            //w+([-+.]w+)*@w+([-.]w+)*.w+([-.]w+)*
            var regex = new Regex(@"^[a-zA-Z0-9_-]+@[a-zA-Z0-9_-]+(\.[a-zA-Z0-9_-]+)+$");
            return regex.IsMatch(email.Trim());
        }

        /// <summary>
        ///     判断字符串是否为数字
        /// </summary>
        /// <param name="inString"></param>
        /// <returns></returns>
        public static bool IsNum(this string inString)
        {
            var regex = new Regex("^\\d+$");
            return regex.IsMatch(inString.Trim());
        }

        /// <summary>
        ///     是否包含sql特殊字符
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static bool CheckSql(this string str)
        {
            var pattern =
                @"select|insert|delete|from|count\(|drop table|update|truncate|asc\(|mid\(|char\(|xp_cmdshell|exec   master|netlocalgroup administrators|:|net user|""|or|and";
            if (Regex.IsMatch(str, pattern, RegexOptions.IgnoreCase) ||
                Regex.IsMatch(str, @"[-|;|,|\/|\(|\)|\[|\]|\}|\{|%|@|\*|!|\']"))
                return true;
            return false;
        }

        /// <summary>
        ///     将字符串数组转换为以某个分隔符隔开的字符串，默认为','
        /// </summary>
        /// <param name="array">集合</param>
        /// <param name="sp">分割符</param>
        /// <returns></returns>
        public static string ArrayToString<T>(this IEnumerable<T> array, string sp = ",")
        {
            return String.Join(sp, array);

            //foreach (T item in array)
            //{
            //    result += item + sp;
            //}
            //if (result == "")
            //{
            //    return "";
            //}
            //return result.Substring(0, result.Length - 1);
        }

        /// <summary>
        ///     修改List泛内的某项
        /// </summary>
        /// <typeparam name="T">类型</typeparam>
        /// <param name="array">List泛</param>
        /// <param name="where">条件</param>
        /// <param name="newobjs">新的值</param>
        public static IList<T> AddOrEdit<T>(this IList<T> array, Func<T, bool> where, T newobjs)
        {
            var lst = new List<T>();
            if (array.Any(@where))
            {
                foreach (var item in array.ToArray())
                {
                    if (@where(item))
                    {
                        lst.Remove(item);
                        lst.Add(newobjs);
                        //var allpro = item.GetType().GetProperties();
                        //foreach (PropertyInfo pi in allpro)
                        //{
                        //    pi.SetValue(item, pi.GetValue(newobjs, null), null);
                        //    Logger.Default.Info(pi.GetValue(item, null).ToString());
                        //}
                    }
                    else
                    {
                        lst.Add(item);
                    }
                }
            }
            else
            {
                array.Add(newobjs);
                lst = array.ToList();
            }
            return lst;
        }


        public static string Join<T>(this IList<T> lst, string splitSting = "\t")
        {
            return String.Join(splitSting, lst);
        }

        #endregion

        #region DataGridView辅助类

        //public static void AddRow(this DataGridView dgAccList, ref Dictionary<string, DataGridViewRow> DictRows)
        //{
        //    while (Account.Queues.Count > 0)
        //    {
        //        Account acc = Account.GetNextAccount();
        //        if (!(from DataGridViewRow row in dgAccList.Rows
        //            where row.Cells[0].Value != null && row.Cells[0].Value.ToString() == acc.Username
        //            select row.Cells[0]).Any())
        //        {
        //            int index = dgAccList.Rows.Add();
        //            dgAccList.Rows[index].Tag = acc;
        //            dgAccList.Rows[index].Cells[0].Value = acc.Username;
        //            if (DictRows.ContainsKey(acc.Username))
        //            {
        //                DictRows[acc.Username] = dgAccList.Rows[index];
        //            }
        //            else
        //            {
        //                DictRows.Add(acc.Username, dgAccList.Rows[index]);
        //            }
        //        }
        //    }
        //}

        //public static void ClearCells(this DataGridView dgAccList,int cells)
        //{
        //    foreach (DataGridViewRow row in  dgAccList.Rows)
        //    {
        //        row.Cells[cells].Value = "";
        //    }

        //}

        //public static List<string> GetAccList(this DataGridView dgAccList)
        //{
        //    return (from DataGridViewRow row in dgAccList.Rows
        //        where row.Cells[0].Value != null
        //        select (row.Tag as Account).ToString())
        //        .ToList<string>();
        //}

        #endregion

        #region String.Format的修改版 +static string NewFormat(string format, params object[] obj)

        /// <summary>
        ///     将字符中的格式项替换为指定数组中相应实例的值的文本等效项。
        /// </summary>
        /// <param name="format">带格式项的字符串</param>
        /// <param name="obj">文本等效项的数组</param>
        /// <returns>返回替换后字符串</returns>
        public static string XFormat(string format, params object[] obj)
        {
            var max = NewIndex(format);
            if (obj.Length - max >= 1) return String.Format(format, obj);
            var objs = new object[max + 1];
            obj.CopyTo(objs, 0);
            return String.Format(format, objs);
        }

        /// <summary>
        ///     获取字符串中要填充的索引最大值
        /// </summary>
        /// <param name="format">要搜索的字符串</param>
        /// <returns>索引的最大值</returns>
        private static int NewIndex(string format)
        {
            var regexObj = new Regex(@"\{\d+\}");
            return regexObj.Matches(format).Count;
        }

        #endregion



        #region 处理数据类型转换，数制转换、编码转换相关的类

        /// <summary>
        /// 将byte[]转换成int
        /// </summary>
        /// <param name="data">需要转换成整数的byte数组</param>
        public static int BytesToInt32(this byte[] data)
        {
            int num;
            if ((int) data.Length >= 4)
            {
                int num1 = 0;
                if ((int) data.Length >= 4)
                {
                    byte[] numArray = new byte[4];
                    Buffer.BlockCopy(data, 0, numArray, 0, 4);
                    num1 = BitConverter.ToInt32(numArray, 0);
                }
                num = num1;
            }
            else
            {
                num = 0;
            }
            return num;
        }


        /// <summary>
        /// 将byte[]转换成string
        /// </summary>
        /// <param name="bytes">要转换的字节数组</param>
        public static string BytesToString(this byte[] bytes,string encoding = "")
        {
            Encoding e ;
            if (encoding.IsNullOrEmpty())
            {
                e = Encoding.Default;
            }
            else
            {
                e = Encoding.GetEncoding(encoding);
            }
             
            return e.GetString(bytes);
        }


        /// <summary>
        /// byte[]转16进制字符串
        /// </summary>
        /// <param name="bytes"></param>
        /// <returns></returns>
        public static string BytesToHexString(this byte[] bytes) // 0xae00cf => "AE00CF "

        {
            string hexString = String.Empty;
            if (bytes != null)
            {
                StringBuilder strB = new StringBuilder();
                foreach (byte t in bytes)
                {
                    strB.Append(t.ToString("X2"));
                }
                hexString = strB.ToString();
            }
            return hexString;
        }


        /// <summary>
        /// 进制校验,只能是2,8,10,16四个值
        /// </summary>
        /// <param name="int_0"></param>
        /// <returns></returns>
        private static bool CheckIntBaseValue(this int int_0)
        {
            return ((int_0 == 2 || int_0 == 8 || int_0 == 10 || int_0 == 16));
        }

        /// <summary>
        /// 实现各进制数间的转换。ConvertBase("15",10,16)表示将十进制数15转换为16进制的数。
        /// </summary>
        /// <param name="value">要转换的值,即原值</param>
        /// <param name="from">原值的进制,只能是2,8,10,16四个值。</param>
        /// <param name="to">要转换到的目标进制，只能是2,8,10,16四个值。</param>
        public static string ConvertBase(string value, int from, int to)
        {
            if (!@from.CheckIntBaseValue())
            {
                throw new ArgumentException("参数from只能是2,8,10,16四个值。");
            }
            if (!to.CheckIntBaseValue())
            {
                throw new ArgumentException("参数to只能是2,8,10,16四个值。");
            }
            int num = Convert.ToInt32(value, @from);
            string str = Convert.ToString(num, to);
            if (to == 2)
            {
                switch (str.Length)
                {
                    case 3:
                        {
                            str = String.Concat("00000", str);
                            break;
                        }
                    case 4:
                        {
                            str = String.Concat("0000", str);
                            break;
                        }
                    case 5:
                        {
                            str = String.Concat("000", str);
                            break;
                        }
                    case 6:
                        {
                            str = String.Concat("00", str);
                            break;
                        }
                    case 7:
                        {
                            str = String.Concat("0", str);
                            break;
                        }
                }
            }
            return str;
        }


        /// <summary>
		/// 将数据转换为指定类型
		/// </summary>
		/// <param name="data">转换的数据</param>
		/// <param name="targetType">转换的目标类型</param>
		public static object ConvertTo(this object data, Type targetType)
        {
            object obj;
            if ((data == null ? 0 : (!Convert.IsDBNull(data) ? 1 : 0)) == 0)
            {
                obj = (object)null;
            }
            else
            {
                Type type = data.GetType();
                if (targetType == type)
                    obj = data;
                else if ((targetType == typeof(Guid) || targetType == typeof(Guid?) ? (type != typeof(string) ? 1 : 0) : 1) == 0)
                    obj = !String.IsNullOrEmpty(data.ToString()) ? (object)new Guid(data.ToString()) : (object)null;
                else if (targetType.IsEnum)
                {
                    try
                    {
                        obj = Enum.Parse(targetType, data.ToString(), true);
                    }
                    catch
                    {
                        obj = Enum.ToObject(targetType, data);
                    }
                }
                else
                {
                    if (targetType.IsGenericType)
                        targetType = targetType.GetGenericArguments()[0];
                    obj = Convert.ChangeType(data, targetType);
                }
            }
            return obj;
        }


        /// <summary>
		/// 将数据转换为指定类型
		/// </summary>
		/// <typeparam name="T">转换的目标类型</typeparam>
		/// <param name="data">转换的数据</param>
		public static T ConvertTo<T>(this object data)
        {
            T t;
            T t1;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                object obj = data.ConvertTo(typeof(T));
                if (obj != null)
                {
                    t1 = (T)obj;
                }
                else
                {
                    t = default(T);
                    t1 = t;
                }
            }
            else
            {
                t = default(T);
                t1 = t;
            }
            return t1;
        }



        ///  <summary> 转半角的函数(DBC case) </summary>
		///  <param name="input">任意字符串</param>
		///  <returns>半角字符串</returns>
		/// <remarks>
		/// 全角空格为12288，半角空格为32
		/// 其他字符半角(33-126)与全角(65281-65374)的对应关系是：均相差65248
		/// </remarks>
		public static string ConvertToDBC(this string input)
        {
            char[] charArray = input.ToCharArray();
            for (int i = 0; i < (int)charArray.Length; i++)
            {
                if (charArray[i] == '\u3000')
                {
                    charArray[i] = ' ';
                }
                else if ((charArray[i] > '\uFF00' && charArray[i] < '｟'))
                {
                    charArray[i] = (char)(charArray[i] - 65248);
                }
            }
            return new string(charArray);
        }


        ///  <summary>
		///  转全角的函数(SBC case)
		///  </summary>
		///  <param name="input">任意字符串</param>
		///  <returns>全角字符串</returns>
		/// <remarks>
		/// 全角空格为12288，半角空格为32
		/// 其他字符半角(33-126)与全角(65281-65374)的对应关系是：均相差65248
		/// </remarks>
		public static string ConvertToSBC(this string input)
        {
            char[] charArray = input.ToCharArray();
            for (int i = 0; i < (int)charArray.Length; i++)
            {
                if (charArray[i] == ' ')
                {
                    charArray[i] = '\u3000';
                }
                else if (charArray[i] < '\u007F')
                {
                    charArray[i] = (char)(charArray[i] + 65248);
                }
            }
            return new string(charArray);
        }
 

        /// <summary>
        /// 将string转换成byte[]
        /// </summary>
        /// <param name="text">要转换的字符串</param>
        public static byte[] StringToBytes(this string text, Encoding encoding = null)
        {
            if (encoding == null)
            {
                encoding = Encoding.Default;
            } 
            return encoding.GetBytes(text);
        }
 
        /// <summary>
        /// 将数据转换为布尔类型  转换失败返回默认值
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static bool ToBoolean<T>(this T data, bool defValue)
        {
            bool flag;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    flag = Convert.ToBoolean(data);
                }
                catch
                {
                    flag = defValue;
                }
            }
            else
            {
                flag = defValue;
            }
            return flag;
        }

        /// <summary>
        /// 将数据转换为布尔类型  转换失败返回 默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static bool ToBoolean(this string data, bool defValue)
        {
            bool flag;
            if (!String.IsNullOrEmpty(data))
            {
                bool flag1 = false;
                flag = (!Boolean.TryParse(data, out flag1) ? defValue : flag1);
            }
            else
            {
                flag = defValue;
            }
            return flag;
        }

        /// <summary>
        /// 将数据转换为布尔类型  转换失败返回 默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static bool ToBoolean(this object data, bool defValue)
        {
            bool flag;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    flag = Convert.ToBoolean(data);
                }
                catch
                {
                    flag = defValue;
                }
            }
            else
            {
                flag = defValue;
            }
            return flag;
        }

        /// <summary>
        /// 将数据转换为DateTime  转换失败返回默认值
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static DateTime ToDateTime<T>(this T data, DateTime defValue)
        {
            DateTime dateTime;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    dateTime = Convert.ToDateTime(data);
                }
                catch
                {
                    dateTime = defValue;
                }
            }
            else
            {
                dateTime = defValue;
            }
            return dateTime;
        }

        /// <summary>
        /// 将数据转换为DateTime  转换失败返回 默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static DateTime ToDateTime(this object data, DateTime defValue)
        {
            DateTime dateTime;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    dateTime = Convert.ToDateTime(data);
                }
                catch
                {
                    dateTime = defValue;
                }
            }
            else
            {
                dateTime = defValue;
            }
            return dateTime;
        }

        /// <summary>
        /// 将数据转换为DateTime  转换失败返回 默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static DateTime ToDateTime(this string data, DateTime defValue)
        {
            DateTime dateTime;
            if (!String.IsNullOrEmpty(data))
            {
                DateTime now;
                dateTime = (!DateTime.TryParse(data, out now) ? defValue : now);
            }
            else
            {
                dateTime = defValue;
            }
            return dateTime;
        }

        /// <summary>
        /// 将数据转换为Decimal  转换失败返回默认值
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static decimal ToDecimal<T>(this T data, decimal defValue)
        {
            decimal num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Convert.ToDecimal(data);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为Decimal  转换失败返回 默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static decimal ToDecimal(this object data, decimal defValue)
        {
            decimal num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Convert.ToDecimal(data);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为Decimal  转换失败返回 默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static decimal ToDecimal(this string data, decimal defValue)
        {
            decimal num;
            if (!String.IsNullOrEmpty(data))
            {
                decimal num1 = new decimal(0);
                num = (!Decimal.TryParse(data, out num1) ? defValue : num1);
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为双精度浮点型   转换失败返回默认值
        /// </summary>
        /// <typeparam name="T">数据的类型</typeparam>
        /// <param name="data">要转换的数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static double ToDouble<T>(this T data, double defValue)
        {
            double num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Convert.ToDouble(data);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为双精度浮点型,并设置小数位   转换失败返回默认值
        /// </summary>
        /// <typeparam name="T">数据的类型</typeparam>
        /// <param name="data">要转换的数据</param>
        /// <param name="decimals">小数的位数</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static double ToDouble<T>(this T data, int decimals, double defValue)
        {
            double num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Math.Round(Convert.ToDouble(data), decimals);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为双精度浮点型  转换失败返回默认值
        /// </summary>
        /// <param name="data">要转换的数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static double ToDouble(this object data, double defValue)
        {
            double num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Convert.ToDouble(data);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为双精度浮点型  转换失败返回默认值
        /// </summary>
        /// <param name="data">要转换的数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static double ToDouble(this string data, double defValue)
        {
            double num;
            if (!String.IsNullOrEmpty(data))
            {
                double num1 = 0;
                num = (!Double.TryParse(data, out num1) ? defValue : num1);
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为双精度浮点型,并设置小数位  转换失败返回默认值
        /// </summary>
        /// <param name="data">要转换的数据</param>
        /// <param name="decimals">小数的位数</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static double ToDouble(this object data, int decimals, double defValue)
        {
            double num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Math.Round(Convert.ToDouble(data), decimals);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为双精度浮点型,并设置小数位  转换失败返回默认值
        /// </summary>
        /// <param name="data">要转换的数据</param>
        /// <param name="decimals">小数的位数</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static double ToDouble(this string data, int decimals, double defValue)
        {
            double num;
            if (!String.IsNullOrEmpty(data))
            {
                double num1 = 0;
                num = (!Double.TryParse(data, out num1) ? defValue : Math.Round(num1, decimals));
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为单精度浮点型  转换失败 返回默认值
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static float ToFloat<T>(this T data, float defValue)
        {
            float single;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    single = Convert.ToSingle(data);
                }
                catch
                {
                    single = defValue;
                }
            }
            else
            {
                single = defValue;
            }
            return single;
        }

        /// <summary>
        /// 将数据转换为单精度浮点型   转换失败返回默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static float ToFloat(this object data, float defValue)
        {
            float single;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    single = Convert.ToSingle(data);
                }
                catch
                {
                    single = defValue;
                }
            }
            else
            {
                single = defValue;
            }
            return single;
        }

        /// <summary>
        /// 将数据转换为单精度浮点型   转换失败返回默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static float ToFloat(this string data, float defValue)
        {
            float single;
            if (!String.IsNullOrEmpty(data))
            {
                float single1 = 0f;
                single = (!Single.TryParse(data, out single1) ? defValue : single1);
            }
            else
            {
                single = defValue;
            }
            return single;
        }

        /// <summary>
        /// 将数据转换为整型   转换失败返回默认值
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static int ToInt32<T>(this T data, int defValue)
        {
            int num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Convert.ToInt32(data);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为整型   转换失败返回默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static int ToInt32(this string data, int defValue)
        {
            int num;
            if (!String.IsNullOrEmpty(data))
            {
                int num1 = 0;
                num = (!Int32.TryParse(data, out num1) ? defValue : num1);
            }
            else
            {
                num = defValue;
            }
            return num;
        }

        /// <summary>
        /// 将数据转换为整型  转换失败返回默认值
        /// </summary>
        /// <param name="data">数据</param>
        /// <param name="defValue">默认值</param>
        /// <returns></returns>
        public static int ToInt32(this object data, int defValue)
        {
            int num;
            if ((data != null && !Convert.IsDBNull(data)))
            {
                try
                {
                    num = Convert.ToInt32(data);
                }
                catch
                {
                    num = defValue;
                }
            }
            else
            {
                num = defValue;
            }
            return num;
        }
        #endregion


        public static string UrlEncode(this string str)
        {
            return UrlEncode(str, Encoding.UTF8);
        }
        public static string UrlEncode(this string str, Encoding encoding)
        { 
            return HttpUtility.UrlEncode(str, encoding); 
        }

        public static string UrlDecode(this string str)
        {
            return UrlDecode(str, Encoding.UTF8);
        }
        public static string UrlDecode(this string str, Encoding encoding)
        {
            return HttpUtility.UrlDecode(str, encoding);
        }


        /// <summary>
        /// 把列表拼成字符串
        /// </summary>
        /// <param name="list"></param>
        /// <param name="separator">字符串的间隔符</param>
        /// <returns></returns>
        public static string JoinString(this IList<string> list)
        {
            return JoinString(list, "", "", "");
        } 

        /// <summary>
        /// 把列表拼成字符串
        /// </summary>
        /// <param name="list"></param>
        /// <param name="separator">字符串的间隔符</param>
        /// <returns></returns>
        public static string JoinString(this IList<string> list, string separator)
        {
            return JoinString(list, separator, "", "");
        }

        /// <summary>
        /// 把列表拼成字符串
        /// </summary>
        /// <param name="list"></param>
        /// <param name="separator">字符串的间隔符</param>
        /// <param name="mark">每个字符的边界，如1,2-->'1','2',其中“'”用此参数指定</param>
        /// <returns></returns>
        public static string JoinString(this IList<string> list, string separator, string mark)
        { return JoinString(list, separator, mark, mark); }

        /// <summary>
        /// 把列表拼成字符串，注意：边界，如1,2-->'1','2',其中“'”用此参数指定
        /// </summary>
        /// <param name="list"></param>
        /// <param name="separator">字符串的间隔符</param>
        /// <param name="itemStart">前边界</param>
        /// <param name="itemEnd">后边界</param>
        /// <returns></returns>
        public static string JoinString(this IList<string> list, string separator, string itemStart, string itemEnd)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(itemStart);
                sb.Append(list[i]);
                sb.Append(itemEnd);
                if (i != list.Count - 1)
                { sb.Append(separator); }
            }
            return sb.ToString();
        }

        /// <summary>
        /// 比较两个列表是否相同
        /// </summary>
        /// <param name="list1"></param>
        /// <param name="list2"></param>
        /// <returns></returns>
        public static bool SameWith(this List<string> list1, List<string> list2)
        {
            if (list1.Count != list2.Count)
            { return false; }
            var c1 = list1.Copy();
            var c2 = list1.Copy();
            c1.Sort();
            c2.Sort();
            for (int i = 0; i < c1.Count; i++)
            {
                if (c1[i] != c2[i])
                { return false; }
            }
            return true;
        }

        /// <summary>
        /// 复制一份列表
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        public static List<string> Copy(this List<string> list)
        {
            string[] arr = new string[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                arr[i] = list[i];
            }
            return arr.ToList();
        }


        public static void SetSelectedValue(this DropDownList ddl, string value)
        {
            var itemList = (from ListItem i in ddl.Items where i.Value == value select i);
            var listItems = itemList as ListItem[] ?? itemList.ToArray();
            if (listItems.Any())
            {
                ddl.SelectedIndex = ddl.Items.IndexOf(listItems.First());
            }
        }
        public static void SetSelectedText(this DropDownList ddl, string text)
        {
            var itemList = (from ListItem i in ddl.Items where i.Text == text select i);
            var listItems = itemList as ListItem[] ?? itemList.ToArray();
            if (listItems.Any())
            {
                ddl.SelectedIndex = ddl.Items.IndexOf(listItems.First());
            }
        }

         

        #region  Des加密解密

        /// <summary>
        ///    Des解密 
        /// </summary>
        /// <param name="decryptData"></param>
        /// <param name="decryptKey"></param>
        /// <returns></returns>
        public static string DecryptDes(this byte[] decryptData, string decryptKey)
        {
            var str = decryptKey;
            if (str.Length < 8)
            {
                str = String.Join("", from x in Utility.Range(8) select str);
            }
            str = str.Substring(0, 8);
            var str1 = String.Concat(str, str);
            var bytes = Encoding.UTF8.GetBytes(str);
            var numArray = Encoding.UTF8.GetBytes(str1);
            var dESCryptoServiceProvider = new DESCryptoServiceProvider
            {
                Mode = CipherMode.CBC,
                Padding = PaddingMode.PKCS7
            };
            var memoryStream = new MemoryStream();
            var cryptoStream = new CryptoStream(memoryStream, dESCryptoServiceProvider.CreateDecryptor(bytes, numArray),
                CryptoStreamMode.Write);
            cryptoStream.Write(decryptData, 0, decryptData.Length);
            cryptoStream.FlushFinalBlock();
            return Encoding.UTF8.GetString(memoryStream.ToArray());
        }

        /// <summary>
        /// 字符串Des解密
        /// </summary>
        /// <param name="encryptString"></param>
        /// <param name="encryptKey"></param>
        /// <returns></returns>
        public static byte[] EncryptDes(this string encryptString, string encryptKey)
        {
            var numArray = Encoding.UTF8.GetBytes(encryptString).EncryptDes(encryptKey);
            return numArray;
        }
/// <summary>
/// 字节Des解密
/// </summary>
/// <param name="encryptString"></param>
/// <param name="encryptKey"></param>
/// <returns></returns>
        public static byte[] EncryptDes( this byte[] encryptString, string encryptKey)
        {
            var str = encryptKey;
            if (str.Length < 8)
            {
                str = String.Join("", from x in Utility.Range(8) select str);
            }
            str = str.Substring(0, 8);
            var str1 = String.Concat(str, str);
            var bytes = Encoding.UTF8.GetBytes(str);
            var numArray = Encoding.UTF8.GetBytes(str1);
            var dEsCryptoServiceProvider = new DESCryptoServiceProvider
            {
                Mode = CipherMode.CBC,
                Padding = PaddingMode.PKCS7
            };
            var memoryStream = new MemoryStream();
            var cryptoStream = new CryptoStream(memoryStream, dEsCryptoServiceProvider.CreateEncryptor(bytes, numArray),
                CryptoStreamMode.Write);
            cryptoStream.Write(encryptString, 0, encryptString.Length);
            cryptoStream.FlushFinalBlock();
            return memoryStream.ToArray();
        }



        #endregion

        /// <summary>
        /// 通过JsonConvert克隆自己
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static T CloneThis<T>(this T o)
        {
          var str =  JsonConvert.SerializeObject(o); 
         return   JsonConvert.DeserializeObject<T>(str);
        }

        public static void Add(this RequestParams pParams, string name, string value)
        {
            pParams[name] = value;
        }
    }
}