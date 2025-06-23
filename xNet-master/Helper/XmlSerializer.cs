using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;

namespace xNet.Helper
{
    public class XmlSerializer
    {
        public static T Deserialize<T>(string xml)
        {
            T t;
            var dataContractSerializer = new DataContractSerializer(typeof(T));
            var memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
            try
            {
                memoryStream.Position = 0;
                t = (T)dataContractSerializer.ReadObject(memoryStream);
            }
            finally
            {
                if (memoryStream != null)
                {
                    ((IDisposable)memoryStream).Dispose();
                }
            }
            return t;
        }

        public static string Serialize<T>(T obj)
        {
            string str;
            var dataContractSerializer = new DataContractSerializer(typeof(T));
            var memoryStream = new MemoryStream();
            try
            {
                dataContractSerializer.WriteObject(memoryStream, obj);
                str = Encoding.UTF8.GetString(memoryStream.ToArray());
            }
            finally
            {
                if (memoryStream != null)
                {
                    ((IDisposable)memoryStream).Dispose();
                }
            }
            return str;
        }
    }
}
