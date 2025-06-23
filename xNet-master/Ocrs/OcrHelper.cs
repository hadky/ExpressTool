using System.Collections.Generic;

namespace xNet.Ocrs
{
    public class OcrHelper
    {
        private static readonly Dictionary<int, CodeInfo> _dict;

        static OcrHelper()
        {
            _dict = new Dictionary<int, CodeInfo>();
        }

        public static CodeInfo CreateCodeInfo(string code, string md5)
        {
            CodeInfo codeInfo;
            lock (_dict)
            {
                var count = _dict.Count;
                var codeInfo1 = new CodeInfo(code, md5, count.ToString());
                _dict[count] = codeInfo1;
                codeInfo = codeInfo1;
            }
            return codeInfo;
        }

        public static CodeInfo GetCodeInfo(int id)
        {
            CodeInfo item;
            lock (_dict)
            {
                if (!_dict.ContainsKey(id))
                {
                    item = null;
                }
                else
                {
                    item = _dict[id];
                }
            }
            return item;
        }
    }
}