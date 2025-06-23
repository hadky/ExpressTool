using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using xNet.Extensions;

namespace xNet.Helper
{
    public static class JsonExt
    {
        public static bool GetBoolean(this JObject jObj, string tag)
        {
            var str = jObj.GetString(tag, "");
            return "true".Equals(str.ToLower());
        }
        public static string GetString(this JObject jObj, string tag)
        {
            return jObj.GetString(tag, null);
        }

        public static string GetString(this JObject jObj, string tag, string defaultValue)
        {
            return jObj?[tag] == null ? defaultValue : (string) jObj[tag];
        }

        public static Int64 GetInt64(this JObject jObj, string tag)
        {
            return jObj.GetInt64(tag, 0);
        }

        public static Int64 GetInt64(this JObject jObj, string tag, long defaultValue)
        {
            var str = jObj.GetString(tag);
            if (str.IsNullOrEmpty() || !str.IsNum())
            {
                return defaultValue;
            }
            else
            {
                return Int64.Parse(str);
            }
        }
        public static Int32 GetInt(this JObject jObj, string tag)
        {
            return jObj.GetInt(tag, 0);
        }

        public static Int32 GetInt(this JObject jObj, string tag, int defaultValue)
        {
            var str = jObj.GetString(tag);
            if (str.IsNullOrEmpty() || !str.IsNum())
            {
                return defaultValue;
            }
            else
            {
                return Int32.Parse(str);
            }
        }

        public static float GetFloat(this JObject jObj, string tag)
        {
            if (jObj?[tag] == null) return 0f;
            var r = 0f;
            float.TryParse(jObj[tag].ToString(), out r);
            return r;
        }

        public static double GetDouble(this JObject jObj, string tag)
        {
            return jObj.GetDouble(tag, 0.0);
        }

        public static double GetDouble(this JObject jObj, string tag, double defaultValue)
        {
            if (jObj?[tag] == null) return defaultValue;
            double result;
            try
            {
                result = (double) jObj[tag];
            }
            catch (InvalidCastException e)
            {
                result = Convert.ToDouble(jObj.GetInt(tag));
            }
            catch (ArgumentException e)
            {
                result = Convert.ToDouble(jObj.GetString(tag));
            }
            return result;
        }

        public static double GetStatusDouble(this JObject jObj, string tag)
        {
            double result = 0.0;
            if (jObj?[tag] != null)
            {
                string o = Regex.Replace(GetString(jObj, tag), "(\\.0{1,})", "");
                try
                {
                    result = Convert.ToDouble(o);
                }
                catch (InvalidCastException e)
                {
                    result = Convert.ToDouble(Convert.ToInt64(o));
                }
            }
            return result;
        }

        public static JObject GetJObject(this JObject jObj, string tag)
        {
            if (jObj?[tag] == null) return null;
            return (JObject) jObj[tag];
        }

        public static JArray GetJArray(this JObject jObj, string tag)
        {
            if (jObj?[tag] == null) return null;
            return (JArray)jObj[tag];
        }

        public static List<T> JArrayToList<T>(this JObject jObj, string tag)
        {
            var result = new List<T>();
            var array = GetJArray(jObj, tag);
            if (array != null)
            {
                foreach (JToken token in array)
                {
                    var item = (T)Convert.ChangeType(token.ToString(), typeof(T));
                    result.Add(item);
                }
            }
            return result;
        }
    }
}
