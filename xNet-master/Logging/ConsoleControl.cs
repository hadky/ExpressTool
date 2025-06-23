using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace xEngine
{
    /// <summary>
    /// CMD日志窗口控制台
    /// </summary>
    public class ConsoleControl
    {
        private const int Int0 = -11;
        private const uint Uint0 = 61536u;
        private const uint Uint1 = 0u;
        private const ushort Ushort0 = 1;
        private const ushort Ushort1 = 2;
        private const ushort Ushort2 = 4;
        private const ushort Ushort3 = 8;
        private const ushort Ushort4 = 16;
        private const ushort Ushort5 = 32;
        private const ushort Ushort6 = 64;
        private const ushort Ushort7 = 128;
        /// <summary>
        /// 日志窗口是否正在显示
        /// </summary>
        public static bool IsShow = false;
        public static IntPtr Intptr0 = IntPtr.Zero;

        [DllImport("kernel32.dll")] 
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GetStdHandle(int int_1);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetSystemMenu(IntPtr intptr1, bool bool1);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern bool RemoveMenu(IntPtr intptr1, uint uint2, uint uint3);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern bool SetConsoleTitleW(string string0);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool FreeConsole();

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool SetConsoleTextAttribute(IntPtr intptr1, ushort ushort8);

        /// <summary>
        /// 显示或者关闭日志窗口
        /// </summary>
        /// <param name="logTitle"></param>
        /// <param name="show"></param>
        public static void ShowandClose(string logTitle, bool show)
        {
            var obj = new object();
            Monitor.Enter(obj);
            try
            {
                if (show)
                {
                    if (IsShow)
                    {
                        goto ExitFun;
                    }
                    try
                    {
                        AllocConsole();
                        Intptr0 = GetStdHandle(-11);
                        SetConsoleTitleW(logTitle);
                        IntPtr consoleWindow = GetConsoleWindow();
                        IntPtr systemMenu = GetSystemMenu(consoleWindow, false);
                        RemoveMenu(systemMenu, 61536u, 0u);
                        Console.TreatControlCAsInput = true;
                        IsShow = true;
                        goto ExitFun;
                    }
                    catch
                    {
                        goto ExitFun;
                    }
                }
                IsShow = false;
                FreeConsole();
            ExitFun:
                ;
            }
            finally
            {
                Monitor.Exit(obj);
            }
        }
    }
}
