using System;
using System.Management;
using System.Net;

namespace xNet.Helper
{
    public class Computer
    {
        private static Computer _instance;
        public string ComputerName;
        public string CpuId;
        public string DiskId;
        public string IpAddress;
        public string LoginUserName;
        public string MacAddress;
        public string MotboardModel;
        public string SystemType;
        public string TotalPhysicalMemory; //单位：M 

        public Computer()
        {
            CpuId = GetCpuId();
            MacAddress = GetMacAddress();
            DiskId = GetDiskId();
            IpAddress = GetIpAddress();
            LoginUserName = GetUserName();
            MotboardModel = GetMotboardModel();
            SystemType = GetSystemType();
            TotalPhysicalMemory = GetTotalPhysicalMemory();
            ComputerName = GetComputerName();
        }

        public static Computer Instance()
        {
            if (_instance == null)
                _instance = new Computer();
            return _instance;
        }

        public string GetCpuId()
        {
            try
            {
                //获取CPU序列号代码 
                var cpuInfo = ""; //cpu序列号 
                var mc = new ManagementClass("Win32_Processor");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    cpuInfo = mo.Properties["ProcessorId"].Value.ToString();
                }
                moc = null;
                mc = null;
                return cpuInfo;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        public string GetMacAddress()
        {
            try
            {
                //获取网卡硬件地址 
                var mac = "";
                var mc = new ManagementClass("Win32_NetworkAdapterConfiguration");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    if ((bool) mo["IPEnabled"])
                    {
                        mac = mo["MacAddress"].ToString();
                        break;
                    }
                }
                moc = null;
                mc = null;
                return mac;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        public string GetMotboardModel()
        {
            try
            {
                ///改成取主板信息
                var mc = new ManagementClass("WIN32_BaseBoard");
                var moc = mc.GetInstances();
                var serialNumber = "";
                foreach (ManagementObject mo in moc)
                {
                    serialNumber = mo["Product"].ToString();
                    break;
                }
                return serialNumber;
            }
            catch
            {
                return "unknow";
            }
        }

        public string GetIpAddress()
        {
            try
            {
                //获取IP地址 
                var st = "";
                var mc = new ManagementClass("Win32_NetworkAdapterConfiguration");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    if ((bool) mo["IPEnabled"])
                    {
                        //st=mo["IpAddress"].ToString(); 
                        Array ar;
                        ar = (Array) mo.Properties["IpAddress"].Value;
                        st = ar.GetValue(0).ToString();
                        break;
                    }
                }
                moc = null;
                mc = null;
                return st;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        public string GetHddid()
        {
            try
            {
                //获取硬盘ID 
                var HDid = "";
                var mc = new ManagementClass("Win32_DiskDrive");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    HDid = (string) mo.Properties["SerialNumber"].Value;
                }
                moc = null;
                mc = null;
                return HDid;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        /// <summary>
        ///     获取硬盘唯一序列号（不是卷标号），可能需要以管理员身份运行程序
        /// </summary>
        /// <returns></returns>
        public string GetDiskId()
        {
            try
            {
                var wmiSearcher = new ManagementObjectSearcher
                {
                    Query = new SelectQuery(
                        "Win32_DiskDrive",
                        "",
                        new[] {"PNPDeviceID", "signature"}
                        )
                };
                /*  PNPDeviceID   的数据是由四部分组成的：   
      1、接口，通常有   IDE，ATA，SCSI；   
      2、型号   
      3、（可能）驱动版本号   
      4、（可能）硬盘的出厂序列号
      signature 需要程序以管理员身份运行（经过测试，2003系统上非管理员身份也可以运行，查相关资料说，可能在2000系统上获取的值为空）
                 */
                var myCollection = wmiSearcher.Get();
                var em =
                    myCollection.GetEnumerator();
                em.MoveNext();
                var mo = em.Current;
                //string id = mo.Properties["PNPDeviceID"].Value.ToString().Trim();
                var id = mo.Properties["signature"].Value.ToString().Trim();
                return id;
            }
            catch
            {
                return "unknow";
            }
        }

        /// <summary>
        ///     操作系统的登录用户名
        /// </summary>
        /// <returns></returns>
        public string GetUserName()
        {
            try
            {
                var st = "";
                var mc = new ManagementClass("Win32_ComputerSystem");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    st = mo["UserName"].ToString();
                }
                moc = null;
                mc = null;
                return st;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        /// <summary>
        ///     PC类型
        /// </summary>
        /// <returns></returns>
        public string GetSystemType()
        {
            try
            {
                var st = "";
                var mc = new ManagementClass("Win32_ComputerSystem");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    st = mo["SystemType"].ToString();
                }
                moc = null;
                mc = null;
                return st;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        /// <summary>
        ///     物理内存
        /// </summary>
        /// <returns></returns>
        public string GetTotalPhysicalMemory()
        {
            try
            {
                var st = "";
                var mc = new ManagementClass("Win32_ComputerSystem");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    st = mo["TotalPhysicalMemory"].ToString();
                }
                moc = null;
                mc = null;
                return st;
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }

        /// <summary>
        /// </summary>
        /// <returns></returns>
        public string GetComputerName()
        {
            try
            {
                return Dns.GetHostName();
            }
            catch
            {
                return "unknow";
            }
            finally
            {
            }
        }
    }
}