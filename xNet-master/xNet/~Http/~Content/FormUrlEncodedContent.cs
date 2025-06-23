using System;
using System.Collections.Generic;
using System.Text;

namespace xNet
{
   
    public class FormUrlEncodedContent : BytesContent
    {
            public FormUrlEncodedContent(IEnumerable<KeyValuePair<string, string>> content, bool dontEscape = false, Encoding encoding = null)
        {
            #region Проверка параметров

            if (content == null)
            {
                throw new ArgumentNullException("content");
            }

            #endregion

            string queryString = Http.ToPostQueryString(content, dontEscape, encoding);

            _content = Encoding.ASCII.GetBytes(queryString);
            _offset = 0;
            _count = _content.Length; 
            _contentType = "application/x-www-form-urlencoded";
        }
    }
}