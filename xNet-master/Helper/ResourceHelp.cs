using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using xNet.Exceptions;
using xNet.Logging;

namespace xNet.Helper
{
    public static class ResourceHelp
    {
        private static readonly Logger Logger;
        /// <summary>
        /// 资源列表
        /// </summary>
        private static readonly List<ResourceDir> ResourceDirs;

        /// <summary>
        /// 是否Dll资源
        /// </summary>
        private static bool _isDllResourceHandled;

        static ResourceHelp()
        {
            Logger = new Logger();
            var resourceDirs = new List<ResourceDir>
            {
                new ResourceDir(Assembly.GetCallingAssembly(), "XNet.Resource.")
            };
            ResourceDirs = resourceDirs;
            _isDllResourceHandled = false;
        }

        /// <summary>
        /// 解析失败时
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        private static Assembly CurrentDomainAssemblyResolve(object sender, ResolveEventArgs args)
        {
            string[] array = args.Name.Split(new[]
            {
                ','
            });
            string name = array[0] + ".dll";
            byte[] resource = GetResource(name);
            Assembly result;
            if (resource != null)
            {
                Assembly assembly = Assembly.Load(resource);
                result = assembly;
            }
            else
            {
                result = null;
            }
            return result;
        }

        /// <summary>
        ///     释放资源
        /// </summary>
        /// <param name="dirPath"></param>
        /// <param name="isOverride">覆盖</param>
        /// <param name="files"></param>
        public static void ExtractResource(string dirPath, bool isOverride, params string[] files)
        {
            string[] strArrays = files;
            foreach (var str in strArrays)
            {
                Stream resourceStream = Utility.GetResource(str);
                try
                {
                    if (resourceStream == null)
                    {
                        string str1 = $"资源\"{str}\"不存在";
                        Logger.Error(str1, new object[0]);
                        throw new ErrorException(str1);
                    }
                    string str2 = string.Concat(dirPath, "/", str);
                    if ((!FileUtil.IsFileExists(str2) || isOverride))
                    {
                        var numArray = new byte[resourceStream.Length];
                        resourceStream.Read(numArray, 0, numArray.Length);
                        Function.IgnoreException(() => File.Delete(str2), 0, null, true);
                        File.WriteAllBytes(str2, numArray);
                    }
                }
                finally
                {
                    ((IDisposable) resourceStream)?.Dispose();
                }
            }
        }

        /// <summary>
        ///     解压资源文件里的文件到当前文件
        /// </summary>
        /// <param name="isOverride">是否覆盖</param>
        /// <param name="files"></param>
        public static void ExtractResourceToCurrentFolder(bool isOverride, params string[] files)
        {
            ExtractResource(FileUtil.GetAbsPath("."), isOverride, files);
        }

        /// <summary>
        /// 解压资源到系统目录 
        /// </summary>
        /// <param name="isOverride"></param>
        /// <param name="files"></param>
        public static void ExtractResourceToSystemFolder(bool isOverride, params string[] files)
        {
            ExtractResource(Environment.GetFolderPath(Environment.SpecialFolder.Windows), isOverride, files);
        }
        /// <summary>
        /// 加载流里的程序集
        /// </summary>
        /// <param name="stream"></param>
        /// <returns></returns>
        private static Assembly LoadAssembly(Stream stream)
        {
            return Assembly.Load(FileUtil.ReadStream(stream));
        }
        /// <summary>
        /// 当缺少程序集引用时,从资源里加载
        /// </summary>
        /// <param name="dirs"></param>
        public static void SetHandlerForDllResource(params ResourceDir[] dirs)
        {
            lock (ResourceDirs)
            {
                ResourceDirs.AddRange(dirs);
                if (_isDllResourceHandled) return;
                AppDomain.CurrentDomain.AssemblyResolve += CurrentDomainAssemblyResolve;
                _isDllResourceHandled = true;
            }
        }

        private static byte[] GetResource(string name)
        {
            StackFrame[] frames = (new StackTrace()).GetFrames();
            Assembly assembly = frames[1].GetMethod().Module.Assembly;
            string dllname = assembly.GetName().Name;
            byte[] result;
            using (Stream manifestResourceStream = assembly.GetManifestResourceStream(string.Concat(new[] { dllname, ".", name })))
            {
                if (manifestResourceStream != null)
                {
                    var array = new byte[manifestResourceStream.Length];
                    manifestResourceStream.Read(array, 0, array.Length);
                    result = array;
                    return result;
                }
            }
            string path = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "/" + name;
            if (File.Exists(path))
            {
                result = File.ReadAllBytes(path);
            }
            else
            {
                result = null;
            }
            return result;
        }

        public class ResourceDir
        {
            public ResourceDir(Assembly assembly, string prefix)
            {
                MakeResourceInfo(assembly, prefix);
            }

            public ResourceDir(string prefix)
            {
                MakeResourceInfo(Assembly.GetEntryAssembly(), prefix);
            }

            //程序集
            public Assembly Assembly { get; private set; }

            public string Prefix { get; private set; }

            private void MakeResourceInfo(Assembly assembly, string prefix)
            {
                Assembly = assembly;
                Prefix = prefix;
                if (!Prefix.EndsWith("."))
                {
                    throw new InvalidOperationException("prefix必须以 . 结尾");
                }
            }
        }
    }
}
