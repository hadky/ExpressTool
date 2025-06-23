using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace myHook
{
    public class hook_GetWindow
    {
        public delegate bool CallBack(int hwnd, int lParam);

        public delegate bool EnumDesktopWindowsDelegate(IntPtr hWnd, uint lParam);

        public const int WM_SETTEXT = 12;
        public const int SW_CLICK = 245;
        public const int WM_LBUTTONDOWN = 513;
        public const int WM_LBUTTONUP = 514;
        public const int MK_LBUTTON = 1;
        public const int WM_CLOSE = 16;
        public const int WM_CLOSE2 = 18;
        public const int SW_HIDE = 0;
        public const int SW_SHOWNORMAL = 1;
        public const int SW_NORMAL = 1;
        public const int SW_SHOWMINIMIZED = 2;
        public const int SW_SHOWMAXIMIZED = 3;
        public const int SW_MAXIMIZE = 3;
        public const int SW_SHOWNOACTIVATE = 4;
        public const int SW_SHOW = 5;
        public const int SW_MINIMIZE = 6;
        public const int SW_SHOWMINNOACTIVE = 7;
        public const int SW_SHOWNA = 8;
        public const int SW_RESTORE = 9;
        public const int SW_SHOWDEFAULT = 10;
        public const int SW_FORCEMINIMIZE = 11;
        public const int SW_MAX = 11;
        public static CallBack callBackEnumChildWindows = ChildWindowProcess;
        private static IntPtr m_DesthWnd = IntPtr.Zero;
        private static string m_sChildTitles = "";
        public static string m_sDestChildTitles = "";
        public static int m_iClickUpDown = 0;

        [DllImport("user32.dll")]
        public static extern int EnumChildWindows(int Parenthandle, CallBack lpfn, int lParam);

        public static bool ChildWindowProcess(int handle, int lParam)
        {
            var hWnd = new IntPtr(handle);
            var stringBuilder = new StringBuilder(512);
            var windowText = hook.GetWindowText(hWnd, stringBuilder, stringBuilder.Capacity);
            var text = stringBuilder.ToString();
            if (text.IndexOf(m_sDestChildTitles) >= 0)
            {
                m_DesthWnd = new IntPtr(handle);
            }
            m_sChildTitles = m_sChildTitles + stringBuilder + ";    ";
            return true;
        }

        public static bool ShowWindow(IntPtr hWnd)
        {
            bool result;
            if (hWnd == IntPtr.Zero)
            {
                result = false;
            }
            else
            {
                var flag = hook.ShowWindow(hWnd, 1);
                result = flag;
            }
            return result;
        }

        public static int SetForegroundWindow(IntPtr hWnd)
        {
            int result;
            if (hWnd == IntPtr.Zero)
            {
                result = -1;
            }
            else
            {
                var num = hook.SetForegroundWindow(hWnd);
                result = num;
            }
            return result;
        }

        public static IntPtr FindWindows(string title, string baseclassname)
        {
            var intPtr = new IntPtr(hook.FindWindow(baseclassname, title));
            IntPtr result;
            if (intPtr == IntPtr.Zero)
            {
                result = IntPtr.Zero;
            }
            else
            {
                result = intPtr;
            }
            return result;
        }

        public static IntPtr FindWindows(IntPtr ParenthWnd, IntPtr afterhWnd, string title, string baseclassname)
        {
            var result = new IntPtr(hook.FindWindowEx(ParenthWnd.ToInt32(), afterhWnd.ToInt32(), baseclassname, title));
            return result;
        }

        public static int CloseWindow(IntPtr hWnd)
        {
            int result;
            if (hWnd == IntPtr.Zero)
            {
                result = -1;
            }
            else
            {
                var num = hook.SendMessageB(hWnd, 16, 0, 0);
                result = num;
            }
            return result;
        }

        public static IntPtr FindWindows(string title, string baseclassname, string sDestChildTitle)
        {
            m_sDestChildTitles = sDestChildTitle;
            var value = new IntPtr(hook.FindWindow(baseclassname, title));
            IntPtr result;
            if (value == IntPtr.Zero)
            {
                result = IntPtr.Zero;
            }
            else
            {
                EnumChildWindows(value.ToInt32(), callBackEnumChildWindows, 0);
                if (m_DesthWnd != IntPtr.Zero)
                {
                    result = m_DesthWnd;
                }
                else
                {
                    result = IntPtr.Zero;
                }
            }
            return result;
        }

        public static int SetwindowTitle(IntPtr ParenthWnd, string content)
        {
            return hook.SetWindowText(ParenthWnd, content);
        }

        public static int SetwindowContext(IntPtr ParenthWnd, string content)
        {
            return hook.SendMessageA(ParenthWnd, 12, IntPtr.Zero, content);
        }

        public static int ClickWindowXY(IntPtr hWnd, ushort x, ushort y)
        {
            int result;
            if (hWnd == IntPtr.Zero)
            {
                result = -1;
            }
            else
            {
                var num = hook.PostMessageA(hWnd, 513, 1, x + y*65536);
                Thread.Sleep(100);
                num = hook.PostMessageA(hWnd, 514, 0, x + y*65536);
                result = num;
            }
            return result;
        }

        public static int Clickwindow(IntPtr ParenthWnd)
        {
            return hook.SendMessageB(ParenthWnd, 245, 0, 0);
        }

        public static bool getwindowRect(IntPtr ParenthWnd, ref Rectangle rect)
        {
            return hook.GetWindowRect(ParenthWnd, ref rect);
        }
    }
}