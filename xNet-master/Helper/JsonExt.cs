using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using xNet.Extensions;

namespace xNet.Helper
{
    public static class JsonExt
    {
        /// <summary>
        /// 从 JObject 中获取布尔值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>布尔值</returns>
        public static bool GetBoolean(this JObject jObj, string tag)
        {
            var str = jObj.GetString(tag, "");
            return "true".Equals(str.ToLower());
        }

        /// <summary>
        /// 从 JObject 中获取字符串值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>字符串值</returns>
        public static string GetString(this JObject jObj, string tag)
        {
            return jObj.GetString(tag, null);
        }

        /// <summary>
        /// 从 JObject 中获取字符串值，提供默认值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>字符串值</returns>
        public static string GetString(this JObject jObj, string tag, string defaultValue)
        {
            return jObj?[tag] == null ? defaultValue : (string)jObj[tag];
        }

        /// <summary>
        /// 从 JObject 中获取 Int64 值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>Int64 值</returns>
        public static Int64 GetInt64(this JObject jObj, string tag)
        {
            return jObj.GetInt64(tag, 0);
        }

        /// <summary>
        /// 从 JObject 中获取 Int64 值，提供默认值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>Int64 值</returns>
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

        /// <summary>
        /// 从 JObject 中获取 Int32 值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>Int32 值</returns>
        public static Int32 GetInt(this JObject jObj, string tag)
        {
            return jObj.GetInt(tag, 0);
        }

        /// <summary>
        /// 从 JObject 中获取 Int32 值，提供默认值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>Int32 值</returns>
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

        /// <summary>
        /// 从 JObject 中获取 float 值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>float 值</returns>
        public static float GetFloat(this JObject jObj, string tag)
        {
            if (jObj?[tag] == null) return 0f;
            float r = 0f;
            float.TryParse(jObj[tag].ToString(), out r);
            return r;
        }

        /// <summary>
        /// 从 JObject 中获取 double 值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>double 值</returns>
        public static double GetDouble(this JObject jObj, string tag)
        {
            return jObj.GetDouble(tag, 0.0);
        }

        /// <summary>
        /// 从 JObject 中获取 double 值，提供默认值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>double 值</returns>
        public static double GetDouble(this JObject jObj, string tag, double defaultValue)
        {
            if (jObj?[tag] == null) return defaultValue;
            double result;
            try
            {
                result = (double)jObj[tag];
            }
            catch (InvalidCastException)
            {
                result = Convert.ToDouble(jObj.GetInt(tag));
            }
            catch (ArgumentException)
            {
                result = Convert.ToDouble(jObj.GetString(tag));
            }
            return result;
        }

        /// <summary>
        /// 从 JObject 中获取状态值的 double 值。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>double 值</returns>
        public static double GetStatusDouble(this JObject jObj, string tag)
        {
            double result = 0.0;
            if (jObj?[tag] != null)
            {
                string o = Regex.Replace(GetString(jObj, tag), "(\\.0{1,})", ""); // 去掉小数点后多余的零
                try
                {
                    result = Convert.ToDouble(o);
                }
                catch (InvalidCastException)
                {
                    result = Convert.ToDouble(Convert.ToInt64(o));
                }
            }
            return result;
        }

        /// <summary>
        /// 从 JObject 中获取子 JObject。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>子 JObject</returns>
        public static JObject GetJObject(this JObject jObj, string tag)
        {
            if (jObj?[tag] == null) return null;
            return (JObject)jObj[tag];
        }

        /// <summary>
        /// 从 JObject 中获取 JArray。
        /// </summary>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>JArray</returns>
        public static JArray GetJArray(this JObject jObj, string tag)
        {
            if (jObj?[tag] == null) return null;
            return (JArray)jObj[tag];
        }

        /// <summary>
        /// 将 JArray 转换为 List<T>。
        /// </summary>
        /// <typeparam name="T">目标类型</typeparam>
        /// <param name="jObj">JObject 实例</param>
        /// <param name="tag">要获取的属性名</param>
        /// <returns>List<T></returns>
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
