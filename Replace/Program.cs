using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ExpressTools.helper;
using OfficeOpenXml;

namespace ExpressTools
{
    internal static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // 注册 GBK/GB2312 等旧版编码，用于 ExcelDataReader 读取 .xls
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // 统一设置 EPPlus 许可上下文
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            // 全局未处理异常捕获
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) =>
            {
                AppHelpers.AppendErrorLog("UI未处理异常", e.Exception);
                MessageBox.Show($"程序遇到异常：{e.Exception.Message}\n详情已写入 logs 目录。", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    AppHelpers.AppendErrorLog("后台未处理异常", ex);
                }
            };

            // 加载或创建默认配置文件（固定基于程序目录，避免工作目录变更导致找不到配置）
            var configPath = Path.Combine(AppContext.BaseDirectory, "config.ini");
            Config.LoadOrCreateDefault(configPath);

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
