using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;

namespace xNet.Helper
{
    public class XmlSerializer
    {
        // 从 XML 字符串反序列化为对象
        public static T Deserialize<T>(string xml)
        {
            T t; // 用于存储反序列化后的对象
            var dataContractSerializer = new DataContractSerializer(typeof(T)); // 创建数据契约序列化器
            var memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(xml)); // 将 XML 字符串转换为内存流
            try
            {
                memoryStream.Position = 0; // 重置内存流的位置
                t = (T)dataContractSerializer.ReadObject(memoryStream); // 反序列化
            }
            finally
            {
                // 确保内存流被释放
                memoryStream?.Dispose();
            }
            return t; // 返回反序列化后的对象
        }

        // 将对象序列化为 XML 字符串
        public static string Serialize<T>(T obj)
        {
            string str; // 用于存储序列化后的 XML 字符串
            var dataContractSerializer = new DataContractSerializer(typeof(T)); // 创建数据契约序列化器
            var memoryStream = new MemoryStream(); // 创建内存流
            try
            {
                dataContractSerializer.WriteObject(memoryStream, obj); // 序列化对象
                str = Encoding.UTF8.GetString(memoryStream.ToArray()); // 将内存流转换为字符串
            }
            finally
            {
                // 确保内存流被释放
                memoryStream?.Dispose();
            }
            return str; // 返回序列化后的 XML 字符串
        }
    }
}