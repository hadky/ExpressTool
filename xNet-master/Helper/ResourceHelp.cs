using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using xNet.Exceptions;
using xNet.Logging;

namespace xNet.Helper
{
    public static class ResourceHelp
    {
        private static readonly Logger Logger;
        private static readonly List<ResourceDir> ResourceDirs;
        private static bool _isDllResourceHandled;

        static ResourceHelp()
        {
            Logger = new Logger();
            ResourceDirs = new List<ResourceDir>
            {
                new ResourceDir(Assembly.GetCallingAssembly(), "XNet.Resource.")
            };
            _isDllResourceHandled = false;
        }

        private static Assembly CurrentDomainAssemblyResolve(object sender, ResolveEventArgs args)
        {
            string[] array = args.Name.Split(',');
            string name = array[0] + ".dll";
            byte[] resource = GetResource(name);
            return resource != null ? Assembly.Load(resource) : null;
        }

        public static void ExtractResource(string dirPath, bool isOverride, params string[] files)
        {
            foreach (var file in files)
            {
                using (Stream resourceStream = Utility.GetResource(file))
                {
                    if (resourceStream == null)
                    {
                        string errorMessage = $"资源 \"{file}\" 不存在";
                        Logger.Error(errorMessage);
                        throw new ErrorException(errorMessage);
                    }

                    string filePath = Path.Combine(dirPath, file);
                    if (!FileUtil.IsFileExists(filePath) || isOverride)
                    {
                        try
                        {
                            byte[] resourceData = new byte[resourceStream.Length];
                            resourceStream.Read(resourceData, 0, resourceData.Length); 
                            Function.IgnoreException(() => File.Delete(filePath), 0, null, true);
                            File.WriteAllBytes(filePath, resourceData);
                        }
                        catch (Exception ex)
                        {
                            Logger.Error($"提取资源 \"{file}\" 失败: {ex.Message}");
                            throw;
                        }
                    }
                }
            }
        }

        public static void ExtractResourceToCurrentFolder(bool isOverride, params string[] files)
        {
            ExtractResource(FileUtil.GetAbsPath("."), isOverride, files);
        }

        public static void ExtractResourceToSystemFolder(bool isOverride, params string[] files)
        {
            ExtractResource(Environment.GetFolderPath(Environment.SpecialFolder.Windows), isOverride, files);
        }

        private static Assembly LoadAssembly(Stream stream)
        {
            return Assembly.Load(FileUtil.ReadStream(stream));
        }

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
            string dllName = assembly.GetName().Name;

            using (Stream manifestResourceStream = assembly.GetManifestResourceStream($"{dllName}.{name}"))
            {
                if (manifestResourceStream != null)
                {
                    var resourceData = new byte[manifestResourceStream.Length];
                    manifestResourceStream.Read(resourceData, 0, resourceData.Length);
                    return resourceData;
                }
            }

            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), name);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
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

            public Assembly Assembly { get; private set; }
            public string Prefix { get; private set; }

            private void MakeResourceInfo(Assembly assembly, string prefix)
            {
                Assembly = assembly;
                Prefix = prefix;
                if (!Prefix.EndsWith("."))
                {
                    throw new InvalidOperationException("prefix 必须以 . 结尾");
                }
            }
        }
    }
}
