using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace xNet.Gsm
{
    /// <summary>
    /// 短信猫的SIM卡结构
    /// </summary>
    public class SimCard
    {
        public SimCard(String portName, String ccid, String cimi)
        {
            this.PortName = portName;
            this.CCID = ccid;
            this.CIMI = cimi; 
        }
        /// <summary>
        /// 串口号
        /// </summary>
        public String PortName { get; set; }
        /// <summary>
        /// CCID
        /// </summary>
        public String CCID { get; set; }
        /// <summary>
        /// CIMI
        /// </summary>
        public String CIMI { get; set; }

        /// <summary>
        /// 手机号码
        /// </summary>
        public String Phone { get; set; }

    }
}
