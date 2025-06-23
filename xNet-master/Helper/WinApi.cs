using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace xNet.Helper
{
    public static class WinApi
    {
        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool AllocConsole();

        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        /// <summary>
        /// 关掉指定窗口
        /// </summary>
        /// <param name="hDlg"></param>
        /// <param name="nResult"></param>
        /// <returns></returns>
        [DllImport("user32.dll")]

        public static extern bool EndDialog(IntPtr hDlg, out IntPtr nResult);

        /// <summary>
        /// 半窗口置前
        /// </summary>
        /// <param name="hWnd"></param>
        /// <param name="fAltTab"></param>
        /// <returns></returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        /// <summary>
        /// 获取当前窗口IntPtr
        /// </summary>
        /// <returns></returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        public static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hwnd);

        [DllImport("kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool FreeConsole();


        [DllImport("kernel32.dll", EntryPoint = "ReadProcessMemory")]
        public static extern bool ReadProcessMemoryb
            (
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            IntPtr lpBuffer,
            int nSize,
            IntPtr lpNumberOfBytesRead
            );

        [DllImport("kernel32.dll")]
        public static extern bool ReadProcessMemory(
            IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int numBytesRead);

        //[DllImport("FindQQDll.dll", EntryPoint = "GetLoginQQ", CharSet = CharSet.Unicode)]
        //private static extern IntPtr ApigetLoginqq();


        [DllImport("kernel32.dll", EntryPoint = "OpenProcess")]
        public static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);


        [DllImport("kernel32.dll")]
        public static extern void CloseHandle(IntPtr hObject);

        //写内存 
        [DllImport("kernel32.dll", EntryPoint = "WriteProcessMemory")]
        public static extern bool WriteProcessMemory
            (
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            int[] lpBuffer,
            int nSize,
            IntPtr lpNumberOfBytesWritten
            );


        /// <summary>
        ///     获取Adsl拨号名称
        /// </summary>
        /// <returns></returns>
        public static List<string> GetADSLNames()
        {
            var strs = new HashSet<string>(GetAdslNamesApi());
            var strs1 = new HashSet<string>(GetAdslNamesRegistry());
            return strs.Union(strs1).ToList<string>();
        }

        private static List<string> GetAdslNamesApi()
        {
            int i;
            var strs = new List<string>();
            int num = 1;
            int num1 = 0;
            int num2 = 0;
            RasEntryName[] rasEntryNameArray = null;
            num1 = Marshal.SizeOf(typeof(RasEntryName));
            num2 = num * num1;
            rasEntryNameArray = new RasEntryName[num];
            rasEntryNameArray[0].dwSize = num1;
            uint num3 = RasEnumEntries(null, null, rasEntryNameArray, ref num2, out num);
            if (num > 1)
            {
                rasEntryNameArray = new RasEntryName[num];
                for (i = 0; i < rasEntryNameArray.Length; i++)
                {
                    rasEntryNameArray[i].dwSize = num1;
                }
                num3 = RasEnumEntries(null, null, rasEntryNameArray, ref num2, out num);
            }
            if (num > 0)
            {
                for (i = 0; i < rasEntryNameArray.Length; i++)
                {
                    strs.Add(rasEntryNameArray[i].szEntryName);
                }
            }
            return strs;
        }

        private static List<string> GetAdslNamesRegistry()
        {
            List<string> strs;
            RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("RemoteAccess\\Profile");
            strs = (registryKey != null ? registryKey.GetSubKeyNames().ToList() : new List<string>());
            return strs;
        }

        /// <summary>
        ///     获取宽带账号密码类
        /// </summary>
        /// <param name="strEntryName"></param>
        /// <param name="strPhoneNumber"></param>
        /// <param name="strUserName"></param>
        /// <param name="strPassword"></param>
        /// <param name="bRememberPassword"></param>
        /// <param name="strError"></param>
        /// <returns></returns>
        public static bool GetEntryParams(string strEntryName, out string strPhoneNumber, out string strUserName,
            out string strPassword, out bool bRememberPassword, out string strError)
        {
            bool flag;
            bool flag1 = false;
            var rASDIALPARAM = new RASDIALPARAMS();
            rASDIALPARAM.dwSize = Marshal.SizeOf(rASDIALPARAM);
            rASDIALPARAM.szEntryName = strEntryName;
            int num = RasGetEntryDialParams(null, ref rASDIALPARAM, ref flag1);
            if (num == 0)
            {
                strPhoneNumber = rASDIALPARAM.szPhoneNumber;
                strUserName = rASDIALPARAM.szUserName;
                if (!flag1)
                {
                    strPassword = null;
                }
                else
                {
                    strPassword = rASDIALPARAM.szPassword;
                }
                bRememberPassword = flag1;
                strError = null;
                flag = true;
            }
            else
            {
                strError = GetErrorString(num);
                strPhoneNumber = null;
                strUserName = null;
                strPassword = null;
                bRememberPassword = false;
                strError = null;
                flag = false;
            }
            return flag;
        }

        private static string GetErrorString(int nErrorValue)
        {
            string str;
            if ((nErrorValue >= 600 && nErrorValue < 754))
            {
                int num = 256;
                var str1 = new string(new char[num]);
                if (RasGetErrorString(nErrorValue, str1, num) != 0)
                {
                    str1 = null;
                }
                if (!String.IsNullOrEmpty(str1))
                {
                    str = str1;
                    return str;
                }
            }
            str = null;
            return str;
        }

        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern void GetLocalTime(SystemTime st);

        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern IntPtr GetSystemMenu(IntPtr hWnd, IntPtr bRevert);

        /// <summary>
        /// 当前使用用户是否系统超级管理员
        /// </summary>
        /// <returns></returns>
        public static bool IsAdministrator()
        {
            return (new WindowsPrincipal(WindowsIdentity.GetCurrent())).IsInRole(WindowsBuiltInRole.Administrator);
        }

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasDial(int lpRasDialExtensions, string lpszPhonebook,
            ref RASDIALPARAMS lpRasDialParams, int dwNotifierType, IntPtr lpvNotifier, ref int lphRasConn);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasEnumConnections([In] [Out] RASCONN[] lprasconn, ref int lpcb,
            ref int lpcConnections);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasEnumEntries(string reserved, string lpszPhonebook,
            [In] [Out] RASENTRYNAME[] lprasentryname, ref int lpcb, ref int lpcEntries);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        public static extern uint RasEnumEntries(string reserved, string lpszPhonebook,
            [In] [Out] RasEntryName[] lprasentryname, ref int lpcb, out int lpcEntries);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasGetEntryDialParams(string lpszPhonebook, ref RASDIALPARAMS lprasdialparams,
            ref bool lpfPassword);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasGetErrorString(int uErrorValue, string lpszErrorString, int cBufSize);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern uint RasGetProjectionInfo(int hrasconn, RASPROJECTION rasprojection,
            [In] [Out] RASPPPIP lpprojection, ref uint lpcb);

        [DllImport("rasapi32.dll", CharSet = CharSet.Auto, ExactSpelling = false)]
        private static extern int RasHangUp(int hrasconn);

        [DllImport("user32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern IntPtr RemoveMenu(IntPtr hMenu, uint uPosition, uint uFlags);

        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool SetConsoleTitle(string strMessage);

        [DllImport("Kernel32.dll", CharSet = CharSet.None, ExactSpelling = false)]
        public static extern bool SetLocalTime(ref SystemTime st);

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

        public static bool SetLocalTime(DateTime dt)
        {
            SystemTime st = new SystemTime();
            st.vYear = (ushort)dt.Year;
            st.vMonth = (ushort)dt.Month;
            st.vDay = (ushort)dt.Day;
            st.vHour = (ushort)dt.Hour;
            st.vMinute = (ushort)dt.Minute;
            st.vSecond = (ushort)dt.Second;
            return SetLocalTime(ref st);
        }

        public class Win32
        {
            /// <summary>
            ///     已物理分配
            /// </summary>
            public const int MEM_COMMIT = 0x1000;

            public const int MEM_PRIVATE = 0x20000;

            /// <summary>
            ///     可读写内存
            /// </summary>
            public const int PAGE_READWRITE = 0x04;

            [DllImport("kernel32.dll")] //查询内存块信息
            public static extern int VirtualQueryEx(
                IntPtr hProcess, IntPtr lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, int dwLength);

            [DllImport("kernel32.dll")]
            public static extern bool ReadProcessMemory(
                IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int numBytesRead);

            [DllImport("kernel32.dll")]
            public static extern bool WriteProcessMemory(
                IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int size, out int numBytesWrite);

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
