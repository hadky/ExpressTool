using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Ocrs
{
    /// <summary>
    /// 验证码接口
    /// </summary>
    public interface IOcr
    {
        /// <summary>
        /// 识别验证码
        /// </summary>
        /// <param name="imageBytes"></param>
        /// <param name="id"></param>
        /// <returns></returns>
		string DoOcr(byte[] imageBytes, out string id); 
        /// <summary>
        /// 报告错码
        /// </summary>
        /// <param name="id"></param>
		void ReportError(string id); 
        /// <summary>
        /// 是否已经初始成功
        /// </summary>
         bool Initialized { get;  }
     
    }
}
