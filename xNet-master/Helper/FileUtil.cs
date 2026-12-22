using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using xNet.Extensions;

namespace xNet.Helper
{
    /// <summary>
    ///     常用的文件操作辅助类FileUtil
    /// </summary>
    public class FileUtil
    {
        /// <summary>
        ///     向文本文件的尾部追加内容
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        /// <param name="content">写入的内容</param>
        public static void AppendText(string filePath, string content)
        {
            CreateDirectoryIfMissing(filePath);
            File.AppendAllText(GetAbsPath(filePath), content, Encoding.Default);
        }

        /// <summary>
        ///     将 byte[] 转成 Stream
        /// </summary>
        public static Stream BytesToStream(byte[] bytes)
        {
            return new MemoryStream(bytes);
        }

        /// <summary>
        ///     创建StreamWriter流以便中写入字符
        /// </summary>
        /// <param name="path"></param>
        /// <param name="append"></param>
        /// <returns></returns>
        public static StreamWriter CreateWriter(string path, bool append = true)
        {
            return CreateWriter(path, append, Encoding.Default);
        }

        /// <summary>
        ///     指定编码创建StreamWriter流以便中写入字符
        /// </summary>
        /// <param name="path"></param>
        /// <param name="append"></param>
        /// <param name="encoding"></param>
        /// <returns></returns>
        public static StreamWriter CreateWriter(string path, bool append, Encoding encoding)
        {
            CreateDirectoryIfMissing(path);
            path = GetAbsPath(path);
            return new StreamWriter(path, append, encoding);
        }

        public static void TryDelete(string filename)
        {
            Function.IgnoreException(() =>
            {
                var absPath = GetAbsPath(filename);
                if (IsFileExists(absPath)) File.Delete(absPath);
            }, 0, null, true);
        }

        public static void TryDeleteDirectory(string path)
        {
            Function.IgnoreException(() => Directory.Delete(GetAbsPath(path), true));
        }

        /// <summary>
        ///     如果目录不存存，则创建目录
        /// </summary>
        /// <param name="path"></param>
        public static void CreateDirectoryIfMissing(string path)
        {
            path = GetAbsPath(path);
            var directoryName = Path.GetDirectoryName(path);
            if (directoryName != null && !Directory.Exists(directoryName)) Directory.CreateDirectory(directoryName);
        }

        /// <summary>
        ///     清空文件内容
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static void ClearFile(string filePath)
        {
            var path = GetAbsPath(filePath);
            File.Delete(path);
            CreateFile(path);
        }

        /// <summary>
        ///     判断两个文件的哈希值是否一致
        /// </summary>
        /// <param name="fileName1"></param>
        /// <param name="fileName2"></param>
        /// <returns></returns>
        public static bool CompareFilesHash(string fileName1, string fileName2)
        {
            bool str;
            var hashAlgorithm = HashAlgorithm.Create();
            try
            {
                var fileStream = new FileStream(fileName1, FileMode.Open);
                try
                {
                    var fileStream1 = new FileStream(fileName2, FileMode.Open);
                    try
                    {
                        var numArray = hashAlgorithm.ComputeHash(fileStream);
                        var numArray1 = hashAlgorithm.ComputeHash(fileStream1);
                        str = BitConverter.ToString(numArray) == BitConverter.ToString(numArray1);
                    }
                    finally
                    {
                        ((IDisposable)fileStream1).Dispose();
                    }
                }
                finally
                {
                    ((IDisposable)fileStream).Dispose();
                }
            }
            finally
            {
                ((IDisposable)hashAlgorithm).Dispose();
            }

            return str;
        }

        /// <summary>
        ///     将源文件的内容复制到目标文件中
        /// </summary>
        /// <param name="sourceFilePath">源文件的绝对路径</param>
        /// <param name="destFilePath">目标文件的绝对路径</param>
        public static void Copy(string sourceFilePath, string destFilePath)
        {
            CreateDirectoryIfMissing(sourceFilePath);
            CreateDirectoryIfMissing(destFilePath);
            File.Copy(sourceFilePath, destFilePath, true);
        }

        public static string GetParent(string path)
        {
            var pathInfo = new DirectoryInfo(path);
            return pathInfo.Parent.FullName;
        }

