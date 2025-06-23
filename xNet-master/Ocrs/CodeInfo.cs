using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Ocrs
{
    /// <summary>
    /// 验证码识别返回信息
    /// </summary>
    public class CodeInfo
    {
        /// <summary>
        /// 识别码文字
        /// </summary>
        public string Code
        {
            get;
            private set;
        }
        /// <summary>
        /// 打码Id
        /// </summary>
        public string Id
        {
            get;
            private set;
        }
        /// <summary>
        /// 验证码Md5
        /// </summary>
        public string Md5
        {
            get;
            private set;
        }
        /// <summary>
        ///验证码识别返回信息
        /// </summary>
        /// <param name="code">识别码文字</param>
        /// <param name="md5">打码Id</param>
        /// <param name="id">验证码Md5</param>
        public CodeInfo(string code, string md5, string id)
        {
            this.Code = code;
            this.Md5 = md5;
            this.Id = id;
        }
    }
}
