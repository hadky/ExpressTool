using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

namespace xNet.Helper
{
    /// <summary>
    /// 序列化帮助类
    /// </summary>
    public class XSerializable
    {
        /// <summary>
        /// 将字节数组反序列化为对象
        /// </summary>
        /// <param name="bytes">字节数组</param>
        /// <returns>反序列化后的对象</returns>
        public static object BytesToObject(byte[] bytes)
        {
            object result;
            using (var memoryStream = new MemoryStream(Unzip(bytes))) // 解压字节数组
            {
                IFormatter formatter = new BinaryFormatter(); // 创建二进制格式化器
                result = formatter.Deserialize(memoryStream); // 反序列化
            }
            return result; // 返回反序列化后的对象
        }

        /// <summary>
        /// 将对象序列化为字节数组
        /// </summary>
        /// <param name="obj">要序列化的对象</param>
        /// <returns>序列化后的字节数组</returns>
        public static byte[] ObjectToBytes(object obj)
        {
            if (obj == null)
            {
                return new byte[0]; // 如果对象为 null，返回空字节数组
            }

            byte[] result;
            using (var memoryStream = new MemoryStream()) // 创建内存流
            {
                IFormatter formatter = new BinaryFormatter(); // 创建二进制格式化器
                formatter.Serialize(memoryStream, obj); // 序列化对象
                byte[] buffer = memoryStream.GetBuffer(); // 获取字节数组
                result = Zip(buffer); // 压缩字节数组
            }
            return result; // 返回序列化后的字节数组
        }

        /// <summary>
        /// 使用 GZip 压缩字节数组
        /// </summary>
        /// <param name="buffer">要压缩的字节数组</param>
        /// <returns>压缩后的字节数组</returns>
        public static byte[] Zip(byte[] buffer)
        {
            using (var memoryStream = new MemoryStream()) // 创建内存流
            using (var gZipStream = new GZipStream(memoryStream, CompressionMode.Compress, true)) // 创建 GZip 流
            {
                gZipStream.Write(buffer, 0, buffer.Length); // 写入字节数组
                return memoryStream.ToArray(); // 返回压缩后的字节数组
            } 
        }

        /// <summary>
        /// 解压 GZip 压缩的字节数组
        /// </summary>
        /// <param name="buffer">压缩的字节数组</param>
        /// <returns>解压后的字节数组</returns>
        public static byte[] Unzip(byte[] buffer)
        {
            byte[] result;
            try
            {
                using (var memoryStream = new MemoryStream(buffer)) // 创建内存流
                using (var gZipStream = new GZipStream(memoryStream, CompressionMode.Decompress)) // 创建 GZip 流
                using (var memoryStream2 = new MemoryStream()) // 创建用于存储解压数据的内存流
                {
                    var array = new byte[1024]; // 缓冲区
                    int num;
                    while ((num = gZipStream.Read(array, 0, array.Length)) > 0) // 读取解压数据
                    {
                        memoryStream2.Write(array, 0, num); // 写入解压数据
                    }
                    result = memoryStream2.ToArray(); // 获取解压后的字节数组
                }
            }
            catch
            {
                result = new byte[0]; // 如果发生异常，返回空字节数组
            }
            return result; // 返回解压后的字节数组
        }

        /// <summary>
        /// 克隆对象
        /// </summary>
        /// <typeparam name="Type">目标对象类型</typeparam>
        /// <param name="obj">要克隆的对象</param>
        /// <returns>克隆后的对象</returns>
        public static Type CloneObjectByMs<Type>(object obj)
        {
            return (Type)BytesToObject(ObjectToBytes(obj)); // 先序列化再反序列化以实现克隆
        }
    }
}
