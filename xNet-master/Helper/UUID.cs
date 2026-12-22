using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using xNet.Extensions;

namespace xNet.Helper
{
    // ... using 和 namespace 保持不变 ...

    public class UUID
    {
        private static readonly Random rand = new Random();

        public UUID(long mostSigBits, long leastSigBits)
        {
            MostSignificantBits = (ulong)mostSigBits;
            LeastSignificantBits = (ulong)leastSigBits;
        }

        public UUID(ulong mostSigBits, ulong leastSigBits)
        {
            MostSignificantBits = mostSigBits;
            LeastSignificantBits = leastSigBits;
        }

        private UUID(byte[] data)
        {
            ulong msb = 0;
            ulong lsb = 0;
            for (int i = 0; i < 8; i++)
                msb = (msb << 8) | data[i];
            for (int i = 8; i < 16; i++)
                lsb = (lsb << 8) | data[i];
            this.MostSignificantBits = msb;
            this.LeastSignificantBits = lsb;
        }

        // 生成标准的 UUID v4
        public static UUID RandomUUID()
        {
            byte[] data = new byte[16];
            rand.NextBytes(data);

            // 设置 version 为 4
            data[6] = (byte)((data[6] & 0x0F) | 0x40);
            // 设置 variant 为 10xx
            data[8] = (byte)((data[8] & 0x3F) | 0x80);

            return new UUID(data);
        }

        public static UUID NameUUIDFromBytes(byte[] name)
        {
            throw new NotImplementedException("NameUUIDFromBytes isn't implemented");
            // 见你的注释
        }

        // 严格解析 UUID 字符串
        public static UUID FromString(string name)
        {
            var parts = name.Split('-');
            if (parts.Length != 5)
                throw new FormatException("Invalid UUID string");

            ulong msb = (ulong.Parse(parts[0], System.Globalization.NumberStyles.HexNumber) << 32)
                      | (ulong.Parse(parts[1], System.Globalization.NumberStyles.HexNumber) << 16)
                      | ulong.Parse(parts[2], System.Globalization.NumberStyles.HexNumber);

            ulong lsb = (ulong.Parse(parts[3], System.Globalization.NumberStyles.HexNumber) << 48)
                      | ulong.Parse(parts[4], System.Globalization.NumberStyles.HexNumber);

            return new UUID(msb, lsb);
        }

        public ulong LeastSignificantBits { get; private set; }
        public ulong MostSignificantBits { get; private set; }

        public int Version => (int)((MostSignificantBits >> 12) & 0xF);

        public int Variant => (int)((LeastSignificantBits >> 62) & 0x3);

        public long GetTimestamp()
        {
            if (Version != 1) throw new NotSupportedException("GetTimestamp() is only available for type 1 UUID (time-based)");
            return (long)((this.MostSignificantBits >> 32) & 0xFFFFFFFFL);
        }

        public long GetClockSequence()
        {
            if (Version != 1)
                throw new NotSupportedException("GetClockSequence() is only available for type 1 UUID (time-based)");
            return (long)((LeastSignificantBits >> 48) & 0x3FFFL);
        }

        public long GetNode()
        {
            if (Version != 1)
                throw new NotSupportedException("GetNode() is only available for type 1 UUID (time-based)");
            return (long)(this.LeastSignificantBits & 0xFFFFFFFFFFFFL);
        }

        public override string ToString()
        {
            return string.Format("{0:X8}-{1:X4}-{2:X4}-{3:X4}-{4:X12}",
                (MostSignificantBits >> 32) & 0xFFFFFFFF,
                (MostSignificantBits >> 16) & 0xFFFF,
                MostSignificantBits & 0xFFFF,
                (LeastSignificantBits >> 48) & 0xFFFF,
                LeastSignificantBits & 0xFFFFFFFFFFFF);
        }

        public override bool Equals(object obj)
        {
            if (obj is UUID tmpObj)
            {
                return tmpObj.LeastSignificantBits == this.LeastSignificantBits &&
                       tmpObj.MostSignificantBits == this.MostSignificantBits;
            }
            return false;
        }

        public override int GetHashCode()
        {
            ulong hilo = MostSignificantBits ^ LeastSignificantBits;
            return ((int)(hilo >> 32)) ^ (int)hilo;
        }
    }

    // 扩展方法：Random.NextLong()
    public static class RandomExtensions
    {
        public static long NextLong(this Random rand)
        {
            byte[] buf = new byte[8];
            rand.NextBytes(buf);
            return BitConverter.ToInt64(buf, 0);
        }
    }

}
