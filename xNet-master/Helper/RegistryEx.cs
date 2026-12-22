using System;
using Microsoft.Win32;

namespace xNet.Helper
{
    public class RegistryEx
    {
        private readonly RegistryKey _rootKey; // 定义根注册表键

        // 构造函数，根据传入的根键名称设置相应的注册表根键
        public RegistryEx(string rootKey)
        {
            switch (rootKey.ToUpper())
            {
                case "CLASSES_ROOT":
                    _rootKey = Registry.ClassesRoot;
                    break;
                case "CURRENT_USER":
                    _rootKey = Registry.CurrentUser;
                    break;
                case "LOCAL_MACHINE":
                    _rootKey = Registry.LocalMachine;
                    break;
                case "USERS":
                    _rootKey = Registry.Users;
                    break;
                case "CURRENT_CONFIG":
                    _rootKey = Registry.CurrentConfig;
                    break;
                case "PERFORMANCE_DATA":
                    _rootKey = Registry.PerformanceData;
                    break;
                default:
                    _rootKey = Registry.CurrentUser; // 默认使用当前用户根键
                    break;
            }
        }

        // 获取注册表值的方法
        public string GetRegistryValue(string keyPath, string keyName, string defaultValue)
        {
            try
            {
                using (var registryKey = _rootKey.OpenSubKey(keyPath))
                {
                    if (registryKey != null)
                    {
                        var value = registryKey.GetValue(keyName);
                        return value?.ToString() ?? defaultValue; // 如果值为null，则返回默认值
                    }
                }
            }
            catch (Exception ex)
            {
                // 记录异常信息
                Console.WriteLine($"获取注册表值时出错: {ex.Message}");
            }
            return defaultValue; // 返回默认值
        }

        // 设置注册表值的方法
        public bool SetRegistryValue(string keyPath, string keyName, object keyValue, RegistryValueKind valueKind = RegistryValueKind.String)
        {
            try
            {
                using (var registryKey = _rootKey.CreateSubKey(keyPath) ?? _rootKey.OpenSubKey(keyPath, true))
                {
                    if (registryKey != null)
                    {
                        registryKey.SetValue(keyName, keyValue, valueKind); // 设置注册表值
                        return true; // 设置成功
                    }
                }
            }
            catch (Exception ex)
            {
                // 记录异常信息
                Console.WriteLine($"设置注册表值时出错: {ex.Message}");
            }
            return false; // 设置失败
        }

        // 删除注册表子键的方法
        public bool DeleteRegistrySubKey(string keyPath)
        {
            try
            {
                _rootKey.DeleteSubKey(keyPath); // 删除指定的注册表子键
                return true; // 删除成功
            }
            catch (Exception ex)
            {
                // 记录异常信息
                Console.WriteLine($"删除注册表子键时出错: {ex.Message}");
            }
            return false; // 删除失败
        }

        // 删除注册表子键树的方法
        public bool DeleteRegistrySubKeyTree(string keyPath)
        {
            try
            {
                _rootKey.DeleteSubKeyTree(keyPath); // 删除指定的注册表子键及其所有子键
                return true; // 删除成功
            }
            catch (Exception ex)
            {
                // 记录异常信息
                Console.WriteLine($"删除注册表子键树时出错: {ex.Message}");
            }
            return false; // 删除失败
        }

        // 删除注册表键值的方法
        public bool DeleteRegistryValue(string keyPath, string keyName)
        {
            try
            {
                using (var registryKey = _rootKey.OpenSubKey(keyPath, true))
                {
                    registryKey?.DeleteValue(keyName); // 删除指定的注册表键值
                    return true; // 删除成功
                }
            }
            catch (Exception ex)
            {
                // 记录异常信息
                Console.WriteLine($"删除注册表键值时出错: {ex.Message}");
            }
            return false; // 删除失败
        }
    }
}
