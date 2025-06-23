using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace myHook
{
    internal class hook_GetList
    {
        private const uint LVM_FIRST = 4096u;
        private const uint LVM_GETHEADER = 4127u;
        private const uint LVM_GETITEMCOUNT = 4100u;
        private const uint LVM_GETITEMTEXT = 4141u;
        private const uint LVM_GETITEMW = 4171u;
        private const uint HDM_GETITEMCOUNT = 4608u;
        private const uint PROCESS_VM_OPERATION = 8u;
        private const uint PROCESS_VM_READ = 16u;
        private const uint PROCESS_VM_WRITE = 32u;
        private const uint MEM_COMMIT = 4096u;
        private const uint MEM_RELEASE = 32768u;
        private const uint MEM_RESERVE = 8192u;
        private const uint PAGE_READWRITE = 4u;
        private readonly int LVIF_TEXT = 1;
        private int hwnd;
        private int pointer;
        private int process;

        public hook_GetList(int hwndWnd)
        {
            hwnd = hwndWnd;
        }

        public void SetHwnd(int hwndWnd)
        {
            hwnd = hwndWnd;
        }

        public Queue<string[]> getListView()
        {
            var hWnd = hook.SendMessage(hwnd, 4127u, 0, 0);
            var num = hook.SendMessage(hwnd, 4100u, 0, 0);
            var num2 = hook.SendMessage(hWnd, 4608u, 0, 0);
            int processId;
            hook.GetWindowThreadProcessId(hwnd, out processId);
            process = hook.OpenProcess(56u, false, processId);
            pointer = hook.VirtualAllocEx(process, IntPtr.Zero, 4096u, 12288u, 4u);
            var queue = new Queue<string[]>();
            for (var i = 0; i < num; i++)
            {
                var array = new string[num2];
                for (var j = 0; j < num2; j++)
                {
                    var array2 = new byte[256];
                    var array3 = new LVITEM[1];
                    array3[0].state = 0;
                    array3[0].stateMask = 0;
                    array3[0].mask = LVIF_TEXT;
                    array3[0].iItem = i;
                    array3[0].iSubItem = j;
                    array3[0].cchTextMax = array2.Length;
                    array3[0].pszText = (IntPtr) (pointer + Marshal.SizeOf(typeof (LVITEM)));
                    var count = 0u;
                    hook.WriteProcessMemory(process, pointer, Marshal.UnsafeAddrOfPinnedArrayElement(array3, 0),
                        Marshal.SizeOf(typeof (LVITEM)), ref count);
                    hook.SendMessage(hwnd, 4171u, i, pointer);
                    hook.ReadProcessMemory(process, pointer + Marshal.SizeOf(typeof (LVITEM)),
                        Marshal.UnsafeAddrOfPinnedArrayElement(array2, 0), array2.Length, ref count);
                    var text = Encoding.Unicode.GetString(array2, 0, (int) count);
                    var num3 = text.IndexOf('\0');
                    if (num3 > 0)
                    {
                        text = text.Substring(0, num3);
                    }
                    array[j] = text;
                }
                queue.Enqueue(array);
            }
            hook.VirtualFreeEx(process, pointer, 0u, 32768u);
            hook.CloseHandle(process);
            return queue;
        }

        private struct LVITEM
        {
            public int mask;
            public int iItem;
            public int iSubItem;
            public int state;
            public int stateMask;
            public IntPtr pszText;
            public int cchTextMax;
        }
    }
}