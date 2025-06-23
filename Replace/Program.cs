using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Replace;

namespace ExpressTools
{
    internal static class Program
    {
        /// <summary>
        ///     应用程序的主入口点。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // 1. 检测系统架构 
            var sqlitedllName = IntPtr.Size == 8 ? "sqlite3-x64.dll" : "sqlite3-x86.dll";
            // 2. 提取 DLL
            ExtractEmbeddedDll(sqlitedllName, "sqlite3.dll");

            // 5. 程序退出时清理 DLL（可选）
            AppDomain.CurrentDomain.ProcessExit += (sender, e) =>
            {
                try
                {
                    if (File.Exists("sqlite3.dll"))
                        File.Delete("sqlite3.dll");
                }
                catch (Exception exception)
                { 
                }
              
            };
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm()); //MainForm  AuthForm
        }

        private static void ExtractEmbeddedDll(string dllName, string filename)
        {
            var assembly = Assembly.GetExecutingAssembly();

            // 列出所有嵌入式资源以确认名称
            var resourceNames = assembly.GetManifestResourceNames();
            foreach (var resource in resourceNames) Console.WriteLine(resource); // 输出所有资源名称

            // 确保资源名称正确
            var resourceName = $"{assembly.GetName().Name}.{dllName}"; // 根据命名规则构建资源名称

            // 获取资源流
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
                throw new FileNotFoundException($"DLL 资源未找到: {resourceName}");

            // 使用固定的输出文件名称
            var outputPath = Path.Combine(Directory.GetCurrentDirectory(), filename);

            // 创建文件流并将资源流复制到目标文件
            using var fileStream = new FileStream(outputPath, FileMode.Create);
            stream.CopyTo(fileStream);
        }
    }
}