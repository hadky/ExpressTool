using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Ocrs.OcrProviders
{
    public class UuCloud : OcrProviderBase
    {
        public UuCloud(string username, string userpass, string codeType = "8001")
        {
            UserName = username;
            UserPass = userpass;
            CodeType = codeType;
            SoftId = "93438";
            uu_setSoftInfo(SoftId.ToInt32(), "0c351a7d1f9644a79262e256639138e4");
            ErrDef = new Dictionary<string, string>
            {
                {"-1001", "网络连接失败"},
                {"-1002", "网络传输超时"},
                {"-1003", "文件读取失败"},
                {"-1004", "图像内存流无效"},
                {"-1005", "服务器返回内容错误"},
                {"-1006", "服务器状态错误"},
                {"-1007", "内存分配失败"},
                {"-1008", "没有取到验证码结果"},
                {"-1009", "此时不允许进行该操作（用户没有登录会出现这个错误）"},
                {"-1010", "图片过大"},
                {"-1011", "图片转换为JPG失败"},
                {"-1012", "获取服务器配置信息失败"},
                {"-1013", "传入的字符串缓冲区不足"},
                {"-1014", "URL下载失败！"},
                {"-1015", "连续重复的图片次数达到设定值"},
                {"-1016", "找不到窗口标题"},
                {"-1017", "找不到窗口句柄"},
                {"-1020", "切换账户登录超过20次"},
                {"-1021", "1分钟之内查分超过10次"},
                {"-1022", "查分时未登录"},
                {"-1023", "文件上传成功"},
                {"-1024", "上传时codeType为0"},
                {"-1025", "DLL出现异常(通过配置文件设置dll异常时可生成dump文件)"},
                {"-1026", "软件未初始化"},
                {"-11001", "参数错误"},
                {"-11002", "用户名或密码错误"},
                {"-11003", "帐户被锁定"},
                {"-11004", "用户绑定的了软件"},
                {"-11005", "用户绑定了IP"},
                {"-11006", "帐户登录过于频繁"},
                {"-11007", "当前IP被禁止登录（例如连接登录超过5个帐户）"},
                {"-11008", "该IP被限制登录"},
                {"-11009", "余额不足"},
                {"-1101", "无效的异步操作句柄（异步调用函数专有）"},
                {"-11010", "帐户异常"},
                {"-11011", "此帐户需要修改密码后才可以登录"},
                {"-11012", "此帐户需要添加密保后才可以登录"},
                {"-11013", "参数不全"},
                {"-11014", "服务器无法使用TEAKEY解密"},
                {"-11015", "软件已被用户屏蔽"},
                {"-1102", "异步操作尚未完成（异步调用函数专有）"},
                {"-12001", "参数错误或者不完整"},
                {"-12002", "服务器无法使用TEAKEY解密"},
                {"-12003", "用户身份验证错误"},
                {"-12004", "用户不存在"},
                {"-12005", "用户SESSIONkEY校验失败"},
                {"-12006", "用户基本信息错误"},
                {"-12007", "用户帐号被锁定"},
                {"-12008", "用户绑定了IP"},
                {"-12009", "用户绑定的了软件"},
                {"-12010", "用户余额不足"},
                {"-12011", "图片不存在"},
                {"-12012", "图片小于100字节"},
                {"-12013", "图片大于4M（1M=1024K）"},
                {"-12014", "不支持的图片类型"},
                {"-12015", "不是有效的图片"},
                {"-12016", "图片上传入库失败"},
                {"-12017", "服务器图片保存失败"},
                {"-12018", "验证码类型（codeType）不存在"},
                {"-12019", "验证码类型（codeType）错误"},
                {"-12020", "IP被锁定"},
                {"-12021", "当前IP禁止登录"},
                {"-12022", "软件不存在"},
                {"-12023", "软件KEY校验错误"},
                {"-12024", "软件ID被禁用"},
                {"-12025", "软件ID还在审核中"},
                {"-12026", "软件信息错误"},
                {"-12027", "TEAKEY解密后内容不符"},
                {"-12028", "软件已被用户屏蔽"},
                {"-13001", "参数错误或者不全"},
                {"-13002", "软件ID错误"},
                {"-13003", "KEY校验错误"},
                {"-13004", "GUID校验错误"},
                {"-13005", "图片已超时"},
                {"-13006", "暂时没有结果"},
                {"-13007", "此时验证码其实已超时"},
                {"-13008", "验证码不存在"},
                {"-14001", "参数错误或者不全"},
                {"-14002", "软件ID错误"},
                {"-14003", "软件KEY错误"},
                {"-14004", "注册频繁"},
                {"-14005", "IP被限制"},
                {"-14006", "不允许注册"},
                {"-14007", "服务器繁忙"},
                {"-14008", "密码过于简单"},
                {"-14009", "用户名已存在密码过于简单"},
                {"-14010", "用户名无效"},
                {"-16001", "参数不全"},
                {"-16002", "用户未登录或者登录信息错误"},
                {"-16003", "用户名密码错误"},
                {"-16004", "用户帐户被锁定"},
                {"-16005", "当前IP被禁用"},
                {"-16006", "用户绑定了IP"},
                {"-16007", "用户绑定了软件"},
                {"-16008", "软件KEY错误或者软件KEY校验错误"},
                {"-16009", "1分钟之内查分超过10次"},
                {"-16010", "其它"},
                {"-16011", "服务器无法使用TEAKEY解密"},
                {"-16012", "INFO中参数不全"},
                {"-16013", "软件已被用户屏蔽"},
                {"-17009", "报错过于频繁"},
                {"-17011", "软件报错功能被关闭"},
                {"-19001", "UserAgent内容错误"},
                {"-19002", "API版本号错误"},
                {"-19003", "TTL错误"},
                {"-19004", "API文件MD5校验失败"},
                {"-19005", "API文件版本不存在"},
                {"-19006", "API文件版本被篡改"},
                {"-19007", "API文件版本已过期"},
                {"-19008", "此API版本已被禁用"},
                {"-19011", "软件SID参数无效"},
                {"-19012", "软件ID不存在"},
                {"-19013", "软件未启用"},
                {"-19014", "软件被禁用"},
                {"-19015", "软件状态不正常"},
                {"-19020", "服务器无法使用TEAKEY解密"},
                {"-2", "SID<=0"},
                {"-3", "软件ID不存在或者被禁用"},
                {"-4", "服务器无法使用TEAKEY解密"},
                {"-5", "Info解密不合法"},
                {"-6", "API文件的Md5值为空或者无效"},
                {"-7", "随机参数值为空"},
                {"-8", "API文件的MD5值校验失败"},
                {"-9", "此DLL已过期"},
                {"-1", "参数错误"}
            };
            var rint = uu_login(UserName, UserPass);
            ThrowIfError(rint);
            var result = uu_getScore(UserName, UserPass);
            // QueryBalance(ref result);
            Logger.Default.Info($"UU云登录成功>>余额{result}");
            Initialized = result > 10;
        }

        public override string DoOcr(byte[] imageBytes, out string id)
        {
            var stringBuilder = new StringBuilder(500);
            // var getImageFormat = imageBytes.ToImage().GetImageExtension();
            var num =
                uu_recognizeByCodeTypeAndBytes(imageBytes, imageBytes.Length, CodeType.ToInt32(), stringBuilder)
                    .ToString();
            ThrowIfError(num.ToInt32());
            id = num;
            var str1 = stringBuilder.ToString();
            char[] chrArray = {'\u005F'};
            str1 = str1.Split(chrArray).Last();
            return str1;
        }


        public override void ReportError(string id)
        {
            if (id.ToInt32() != 0)
            {
                uu_reportError(id.ToInt32());
            }
        }

        #region 错误代码

        #endregion

        #region Apis

        [DllImport("UUWiseHelper.dll")]
        public static extern void uu_CheckApiSign(int softId, string softKey, string guid, string fileMd5,
            string fileCrc, StringBuilder checkResult);

        /// <summary>
        ///     设置软件信息
        /// </summary>
        /// <param name="softId">软件id</param>
        /// <param name="softKey">软件的key</param>
        [DllImport("UUWiseHelper.dll")]
        public static extern void uu_setSoftInfo(int softId, string softKey);

        /// <summary>
        ///     登陆系统
        /// </summary>
        /// <param name="u">用户名</param>
        /// <param name="p">密码</param>
        /// <returns>
        ///     大于0  正常登陆
        ///     -1001 系统异常
        ///     -1002 无法连接远程
        ///     -1003 服务器配置错误
        ///     -1 参数错误，用户名为空或密码为空
        ///     -2 用户不存在
        ///     -3 密码错误
        ///     -4 账户被锁定
        ///     -5 非法登录
        ///     -6 用户点数不足，请及时充值
        ///     -8 系统维护中
        ///     -9 其他
        /// </returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_login(string u, string p);

        /// <summary>
        ///     注册用户 大于0表示成功
        /// </summary>
        /// <param name="u"></param>
        /// <param name="p"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_reguser(string u, string p, int softid, string softkey);

        /// <summary>
        ///     报告错误 大于等于0表示成功
        ///     -1 参数错误或者不全
        /// </summary>
        /// <param name="codeid"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_reportError(int codeid);

        /// <summary>
        ///     获取用户余额
        ///     返回整形
        ///     - 1 表示用户名或者密码为空
        ///     -3 表示用户名密码错误
        ///     -4 表示账户被锁定
        ///     -6 表示余额不足
        ///     -1001 系统异常
        ///     -1002 无法连接远程
        /// </summary>
        /// <param name="codeid"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_getScore(string username, string password);

        /// <summary>
        ///     充值卡充值 大于0表示卡充值金额
        ///     -1 参数错误或者不全
        ///     -2 软件id错误
        ///     -3 SKEY无效
        ///     -4 充值卡错误
        ///     -5 PKEY错误
        ///     -6 用户不存在
        ///     -7 软件代码为空，软件未注册
        ///     -8 系统繁忙
        ///     -9 服务器错误
        ///     -101 充值卡号不存在
        ///     -102 充值卡无效或者已使用
        /// </summary>
        /// <param name="username">用户名</param>
        /// <param name="card">卡号</param>
        /// <param name="softId">软件id</param>
        /// <param name="softKey">软件通信key（开发者后台自行定义的）</param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_pay(string username, string card, int softId, string softKey);

        /// <summary>
        ///     根据文件路径和验证码类型传识别验证码 同时返回验证码的id
        /// </summary>
        /// <param name="path"></param>
        /// <param name="codeType"></param>
        /// <param name="codeid"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_recognizeByCodeTypeAndPath(string path, int codeType, StringBuilder result);


        /// <summary>
        /// </summary>
        /// <param name="picContent"></param>
        /// <param name="codeLength"></param>
        /// <param name="codeType"></param>
        /// <param name="codeId"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_recognizeByCodeTypeAndBytes(byte[] picContent, int codeLength, int codeType,
            StringBuilder result);

        /// <summary>
        /// </summary>
        /// <param name="picContent"></param>
        /// <param name="codeLength"></param>
        /// <param name="codeType"></param>
        /// <param name="codeId"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_recognizeByCodeTypeAndUrl(string url, string inCookie, int codeType,
            string cookieResult, StringBuilder result);


        /// <summary>
        /// </summary>
        /// <param name="picContent"></param>
        /// <param name="codeLength"></param>
        /// <param name="codeType"></param>
        /// <param name="codeId"></param>
        /// <returns></returns>
        [DllImport("UUWiseHelper.dll")]
        public static extern int uu_SysCallOneParam(int repeatTime, int maxRepeat);

        #endregion
    }
}