        /// <summary>
        ///     创建一个文件。
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static void CreateFile(string filePath)
        {
            CreateDirectoryIfMissing(filePath);
            try
            {
                if (!File.Exists(filePath)) File.Create(filePath).Close();
            }
            catch (IOException oException)
            {
                throw oException;
            }
        }

        /// <summary>
        ///     创建一个文件,并将字节流写入文件。
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        /// <param name="buffer">二进制流数据</param>
        /// <param name="isShowDialog"></param>
        public static void CreateFile(byte[] buffer, string filePath = "", bool isShowDialog = false)
        {
            try
            {
                if (filePath.IsNullOrEmpty()) isShowDialog = true;
                if (isShowDialog)
                {
                    var openFileDialog = new SaveFileDialog
                    {
                        Title = @"保存文件",
                        Filter = @"所有文件(*.*)|*.*",
                        FilterIndex = 1,
                        FileName = filePath,
                        RestoreDirectory = true
                    };
                    string result;
                    if (openFileDialog.ShowDialog() == DialogResult.OK)
                        filePath = openFileDialog.FileName;
                    else
                        return;
                }

                WriteFile(filePath, buffer);
            }
            catch (IOException ex)
            {
                //Utility.ShowError(ex.Message, "错误");
            }
        }

        /// <summary>
        ///     创建一个零字节临时文件
        /// </summary>
        /// <returns></returns>
        public static string CreateTempZeroByteFile()
        {
            return Path.GetTempFileName();
        }

        public static string ReadFileIfExists(string path, string defaultValue)
        {
            string str;
            str = !IsFileExists(path) ? defaultValue : ReadFile(path);
            return str;
        }

        public static List<string> ReadLines(string path, Encoding encoding = null)
        {
            if (encoding == null) encoding = Encoding.Default;
            var text = File.ReadAllLines(path, encoding);
            return text.ToList();
        }
         
        public static List<List<string>> ReadLines(string path, int minColumn, bool emptyIfNotExists = false)
        {
            var text = "";
            if (!emptyIfNotExists || IsFileExists(path)) text = ReadFile(path);
            return Utility.SplitToLines(text, minColumn);
        }


        /// <summary>
        ///     删除指定文件
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static void DeleteFile(string filePath)
        {
            if (File.Exists(filePath)) File.Delete(filePath);
        }

        /// <summary>
        ///     读取文件流
        /// </summary>
        /// <param name="stream"></param>
        /// <returns></returns>
        public static byte[] ReadStream(Stream stream)
        {
            byte[] numArray;
            var memoryStream = new MemoryStream();
            try
            {
                stream.CopyTo(memoryStream);
                var numArray1 = new byte[memoryStream.Length];
                memoryStream.Position = 0;
                memoryStream.Read(numArray1, 0, (int)memoryStream.Length);
                numArray = numArray1;
            }
            finally
            {
                if (memoryStream != null) ((IDisposable)memoryStream).Dispose();
            }

            return numArray;
        }

        /// <summary>
        ///     文件是否只读
        /// </summary>
        /// <param name="fullpath"></param>
        /// <returns></returns>
        /// <summary>
        ///     从文件读取 Stream
        /// </summary>
        public static Stream FileToStream(string fileName)
        {
            var fileStream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read);
            var numArray = new byte[fileStream.Length];
            fileStream.Read(numArray, 0, numArray.Length);
            fileStream.Close();
            return new MemoryStream(numArray);
        }


        /// <summary>
        ///     获取文件编码
        /// </summary>
        /// <param name="filePath">文件绝对路径</param>
        /// <returns></returns>
        public static Encoding GetEncoding(string filePath)
        {
            return GetEncoding(filePath, Encoding.Default);
        }

