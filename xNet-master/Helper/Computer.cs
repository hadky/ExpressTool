using System;
using System.Management;
using System.Net;

namespace xNet.Helper
{
    public class Computer
    {
        // 单例实例
        private static Computer _instance;

        // 计算机属性
        public string ComputerName;          // 计算机名称
        public string CpuId;                 // CPU ID
        public string DiskId;                // 硬盘 ID
        public string IpAddress;              // IP 地址
        public string LoginUserName;         // 登录用户名
        public string MacAddress;             // MAC 地址
        public string MotboardModel;         // 主板型号
        public string SystemType;             // 系统类型
        public string TotalPhysicalMemory;    // 总物理内存（单位：M）

        // 构造函数，初始化计算机信息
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

        // 单例模式获取实例
        public static Computer Instance()
        {
            if (_instance == null)
                _instance = new Computer();
            return _instance;
        }

        // 获取CPU ID
        public string GetCpuId()
        {
            try
            {
                var cpuInfo = ""; // CPU序列号
                var mc = new ManagementClass("Win32_Processor");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    cpuInfo = mo.Properties["ProcessorId"].Value.ToString();
                }
                return cpuInfo;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        // 获取MAC地址
        public string GetMacAddress()
        {
            try
            {
                var mac = ""; // 网卡硬件地址
                var mc = new ManagementClass("Win32_NetworkAdapterConfiguration");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    if ((bool)mo["IPEnabled"]) // 检查IP是否启用
                    {
                        mac = mo["MacAddress"].ToString();
                        break;
                    }
                }
                return mac;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        // 获取主板型号
        public string GetMotboardModel()
        {
            try
            {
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
                return "unknown"; // 出现异常时返回未知
            }
        }

        // 获取IP地址
        public string GetIpAddress()
        {
            try
            {
                var ipAddress = ""; // IP地址
                var mc = new ManagementClass("Win32_NetworkAdapterConfiguration");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    if ((bool)mo["IPEnabled"]) // 检查IP是否启用
                    {
                        Array ar = (Array)mo.Properties["IpAddress"].Value; // 获取IP地址数组
                        ipAddress = ar.GetValue(0).ToString(); // 取第一个IP地址
                        break;
                    }
                }
                return ipAddress;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        // 获取硬盘ID
        public string GetHddid()
        {
            try
            {
                var hddId = ""; // 硬盘ID
                var mc = new ManagementClass("Win32_DiskDrive");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    hddId = (string)mo.Properties["SerialNumber"].Value; // 获取序列号
                }
                return hddId;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        /// <summary>
        /// 获取硬盘唯一序列号（不是卷标号），可能需要以管理员身份运行程序
        /// </summary>
        /// <returns>硬盘ID</returns>
        public string GetDiskId()
        {
            try
            {
                var wmiSearcher = new ManagementObjectSearcher
                {
                    Query = new SelectQuery("Win32_DiskDrive", "", new[] { "PNPDeviceID", "signature" })
                };
                var myCollection = wmiSearcher.Get();
                var enumerator = myCollection.GetEnumerator();
                enumerator.MoveNext();
                var mo = enumerator.Current;
                var id = mo.Properties["signature"].Value.ToString().Trim(); // 获取硬盘签名
                return id;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        /// <summary>
        /// 获取操作系统的登录用户名
        /// </summary>
        /// <returns>用户名</returns>
        public string GetUserName()
        {
            try
            {
                var userName = ""; // 登录用户名
                var mc = new ManagementClass("Win32_ComputerSystem");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    userName = mo["UserName"].ToString(); // 获取用户名
                }
                return userName;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        /// <summary>
        /// 获取PC类型
        /// </summary>
        /// <returns>系统类型</returns>
        public string GetSystemType()
        {
            try
            {
                var systemType = ""; // 系统类型
                var mc = new ManagementClass("Win32_ComputerSystem");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    systemType = mo["SystemType"].ToString(); // 获取系统类型
                }
                return systemType;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        /// <summary>
        /// 获取物理内存
        /// </summary>
        /// <returns>总物理内存</returns>
        public string GetTotalPhysicalMemory()
        {
            try
            {
                var totalMemory = ""; // 总物理内存
                var mc = new ManagementClass("Win32_ComputerSystem");
                var moc = mc.GetInstances();
                foreach (ManagementObject mo in moc)
                {
                    totalMemory = mo["TotalPhysicalMemory"].ToString(); // 获取总内存
                }
                return totalMemory;
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }

        /// <summary>
        /// 获取计算机名称
        /// </summary>
        /// <returns>计算机名称</returns>
        public string GetComputerName()
        {
            try
            {
                return Dns.GetHostName(); // 获取计算机名称
            }
            catch
            {
                return "unknown"; // 出现异常时返回未知
            }
        }
    }
}
