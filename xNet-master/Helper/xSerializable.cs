using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;

namespace xNet.Helper
{
    /// <summary>
    /// 序列化Helper
    /// </summary>
    public class XSerializable
    {
        /// <summary>
        ///     微软BytesToObjectByMS 
        /// </summary>
        /// <param name="bytes"></param>
        /// <returns></returns>
        public static object BytesToObject(byte[] bytes)
        {
            object result;
            using (var memoryStream = new MemoryStream(Unzip(bytes)))
            {
                IFormatter formatter = new BinaryFormatter();
                result = formatter.Deserialize(memoryStream);
            }
            return result;
        }

        /// <summary>
        ///     微软ObjectToBytesByMS
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static byte[] ObjectToBytes(object obj)
        {
            if (obj == null)
            {
                return new byte[0];
            }
            byte[] result;
            using (var memoryStream = new MemoryStream())
            {
                IFormatter formatter = new BinaryFormatter();
                formatter.Serialize(memoryStream, obj);
                byte[] buffer = memoryStream.GetBuffer();
                result = Zip(buffer);
            }
            return result;
        }

        /// <summary>
        ///     Zip方式压缩字节
        /// </summary>
        /// <param name="buffer"></param>
        /// <returns></returns>
        public static byte[] Zip(byte[] buffer)
        {
            var memoryStream = new MemoryStream();
            var gZipStream = new GZipStream(memoryStream, CompressionMode.Compress, true);
            gZipStream.Write(buffer, 0, buffer.Length);
            gZipStream.Close();
            memoryStream.Position = 0L;
            var array = new byte[memoryStream.Length];
            memoryStream.Read(array, 0, array.Length);
            memoryStream.Close();
            return array;
        }

        /// <summary>
        ///     解压Zip压缩字节
        /// </summary>
        /// <param name="buffer"></param>
        /// <returns></returns>
        public static byte[] Unzip(byte[] buffer)
        {
            byte[] result;
            try
            {
                var memoryStream = new MemoryStream();
                memoryStream.Write(buffer, 0, buffer.Length);
                memoryStream.Position = 0L;
                var gZipStream = new GZipStream(memoryStream, CompressionMode.Decompress, true);
                var array = new byte[1024];
                var memoryStream2 = new MemoryStream();
                while (true)
                {
                    int num = gZipStream.Read(array, 0, array.Length);
                    if (num == 0)
                    {
                        break;
                    }
                    memoryStream2.Write(array, 0, num);
                }
                gZipStream.Close();
                result = memoryStream2.ToArray();
            }
            catch
            {
                result = new byte[0];
            }
            return result;
        }


        /// <summary>
        ///     克隆对像
        /// </summary>
        /// <typeparam name="Type"></typeparam>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static Type CloneObjectByMs<Type>(object obj)
        {
            return (Type)BytesToObject(ObjectToBytes(obj));
        }
    }
}
