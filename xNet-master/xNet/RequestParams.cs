using System;
using System.Collections.Generic;
using xNet.Extensions;

namespace xNet
{
    /// <summary>
    ///     请求参数
    /// </summary>
    public class RequestParams : List<KeyValuePair<string, string>>
    {
        public object this[string paramName]
        {
            set
            { 
                if (paramName == null)
                {
                    throw new ArgumentNullException(nameof(paramName));
                }

                if (paramName.Length == 0)
                {
                    throw ExceptionHelper.EmptyString("paramName");
                }
                var str = value?.ToString() ?? string.Empty;
                 Remove(paramName);
                Add(new KeyValuePair<string, string>(paramName, str));
            }
        }

        public void Remove(string key)
        {
            KeyValuePair<string, string> old = new KeyValuePair<string, string>();

            foreach (KeyValuePair<string, string> item in this)
            {
                if (key.Equals(item.Key))//检查重复的给值
                {
                    old = item;
                    break;
                }
            }
            if (!old.Key.IsNullOrEmpty()) Remove(old);
        }
    }
}