using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace xNet.Helper
{
    [Serializable]
    public class xDictionary : Dictionary<string, string>
    {
        private readonly object _lockobject = new object();

        public xDictionary()
        {
        }

        protected xDictionary(SerializationInfo info, StreamingContext context) : base(info, context)
        {
        }


        public new void Add(string name, string value)
        {
            lock (_lockobject)
            {
                if (!ContainsKey(name))
                {
                    base.Add(name, value);
                }
                else
                {
                    base[name] = value;
                }
            }
        }
    }
}