        /// <summary>
        ///     获取文件编码
        /// </summary>
        /// <param name="filePath">文件绝对路径</param>
        /// <param name="defaultEncoding">找不到则返回这个默认编码</param>
        /// <returns></returns>
        public static Encoding GetEncoding(string filePath, Encoding defaultEncoding)
        {
            var bigEndianUnicode = defaultEncoding;
            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4);
            try
            {
                if (fileStream == null ? false : fileStream.Length >= 2L)
                {
                    var position = fileStream.Position;
                    fileStream.Position = 0L;
                    int[] numArray =
                    {
                        fileStream.ReadByte(), fileStream.ReadByte(), fileStream.ReadByte(),
                        fileStream.ReadByte()
                    };
                    fileStream.Position = position;
                    if (numArray[0] == 254 && numArray[1] == 255) bigEndianUnicode = Encoding.BigEndianUnicode;
                    if (numArray[0] == 255 && numArray[1] == 254) bigEndianUnicode = Encoding.Unicode;
                    if (numArray[0] == 239 && numArray[1] == 187 && numArray[2] == 191)
                        bigEndianUnicode = Encoding.UTF8;
                }
            }
            finally
            {
                if (fileStream != null) ((IDisposable)fileStream).Dispose();
            }

            return bigEndianUnicode;
        }

        /// <summary>
        ///     从文件的绝对路径中获取扩展名
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static string GetExtension(string filePath)
        {
            return new FileInfo(filePath).Extension;
        }

        /// <summary>
        ///     取文件创建时间
        /// </summary>
        /// <param name="fullpath"></param>
        /// <returns></returns>
        public static DateTime GetFileCreateTime(string fullpath)
        {
            return new FileInfo(fullpath).CreationTime;
        }

        /// <summary>
        ///     从文件的绝对路径中获取文件名( 包含扩展名 )
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static string GetFileName(string filePath)
        {
            return new FileInfo(filePath).Name;
        }

        /// <summary>
        ///     取文件名
        /// </summary>
        /// <param name="fullpath">文件路径</param>
        /// <param name="removeExt">是否移除后缀名</param>
        /// <returns></returns>
        public static string GetFileName(string fullpath, bool removeExt)
        {
            var name = new FileInfo(fullpath).Name;
            if (removeExt) name = name.Remove(name.IndexOf('.'));
            return name;
        }

        /// <summary>
        ///     从文件的绝对路径中获取文件名( 不包含扩展名 )
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static string GetFileNameNoExtension(string filePath)
        {
            var fileInfo = new FileInfo(filePath);
            var str = fileInfo.Name.Substring(0, fileInfo.Name.LastIndexOf('.'));
            return str;
        }

        /// <summary>
        ///     获取文件的绝对路径
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public static string GetAbsPath(string path)
        {
            string str;
            if (!path.Contains(":"))
            {
                if (path.StartsWith(".")) path = path.Substring(1);
                if (!path.StartsWith("/") && !path.StartsWith("\\")) path = string.Concat("/", path);
                path = path.Replace("/", "\\");
                str = string.Concat(Application.StartupPath, path);
            }
            else
            {
                str = path;
            }

            return str;
        }

        /// <summary>
        ///     获取一个文件的长度,单位为Byte
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static int GetFileSize(string filePath)
        {
            return (int)new FileInfo(filePath).Length;
        }

        /// <summary>
        ///     获取一个文件的长度,单位为KB
        /// </summary>
        /// <param name="filePath">文件的路径</param>
        public static double GetFileSizeKb(string filePath)
        {
            var fileInfo = new FileInfo(filePath);
            var num = Convert.ToDouble(fileInfo.Length) / 1024.ToDouble(1);
            return num;
        }

        /// <summary>
        ///     获取一个文件的长度,单位为MB
        /// </summary>
        /// <param name="filePath">文件的路径</param>
        public static double GetFileSizeMb(string filePath)
        {
            var fileInfo = new FileInfo(filePath);
            var num = Convert.ToDouble(fileInfo.Length) / 1024 / 1024.ToDouble(1);
            return num;
        }

        /// <summary>
        ///     取文件最后存储时间
        /// </summary>
        /// <param name="fullpath"></param>
        /// <returns></returns>
        public static DateTime GetLastWriteTime(string fullpath)
        {
            return new FileInfo(fullpath).LastWriteTime;
        }

        /// <summary>
        ///     获取文本文件的行数
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static int GetLineCount(string filePath)
        {
            return File.ReadAllLines(filePath).Length;
        }

        /// <summary>
        ///     创建一个随机文件名，不创建文件本身
        /// </summary>
        /// <returns></returns>
        public static string GetRandomFileName()
        {
            return Path.GetRandomFileName();
        }

        /// <summary>
        ///     检测指定文件是否存在,如果存在则返回true。
        /// </summary>
        /// <param name="filePath">文件的绝对路径</param>
        public static bool IsFileExists(string filePath)
        {
            return File.Exists(GetAbsPath(filePath));
        }

        /// <summary>
        ///     检测指定目录是否存在
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public static bool IsDirectoryExists(string path)
        {
            return Directory.Exists(GetAbsPath(path));
        }

        /// <summary>
        ///     获取windows目录
        /// </summary>
        /// <returns></returns>
        public static string GetWindowsDirectory()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        }

        /// <summary>
        ///     转换为windows目录路径
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public static string GetWindowsFilePath(string name)
        {
            return string.Concat(GetWindowsDirectory(), "/", name);
        }


        /// <summary>
        ///     将文件移动到指定目录
        /// </summary>
        /// <param name="sourceFilePath">需要移动的源文件的绝对路径</param>
        /// <param name="descDirectoryPath">移动到的目录的绝对路径</param>
        public static void Move(string sourceFilePath, string descDirectoryPath)
        {
            var fileName = GetFileName(sourceFilePath);
            if (Directory.Exists(descDirectoryPath))
            {
                if (IsFileExists(string.Concat(descDirectoryPath, "\\", fileName)))
                    DeleteFile(string.Concat(descDirectoryPath, "\\", fileName));
                File.Move(sourceFilePath, string.Concat(descDirectoryPath, "\\", fileName));
            }
        }


        /// <summary>
        ///     设置文件是否只读
        /// </summary>
        /// <param name="fullpath"></param>
        /// <param name="flag">true表示只读，反之</param>
        public static void SetFileReadonly(string fullpath, bool flag)
        {
            var fileInfo = new FileInfo(fullpath);
            if (!flag)
            {
                var attributes = fileInfo;
                attributes.Attributes = attributes.Attributes &
                                        (FileAttributes.Hidden | FileAttributes.System | FileAttributes.Directory |
                                         FileAttributes.Archive | FileAttributes.Device | FileAttributes.Normal |
                                         FileAttributes.Temporary | FileAttributes.SparseFile |
                                         FileAttributes.ReparsePoint | FileAttributes.Compressed |
                                         FileAttributes.Offline | FileAttributes.NotContentIndexed |
                                         FileAttributes.Encrypted);
            }
            else
            {
                var attributes1 = fileInfo;
                attributes1.Attributes = attributes1.Attributes | FileAttributes.ReadOnly;
            }
        }

        /// <summary>
        ///     将流读取到缓冲区中
        /// </summary>
        /// <param name="stream">原始流</param>
        public static byte[] StreamToBytes(Stream stream)
        {
            byte[] numArray;
            try
            {
                try
                {
                    var numArray1 = new byte[stream.Length];
                    stream.Read(numArray1, 0, Convert.ToInt32(stream.Length));
                    numArray = numArray1;
                }
                catch (IOException oException)
                {
                    throw oException;
                }
            }
            finally
            {
                stream.Close();
            }

            return numArray;
        }

        /// <summary>
        ///     将 Stream 写入文件
        /// </summary>
        public static void StreamToFile(Stream stream, string fileName)
        {
            CreateDirectoryIfMissing(fileName);
            var numArray = new byte[stream.Length];
            stream.Read(numArray, 0, numArray.Length);
            stream.Seek(0L, SeekOrigin.Begin);
            var fileStream = new FileStream(fileName, FileMode.Create);
            var binaryWriter = new BinaryWriter(fileStream);
            binaryWriter.Write(numArray);
            binaryWriter.Close();
            fileStream.Close();
        }

        public static string ReadFile(string path, Encoding encoding)
        {
            string result;
            try
            {
                return File.ReadAllText(GetAbsPath(path), encoding);
            }
            catch (Exception ex)
            {
                result = string.Empty;
            }

            return result;
        }

        public static string ReadFile(string path)
        {
            return ReadFile(GetAbsPath(path), Encoding.Default);
        }

        /// <summary>
        ///     当文件不存在时写入
        /// </summary>
        /// <param name="path"></param>
        /// <param name="text"></param>
        public static void WriteFileIfNotExists(string path, string text)
        {
            if (!IsFileExists(path)) WriteFile(path, text, false, Encoding.Default);
        }

        public static bool WriteFile(string path, List<string> content, bool isApped = false, Encoding encoding = null)
        {
            return WriteFile(path, string.Join("\r\n", content), isApped, encoding);
        }

        public static void WriteFile(string path, IEnumerable<string> lines, bool append, Encoding encoding = null)
        {
            WriteFile(path, string.Join("\r\n", lines), append, encoding);
        }

        public static bool WriteFile(string path, string content, bool isApped = false, Encoding encoding = null)
        {
            bool result;
            if (encoding == null) encoding = Encoding.UTF8;
            path = GetAbsPath(path);
            CreateDirectoryIfMissing(path);
            try
            {
                if (isApped)
                    File.AppendAllText(path, content + "\r\n", encoding);
                else
                    File.WriteAllText(path, content, encoding);

                result = true;
            }
            catch (Exception ex)
            {
                return ex.ToString() == "xx";
                result = false;
            }

            return result;
        }

        /// <summary>
        ///     显示对放框，载入文件内容
        /// </summary>
        /// <returns></returns>
        public static string GetFileText()
        {
            return GetFileText(Encoding.Default);
        }

        /// <summary>
        ///     复制剪贴板内容
        /// </summary>
        /// <returns></returns>
        public static string ClipboardCopy()
        {
            var data = string.Empty;
            var dataObject = Clipboard.GetDataObject();
            if (dataObject != null && dataObject.GetDataPresent(DataFormats.Text))
                data = (string)dataObject.GetData(DataFormats.Text);
            return data;
        }

        /// <summary>
        ///     带编码导入文件
        /// </summary>
        /// <param name="encoding"></param>
        /// <returns></returns>
        public static string GetFileText(Encoding encoding)
        {
            if (encoding == null) encoding = Encoding.Default;

            var fileName = Utility.AskForOpenFile("选择文件", @"txt files (*.txt)|*.txt|all files (*.*)|*.*");

            string result;

            if (!fileName.IsNullOrEmpty())
            {
                var text = ReadFile(fileName, encoding);
                result = text;
            }
            else
            {
                result = null;
            }

            return result;
        }

        public static List<string> GetFileList(Encoding encoding = null)
        {
            if (encoding == null) encoding = Encoding.Default;

            var fileName = Utility.AskForOpenFile("选择文件", @"txt files (*.txt)|*.txt|all files (*.*)|*.*");

            var result = new List<string>();

            if (!fileName.IsNullOrEmpty()) result = ReadLines(fileName, encoding);

            return result;
        }


        #region 把字节写入文件

        /// <summary>
        ///     把字节写入文件
        /// </summary>
        /// <param name="path"></param>
        /// <param name="bytes"></param>
        public static void WriteFile(string path, byte[] bytes)
        {
            path = GetAbsPath(path);
            CreateDirectoryIfMissing(path);
            File.WriteAllBytes(path, bytes);
        }

        #endregion


        /// <summary>
        ///     获取所有文件
        /// </summary>
        /// <returns></returns>
        public Hashtable GetAllFies(string dir)
        {
            var filesList = new Hashtable();
            var fileDire = new DirectoryInfo(dir);
            if (!fileDire.Exists) throw new FileNotFoundException("目录:" + fileDire.FullName + "没有找到!");

            GetAllDirFiles(fileDire, filesList);
            GetAllDirsFiles(fileDire.GetDirectories(), filesList);
            return filesList;
        }

        /// <summary>
        ///     获取一个文件夹下的所有文件夹里的文件
        /// </summary>
        /// <param name="dirs"></param>
        /// <param name="filesList"></param>
        public void GetAllDirsFiles(IEnumerable<DirectoryInfo> dirs, Hashtable filesList)
        {
            foreach (var dir in dirs)
            {
                foreach (var file in dir.GetFiles("*.*")) filesList.Add(file.FullName, file.LastWriteTime);
                GetAllDirsFiles(dir.GetDirectories(), filesList);
            }
        }

        /// <summary>
        ///     获取一个文件夹下的文件
        /// </summary>
        /// <param name="dir">目录名称</param>
        /// <param name="filesList">文件列表HastTable</param>
        public static void GetAllDirFiles(DirectoryInfo dir, Hashtable filesList)
        {
            foreach (var file in dir.GetFiles("*.*")) filesList.Add(file.FullName, file.LastWriteTime);
        }
    }
}