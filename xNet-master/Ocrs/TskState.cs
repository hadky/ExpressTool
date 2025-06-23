using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Ocrs
{
    /// <summary>
    ///     验证码识别返回类
    /// </summary>
    public class TskState
    {
        /// <summary>
        ///     返回的验证码
        /// </summary>
        public string Code;

        /// <summary>
        ///     验证码字节
        /// </summary>
        public byte[] Data;

        /// <summary>
        ///     验证码Hash
        /// </summary>
        public string Hash;

        /// <summary>
        ///     是否通过检测
        /// </summary>
        public bool IsOk;

        /// <summary>
        ///     打码时间
        /// </summary>
        public long Milisec;

        /// <summary>
        ///     打码平台名称
        /// </summary>
        public string Name;

        /// <summary>
        ///     打码接口实体
        /// </summary>
        public IOcr Ocr;

        /// <summary>
        ///     构造
        /// </summary>
        public TskState()
        { 
            Id = "0";
            Hash = "";
            Code = "未初始化";
            Data = new byte[1];
            IsOk = false;
            Milisec = 0;
            Name = "未初始化"; 
        }

        /// <summary>
        ///     构造
        /// </summary>
        /// <param name="code"></param>
        /// <param name="bytes"></param>
        /// <param name="ocrName"></param>
        /// <param name="ms"></param>
        public TskState(string code, byte[] bytes, string ocrName, long ms = 0)
        {
            
            Id = "0";
            Hash = bytes.GetMd5();
            Data = bytes;
            Code = code;
            IsOk = true;
            Milisec = ms;
            Name = ocrName; 
        }

        public string Id { get; set; } 

        /// <summary>
        ///     报错
        /// </summary>
        public void ReportErr()
        {
            if (Ocr != null)
            {
                Logger.Default.Debug("返还积分:{0}", new object[] { Name });
                Ocr.ReportError(Id);
            }
        } 
        /// <summary>
        ///     重写ToString
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return  $"平台:{ Name},耗时:{(int)Milisec}ms,结果:{Code }"; 
        }
    }
}
