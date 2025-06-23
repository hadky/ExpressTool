using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using xNet.Extensions;
using xNet.Logging;

namespace xNet.Ocrs.OcrProviders
{
    public class AntiOcr23 : IOcr
    {
        /// <summary>
        ///     识别错误的码
        /// </summary>
        public static HashSet<string> ErrormdeCode = new HashSet<string>();

        private readonly int index;

        public AntiOcr23(string cdspath, string cdspass)
        {
            index = LoadCdsFromFile(cdspath, cdspass);
            if (index == -1)
            {
                Logger.Default.Error($"AntiVcOcr加载: {cdspath} 失败");
                throw new Exception($"AntiVcOcr加载: {cdspath} 失败");
            }
            Initialized = true;
        }

        public string DoOcr(byte[] imageBytes, out string id)
        {
            id = "0";
            try
            {
                var md5 = imageBytes.GetMd5();
                if (ErrormdeCode.Contains(md5))
                {
                    return string.Empty;
                }
                if (index >= 0)
                {
                    var result = new StringBuilder("\0", 256);

                    if (GetVcodeFromBuffer(index, imageBytes, imageBytes.Length, result))
                    {
                        return result.ToString();
                    }
                }
            }
            catch
            {
                return string.Empty;
            }

            return string.Empty;
        }

        public void ReportError(string id)
        {
        }

        public bool Initialized { get; }

        [DllImport("AntiVC2.3.dll")]
        private static extern int LoadCdsFromFile(string filePath, string Password);

        [DllImport("AntiVC2.3.dll")]
        private static extern int LoadCdsFromFile(string filePath);


        [DllImport("AntiVC2.3.dll")]
        private static extern int LoadCdsFromBuffer(byte[] fileBuffer, int fileBufLen, string password);

        [DllImport("AntiVC2.3.dll")]
        private static extern bool GetVcodeFromFile(int cdsFileIndex, string filePath, StringBuilder vcode);

        [DllImport("AntiVC2.3.dll")]
        private static extern bool GetVcodeFromBuffer(int cdsFileIndex, byte[] fileBuffer, int imgBufLen,
            StringBuilder vcode);

        [DllImport("AntiVC2.3.dll")]
        private static extern bool GetVcodeFromURL(int cdsFileIndex, string imgUrl, StringBuilder vcode);

        [DllImport("urlmon.dll", EntryPoint = "URLDownloadToFileA")]
        private static extern int URLDownloadToFile(int pCaller, string szUrl, string szFileName, int dwReserved,
            int lpfnCb);
    }
}