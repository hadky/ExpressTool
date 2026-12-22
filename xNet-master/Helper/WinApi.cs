using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace xNet.Helper
{
    public static class WinApi
    {
        // 导入 Windows API 函数
        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool AllocConsole();

        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        /// <summary>
        /// 关掉指定窗口
        /// </summary>
        /// <param name="hDlg">窗口句柄</param>
        /// <param name="nResult">返回结果</param>
        /// <returns>是否成功</returns>
        [DllImport("user32.dll")]
        public static extern bool EndDialog(IntPtr hDlg, out IntPtr nResult);

        /// <summary>
        /// 半窗口置前
        /// </summary>
        /// <param name="hWnd">窗口句柄</param>
        /// <param name="fAltTab">是否使用 Alt+Tab</param>
        /// <returns>是否成功</returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        /// <summary>
        /// 获取当前窗口的句柄
        /// </summary>
        /// <returns>当前窗口的句柄</returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        public static extern IntPtr GetActiveWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hwnd);

        [DllImport("kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool FreeConsole();

        [DllImport("kernel32.dll", EntryPoint = "ReadProcessMemory")]
        public static extern bool ReadProcessMemoryb(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            IntPtr lpBuffer,
            int nSize,
            IntPtr lpNumberOfBytesRead
        );

        [DllImport("kernel32.dll")]
        public static extern bool ReadProcessMemory(
            IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int numBytesRead
        );

        [DllImport("kernel32.dll", EntryPoint = "OpenProcess")]
        public static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll")]
        public static extern void CloseHandle(IntPtr hObject);

        // 写内存
        [DllImport("kernel32.dll", EntryPoint = "WriteProcessMemory")]
        public static extern bool WriteProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            int[] lpBuffer,
            int nSize,
            IntPtr lpNumberOfBytesWritten
        );

        /// <summary>
        /// 获取 ADSL 拨号名称
        /// </summary>
        /// <returns>ADSL 拨号名称列表</returns>
        public static List<string> GetADSLNames()
        {
            var apiNames = new HashSet<string>(GetAdslNamesApi());
            var registryNames = new HashSet<string>(GetAdslNamesRegistry());
            return apiNames.Union(registryNames).ToList();
        }

        private static List<string> GetAdslNamesApi()
        {
            int i;
            var names = new List<string>();
            int num = 1;
            int size = Marshal.SizeOf(typeof(RasEntryName));
            RasEntryName[] rasEntryNames = new RasEntryName[num];
            rasEntryNames[0].dwSize = size;
            uint result = RasEnumEntries(null, null, rasEntryNames, ref size, out num);
            if (num > 1)
            {
                rasEntryNames = new RasEntryName[num];
                for (i = 0; i < rasEntryNames.Length; i++)
                {
                    rasEntryNames[i].dwSize = size;
                }
                result = RasEnumEntries(null, null, rasEntryNames, ref size, out num);
            }
            if (num > 0)
            {
                for (i = 0; i < rasEntryNames.Length; i++)
                {
                    names.Add(rasEntryNames[i].szEntryName);
                }
            }
            return names;
        }

        private static List<string> GetAdslNamesRegistry()
        {
            using (var registryKey = Registry.CurrentUser.OpenSubKey("RemoteAccess\\Profile"))
            {
                return registryKey?.GetSubKeyNames().ToList() ?? new List<string>();
            }
        }

        /// <summary>
        /// 获取宽带账号密码
        /// </summary>
        /// <param name="strEntryName">拨号名称</param>
        /// <param name="strPhoneNumber">返回的电话号码</param>
        /// <param name="strUserName">返回的用户名</param>
        /// <param name="strPassword">返回的密码</param>
        /// <param name="bRememberPassword">是否记住密码</param>
        /// <param name="strError">错误信息</param>
        /// <returns>是否成功</returns>
        public static bool GetEntryParams(string strEntryName, out string strPhoneNumber, out string strUserName,
            out string strPassword, out bool bRememberPassword, out string strError)
        {
            bool isPasswordSaved = false;
            var rasDialParams = new RASDIALPARAMS { dwSize = Marshal.SizeOf(typeof(RASDIALPARAMS)), szEntryName = strEntryName };
            int result = RasGetEntryDialParams(null, ref rasDialParams, ref isPasswordSaved);
            if (result == 0)
            {
                strPhoneNumber = rasDialParams.szPhoneNumber;
                strUserName = rasDialParams.szUserName;
                strPassword = isPasswordSaved ? rasDialParams.szPassword : null;
                bRememberPassword = isPasswordSaved;
                strError = null;
                return true;
            }
            else
            {
                strError = GetErrorString(result);
                strPhoneNumber = null;
                strUserName = null;
                strPassword = null;
                bRememberPassword = false;
                return false;
            }
        }

        private static string GetErrorString(int errorValue)
        {
            if (errorValue >= 600 && errorValue < 754)
            {
                const int bufferSize = 256;
                var errorMessage = new string(new char[bufferSize]);
                if (RasGetErrorString(errorValue, errorMessage, bufferSize) == 0)
                {
                    return errorMessage;
                }
            }
            return null;
        }

        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern void GetLocalTime(SystemTime st);

        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern IntPtr GetSystemMenu(IntPtr hWnd, IntPtr bRevert);

        /// <summary>
        /// 检查当前用户是否为系统管理员
        /// </summary>
        /// <returns>是否为管理员</returns>
        public static bool IsAdministrator()
        {
            return (new WindowsPrincipal(WindowsIdentity.GetCurrent())).IsInRole(WindowsBuiltInRole.Administrator);
        }

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasDial(int lpRasDialExtensions, string lpszPhonebook,
            ref RASDIALPARAMS lpRasDialParams, int dwNotifierType, IntPtr lpvNotifier, ref int lphRasConn);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasEnumConnections([In][Out] RASCONN[] lprasconn, ref int lpcb,
            ref int lpcConnections);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasEnumEntries(string reserved, string lpszPhonebook,
            [In][Out] RASENTRYNAME[] lprasentryname, ref int lpcb, ref int lpcEntries);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        public static extern uint RasEnumEntries(string reserved, string lpszPhonebook,
            [In][Out] RasEntryName[] lprasentryname, ref int lpcb, out int lpcEntries);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasGetEntryDialParams(string lpszPhonebook, ref RASDIALPARAMS lprasdialparams,
            ref bool lpfPassword);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasGetErrorString(int uErrorValue, string lpszErrorString, int cBufSize);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern uint RasGetProjectionInfo(int hrasconn, RASPROJECTION rasprojection,
            [In][Out] RASPPPIP lpprojection, ref uint lpcb);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasHangUp(int hrasconn);

        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern IntPtr RemoveMenu(IntPtr hMenu, uint uPosition, uint uFlags);

        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool SetConsoleTitle(string strMessage);

        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool SetLocalTime(ref SystemTime st);

        // 结构体和枚举定义
        private struct RASCONN
        {
            internal int dwSize;
            internal int hrasconn;
            internal string szDeviceName;
            internal string szDeviceType;
            internal string szEntryName;
        }

        private enum RASCONNSTATE
        {
            RASCS_OpenPort = 0,
            RASCS_PortOpened = 1,
            RASCS_ConnectDevice = 2,
            RASCS_DeviceConnected = 3,
            RASCS_AllDevicesConnected = 4,
            RASCS_Authenticate = 5,
            RASCS_AuthNotify = 6,
            RASCS_AuthRetry = 7,
            RASCS_AuthCallback = 8,
            RASCS_AuthChangePassword = 9,
            RASCS_AuthProject = 10,
            RASCS_AuthLinkSpeed = 11,
            RASCS_AuthAck = 12,
            RASCS_ReAuthenticate = 13,
            RASCS_Authenticated = 14,
            RASCS_PrepareForCallback = 15,
            RASCS_WaitForModemReset = 16,
            RASCS_WaitForCallback = 17,
            RASCS_Projected = 18,
            RASCS_SubEntryConnected = 19,
            RASCS_SubEntryDisconnected = 20,
            RASCS_Interactive = 4096,
            RASCS_RetryAuthentication = 4097,
            RASCS_CallbackSetByCaller = 4098,
            RASCS_PasswordExpired = 4099,
            RASCS_Connected = 8192,
            RASCS_Disconnected = 8193
        }

        private struct RASDIALPARAMS
        {
            internal int dwSize;
            internal string szCallbackNumber;
            internal string szDomain;
            internal string szEntryName;
            internal string szPassword;
            internal string szPhoneNumber;
            internal string szUserName;
        }

        private struct RASENTRYNAME
        {
            internal int dwSize;
            internal string szEntryName;
        }

        public class RASPPPIP
        {
            public readonly int dwSize;
            public uint dwError;
            public string szIpAddress;
            public string szServerIpAddress;
        }

        private enum RASPROJECTION
        {
            RASP_PppIp = 32801,
            RASP_PppIpx = 32811,
            RASP_PppNbf = 32831,
            RASP_PppCcp = 33021,
            RASP_PppLcp = 49185,
            RASP_Amb = 65536,
            RASP_Slip = 131072
        }

        private delegate void RasDialEvent(uint unMsg, RASCONNSTATE rasconnstate, int dwError);

        public struct RasEntryName
        {
            public int dwSize;
            public string szEntryName;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SystemTime
        {
            public ushort vYear;
            public ushort vMonth;
            public ushort vDayOfWeek;
            public ushort vDay;
            public ushort vHour;
            public ushort vMinute;
            public ushort vSecond;
            public ushort vMilliseconds;
        }

        /// <summary>
        /// 设置本地时间
        /// </summary>
        /// <param name="dt">要设置的日期时间</param>
        /// <returns>是否成功</returns>
        public static bool SetLocalTime(DateTime dt)
        {
            SystemTime st = new SystemTime
            {
                vYear = (ushort)dt.Year,
                vMonth = (ushort)dt.Month,
                vDay = (ushort)dt.Day,
                vHour = (ushort)dt.Hour,
                vMinute = (ushort)dt.Minute,
                vSecond = (ushort)dt.Second
            };
            return SetLocalTime(ref st);
        }

        public class Win32
        {
            /// <summary>
            /// 已物理分配
            /// </summary>
            public const int MEM_COMMIT = 0x1000;

            public const int MEM_PRIVATE = 0x20000;

            /// <summary>
            /// 可读写内存
            /// </summary>
            public const int PAGE_READWRITE = 0x04;

            [DllImport("kernel32.dll")]
            public static extern int VirtualQueryEx(
                IntPtr hProcess, IntPtr lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, int dwLength
            );

            [DllImport("kernel32.dll")]
            public static extern bool ReadProcessMemory(
                IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int numBytesRead
            );

            [DllImport("kernel32.dll")]
            public static extern bool WriteProcessMemory(
                IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int numBytesWrite
            );

            public struct MEMORY_BASIC_INFORMATION
            {
                public int AllocationBase;
                public int AllocationProtect;
                public int BaseAddress;
                public int Protect;
                public int RegionSize;
                public int State;
                public int lType;
            }
        }
    }
}
