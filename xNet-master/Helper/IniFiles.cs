using System.Runtime.InteropServices;
using System.Text;

namespace xNet.Helper
{
    public class IniFiles
    {
        public string path;

        public IniFiles(string INIPath)
        {
            path = INIPath;
        }

        [DllImport("kernel32")]
        private static extern long WritePrivateProfileString(string section, string key, string val, string filePath);

        [DllImport("kernel32")]
        private static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder retVal,
            int size, string filePath);

        public void IniWritevalue(string Section, string Key, string value)
        {
            WritePrivateProfileString(Section, Key, value, path);
        }

        public string IniReadvalue(string Section, string Key)
        {
            var stringBuilder = new StringBuilder(255);
            var privateProfileString = GetPrivateProfileString(Section, Key, "", stringBuilder, 255, path);
            return stringBuilder.ToString();
        }
    }
}