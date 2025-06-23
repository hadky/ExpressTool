using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace xNet.Helper
{
    public class RegistryEx
    {
        private static RegistryKey rootkey;
        public RegistryEx(string RootKey)
        {
            string text = RootKey.ToUpper();
            switch (text)
            {
                case "CLASSES_ROOT":
                    RegistryEx.rootkey = Registry.ClassesRoot;
                    return;
                case "CURRENT_USER":
                    RegistryEx.rootkey = Registry.CurrentUser;
                    return;
                case "LOCAL_MACHINE":
                    RegistryEx.rootkey = Registry.LocalMachine;
                    return;
                case "USERS":
                    RegistryEx.rootkey = Registry.Users;
                    return;
                case "CURRENT_CONFIG":
                    RegistryEx.rootkey = Registry.CurrentConfig;
                    return;
                case "PERFORMANCE_DATA":
                    RegistryEx.rootkey = Registry.PerformanceData;
                    return;
            }
            RegistryEx.rootkey = Registry.CurrentUser;
        }
        public string GetRegVal(string keypath, string keyname, string def)
        {
            string result;
            try
            {
                RegistryKey registryKey = RegistryEx.rootkey.OpenSubKey(keypath);
                result = registryKey.GetValue(keyname, def).ToString();
            }
            catch
            {
                result = def;
            }
            return result;
        }
        public bool SetRegVal(string keypath, string keyname, object keyval, RegistryValueKind rgk = RegistryValueKind.String)
        {
            bool result;
            try
            {
                RegistryKey registryKey = RegistryEx.rootkey.OpenSubKey(keypath, true);
                if (registryKey == null)
                {
                    this.CreateRegKey(keypath);
                    registryKey = RegistryEx.rootkey.OpenSubKey(keypath, true);
                }
                registryKey.SetValue(keyname, keyval, rgk);
                result = true;
            }
            catch
            {
                result = false;
            }
            return result;
        }
        public RegistryKey CreateRegKey(string keypath)
        {
            RegistryKey result;
            try
            {
                result = RegistryEx.rootkey.CreateSubKey(keypath);
            }
            catch
            {
                result = null;
            }
            return result;
        }
        public bool DelRegSubKey(string keypath)
        {
            bool result;
            try
            {
                RegistryEx.rootkey.DeleteSubKey(keypath);
                result = true;
            }
            catch
            {
                result = false;
            }
            return result;
        }
        public bool DelRegSubKeyTree(string keypath)
        {
            bool result;
            try
            {
                RegistryEx.rootkey.DeleteSubKeyTree(keypath);
                result = true;
            }
            catch
            {
                result = false;
            }
            return result;
        }
        public bool DelRegKeyVal(string keypath, string keyname)
        {
            bool result;
            try
            {
                RegistryKey registryKey = RegistryEx.rootkey.OpenSubKey(keypath, true);
                registryKey.DeleteValue(keyname);
                result = true;
            }
            catch
            {
                result = false;
            }
            return result;
        }
    }
}
