using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace myHook
{
    internal class hook_OptList
    {
        public const int LB_GETCOUNT = 395;
        public const int LB_ADDSTRING = 384;
        public const int LB_SETSEL = 389;
        public const int LB_SETCURSEL = 390;
        public const int LB_GETCURSEL = 392;
        public const int LB_GETTEXT = 393;
        public const int LB_GETTEXTLEN = 394;
        public const int LB_GETSELCOUNT = 400;
        public const int LB_GETSELITEMS = 401;
        public const int LB_GETITEMRECT = 408;
        private const int LVM_FIRST = 4096;
        private const int LVM_GETITEMCOUNT = 4100;
        private const int LVM_DELETEITEM = 4104;
        private const int LVM_GETNEXTITEM = 4108;
        private const int LVM_DELETECOLUMN = 4124;
        private const int LVM_SETITEMSTATE = 4139;
        private const int LVM_GETSELECTEDCOUNT = 4146;
        private const int LVM_SETHOTITEM = 4156;
        private const int LVM_GETHOTITEM = 4157;
        private const int LVM_SETSELECTIONMARK = 4163;
        private const int LVM_GETITEMW = 4171;
        private const int LVM_SETITEMW = 4172;
        private const int LVM_INSERTITEMW = 4173;
        private const int LVM_SETSELECTEDCOLUMN = 4236;
        private const uint PROCESS_VM_OPERATION = 8u;
        private const uint PROCESS_VM_READ = 16u;
        private const uint PROCESS_VM_WRITE = 32u;
        private const uint MEM_COMMIT = 4096u;
        private const uint MEM_RELEASE = 32768u;
        private const uint MEM_RESERVE = 8192u;
        private const uint MEM_DECOMMIT = 16384u;
        private const uint PAGE_READWRITE = 4u;
        private const int LVIS_FOCUSED = 1;
        private const int LVIS_SELECTED = 2;
        private const int LVIS_CUT = 4;
        private const int LVIS_DROPHILITED = 8;
        private const int LVIS_GLOW = 16;
        private const int LVIS_ACTIVATING = 32;
        private const int LVIF_TEXT = 1;
        private int hwnd;

        public static int AddListWindowItem(IntPtr ParenthWnd, string content)
        {
            return hook.SendMessageA(ParenthWnd, 384, IntPtr.Zero, content);
        }

        public static int SetSelListItem(IntPtr ParenthWnd, int index)
        {
            var num = hook.SendMessageB(ParenthWnd, 389, 65535, index);
            return 1;
        }

        public static int SetNoSelListItem(IntPtr ParenthWnd, int index)
        {
            var num = hook.SendMessageB(ParenthWnd, 389, 0, index);
            return 1;
        }

        public static int getSelListCount(IntPtr ParenthWnd)
        {
            return hook.SendMessageB(ParenthWnd, 400, 2, 3);
        }

        public static int getListCount(IntPtr ParenthWnd)
        {
            return hook.SendMessageB(ParenthWnd, 395, 0, 0);
        }

        public static int ClearSelList(IntPtr ParenthWnd)
        {
            int result;
            if (ParenthWnd == IntPtr.Zero)
            {
                result = -1;
            }
            else
            {
                var selListCount = getSelListCount(ParenthWnd);
                var array = new int[selListCount];
                var num = hook.SendMessageC(ParenthWnd, 401, selListCount, array);
                for (var i = 0; i < selListCount; i++)
                {
                    hook.SendMessageB(ParenthWnd, 389, 0, array[i]);
                }
                result = 1;
            }
            return result;
        }

        public static int GetFirstSelText(IntPtr ParenthWnd, out string stext)
        {
            stext = "";
            int result;
            if (ParenthWnd == IntPtr.Zero)
            {
                result = -1;
            }
            else
            {
                var selListCount = getSelListCount(ParenthWnd);
                if (selListCount > 1)
                {
                    result = selListCount;
                }
                else
                {
                    var array = new int[selListCount];
                    if (selListCount > 0)
                    {
                        var num = hook.SendMessageC(ParenthWnd, 401, selListCount, array);
                        var row = array[0];
                        getListItemText(ParenthWnd, row, out stext);
                    }
                    result = selListCount;
                }
            }
            return result;
        }

        public static int getListItemText(IntPtr ParenthWnd, int row, out string stext)
        {
            stext = "";
            var stringBuilder = new StringBuilder();
            var num = hook.SendMessage(ParenthWnd.ToInt32(), 394u, 0, 0);
            if (num > 0)
            {
                stringBuilder = new StringBuilder(num + 1);
                var num2 = hook.SendMessageE(ParenthWnd, 393, row, stringBuilder);
                stext = stringBuilder.ToString();
            }
            return 1;
        }

        public static int getAllListItemText(IntPtr ParenthWnd, out List<string> slistCom, out List<int> ilistIndex)
        {
            slistCom = new List<string>();
            ilistIndex = new List<int>();
            var listCount = getListCount(ParenthWnd);
            var text = "";
            for (var i = 0; i < listCount; i++)
            {
                text = "";
                var listItemText = getListItemText(ParenthWnd, i, out text);
                if (text != null && text != "" && text.IndexOf("COM") >= 0)
                {
                    slistCom.Add(text);
                    ilistIndex.Add(i);
                }
            }
            return 1;
        }

        public static int GetItemRect(IntPtr ParenthWnd, int row, out Rectangle rect)
        {
            rect = new Rectangle(0, 0, 0, 0);
            int result;
            if (ParenthWnd == IntPtr.Zero)
            {
                result = -1;
            }
            else
            {
                var num = hook.SendMessageF(ParenthWnd, 408, row, ref rect);
                result = 1;
            }
            return result;
        }

        public static int getLVItemCount(IntPtr ParenthWnd)
        {
            return hook.SendMessageB(ParenthWnd, 4100, 0, 0);
        }

        public static int getSelListViewCount(IntPtr ParenthWnd)
        {
            return hook.SendMessageB(ParenthWnd, 4146, 0, 0);
        }

        public static int delLVColum(IntPtr ParenthWnd, int indexcol)
        {
            return hook.SendMessageB(ParenthWnd, 4124, indexcol, 0);
        }

        public static int delLVItem(IntPtr ParenthWnd, int indexitem)
        {
            return hook.SendMessageB(ParenthWnd, 4104, indexitem, 0);
        }

        public static int SelLVItem(IntPtr ParenthWnd, int row)
        {
            int processId;
            hook.GetWindowThreadProcessId(ParenthWnd.ToInt32(), out processId);
            var num = hook.OpenProcess(56u, false, processId);
            var num2 = hook.VirtualAllocEx(num, IntPtr.Zero, 4096u, 12288u, 4u);
            var array = new LVITEM[1];
            array[0].state = 3;
            array[0].stateMask = 3;
            var num3 = 0u;
            hook.WriteProcessMemory(num, num2, Marshal.UnsafeAddrOfPinnedArrayElement(array, 0),
                Marshal.SizeOf(typeof (LVITEM)), ref num3);
            var result = hook.SendMessage(ParenthWnd.ToInt32(), 4139u, row, num2);
            hook.VirtualFreeEx(num, num2, 0u, 49152u);
            hook.CloseHandle(num);
            return result;
        }

        public static int NoSelLVItem(IntPtr ParenthWnd, int row)
        {
            int processId;
            hook.GetWindowThreadProcessId(ParenthWnd.ToInt32(), out processId);
            var num = hook.OpenProcess(56u, false, processId);
            var num2 = hook.VirtualAllocEx(num, IntPtr.Zero, 4096u, 12288u, 4u);
            var array = new LVITEM[1];
            array[0].state = 0;
            array[0].stateMask = 2;
            var num3 = 0u;
            hook.WriteProcessMemory(num, num2, Marshal.UnsafeAddrOfPinnedArrayElement(array, 0),
                Marshal.SizeOf(typeof (LVITEM)), ref num3);
            var result = hook.SendMessage(ParenthWnd.ToInt32(), 4139u, row, num2);
            hook.VirtualFreeEx(num, num2, 0u, 49152u);
            hook.CloseHandle(num);
            return result;
        }

        public static int NoSelLVAllItem(IntPtr ParenthWnd)
        {
            int processId;
            hook.GetWindowThreadProcessId(ParenthWnd.ToInt32(), out processId);
            var num = hook.OpenProcess(56u, false, processId);
            var num2 = hook.VirtualAllocEx(num, IntPtr.Zero, 4096u, 12288u, 4u);
            var wParam = -1;
            while ((wParam = hook.SendMessageB(ParenthWnd, 4108, wParam, 2)) != -1)
            {
                var array = new LVITEM[1];
                array[0].state = 0;
                array[0].stateMask = 2;
                var num3 = 0u;
                hook.WriteProcessMemory(num, num2, Marshal.UnsafeAddrOfPinnedArrayElement(array, 0),
                    Marshal.SizeOf(typeof (LVITEM)), ref num3);
                hook.SendMessage(ParenthWnd.ToInt32(), 4139u, wParam, num2);
            }
            hook.VirtualFreeEx(num, num2, 0u, 49152u);
            hook.CloseHandle(num);
            return 1;
        }

        public static int GetLVItemText(IntPtr ParenthWnd, int row, int col, out string stext)
        {
            stext = "";
            int processId;
            hook.GetWindowThreadProcessId(ParenthWnd.ToInt32(), out processId);
            var num = hook.OpenProcess(56u, false, processId);
            var num2 = hook.VirtualAllocEx(num, IntPtr.Zero, 4096u, 12288u, 4u);
            var array = new byte[256];
            var array2 = new LVITEM[1];
            array2[0].state = 0;
            array2[0].stateMask = 0;
            array2[0].mask = 1;
            array2[0].iItem = row;
            array2[0].iSubItem = col;
            array2[0].cchTextMax = array.Length;
            array2[0].pszText = (IntPtr) (num2 + Marshal.SizeOf(typeof (LVITEM)));
            var count = 0u;
            hook.WriteProcessMemory(num, num2, Marshal.UnsafeAddrOfPinnedArrayElement(array2, 0),
                Marshal.SizeOf(typeof (LVITEM)), ref count);
            var num3 = hook.SendMessage(ParenthWnd.ToInt32(), 4171u, row, num2);
            hook.ReadProcessMemory(num, num2 + Marshal.SizeOf(typeof (LVITEM)),
                Marshal.UnsafeAddrOfPinnedArrayElement(array, 0), array.Length, ref count);
            stext = Encoding.Unicode.GetString(array, 0, (int) count);
            hook.VirtualFreeEx(num, num2, 0u, 49152u);
            hook.CloseHandle(num);
            return 1;
        }

        public static int SetLVItemText(IntPtr ParenthWnd, int row, int col, string stext)
        {
            int processId;
            hook.GetWindowThreadProcessId(ParenthWnd.ToInt32(), out processId);
            var num = hook.OpenProcess(56u, false, processId);
            var num2 = hook.VirtualAllocEx(num, IntPtr.Zero, 4096u, 12288u, 4u);
            var bytes = Encoding.Unicode.GetBytes(stext);
            var array = new LVITEM[1];
            array[0].state = 0;
            array[0].stateMask = 0;
            array[0].mask = 1;
            array[0].iItem = row;
            array[0].iSubItem = col;
            array[0].cchTextMax = bytes.Length;
            array[0].pszText = (IntPtr) (num2 + Marshal.SizeOf(typeof (LVITEM)));
            var num3 = 0u;
            hook.WriteProcessMemory(num, num2, Marshal.UnsafeAddrOfPinnedArrayElement(array, 0),
                Marshal.SizeOf(typeof (LVITEM)), ref num3);
            num3 = 0u;
            hook.WriteProcessMemory(num, num2 + Marshal.SizeOf(typeof (LVITEM)),
                Marshal.UnsafeAddrOfPinnedArrayElement(bytes, 0), bytes.Length, ref num3);
            var num4 = hook.SendMessage(ParenthWnd.ToInt32(), 4172u, row, num2);
            hook.VirtualFreeEx(num, num2, 0u, 49152u);
            hook.CloseHandle(num);
            return 1;
        }

        public static int InsertLVItemText(IntPtr ParenthWnd, int row, int col, string stext)
        {
            int processId;
            hook.GetWindowThreadProcessId(ParenthWnd.ToInt32(), out processId);
            var num = hook.OpenProcess(56u, false, processId);
            var num2 = hook.VirtualAllocEx(num, IntPtr.Zero, 4096u, 12288u, 4u);
            var bytes = Encoding.Unicode.GetBytes(stext);
            var array = new LVITEM[1];
            array[0].state = 0;
            array[0].stateMask = 0;
            array[0].mask = 1;
            array[0].iItem = row;
            array[0].iSubItem = 0;
            array[0].cchTextMax = bytes.Length;
            array[0].pszText = (IntPtr) (num2 + Marshal.SizeOf(typeof (LVITEM)));
            var num3 = 0u;
            hook.WriteProcessMemory(num, num2, Marshal.UnsafeAddrOfPinnedArrayElement(array, 0),
                Marshal.SizeOf(typeof (LVITEM)), ref num3);
            num3 = 0u;
            hook.WriteProcessMemory(num, num2 + Marshal.SizeOf(typeof (LVITEM)),
                Marshal.UnsafeAddrOfPinnedArrayElement(bytes, 0), bytes.Length, ref num3);
            var num4 = hook.SendMessage(ParenthWnd.ToInt32(), 4173u, row, num2);
            hook.VirtualFreeEx(num, num2, 0u, 49152u);
            hook.CloseHandle(num);
            return 1;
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