using System;
using System.IO;
using System.Windows.Forms;

namespace xNet.Helper
{
    /// <summary>
    /// 文件操作工具
    /// </summary>
    public static class FileHelper
    {
        /// <summary>
        /// 显示文件保存对话框
        /// </summary>
        public static string ShowSaveDialog(string filter = "文本文件(*.txt)|*.txt")
        {
            using var dialog = new SaveFileDialog { Filter = filter };
            return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        }

        /// <summary>
        /// 显示文件打开对话框
        /// </summary>
        public static string ShowOpenDialog(string title, string filter = "文本文件(*.txt)|*.txt")
        {
            using var dialog = new OpenFileDialog { Title = title, Filter = filter };
            return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        }

        /// <summary>
        /// 将字符串写入流
        /// </summary>
        public static void WriteToStream(Stream stream, string data)
        {
            using var writer = new StreamWriter(stream);
            writer.Write(data);
        }

        /// <summary>
        /// 读取机器唯一标识
        /// </summary>
        public static string GetMachineID(string salt = "")
        {
            string path = Path.Combine(
                Path.GetTempPath(),
                $"ComputerID_{Application.ExecutablePath.GetHashCode()}{DateTime.Now.Date.GetHashCode()}{salt}".GetHashCode().ToString("X")
            );

            try
            {
                if (File.Exists(path))
                    return File.ReadAllText(path);

                string newId = Guid.NewGuid().ToString().ToUpper();
                File.WriteAllText(path, newId);
                return newId;
            }
            catch
            {
                return Guid.NewGuid().ToString().ToUpper();
            }
        }
    }
}