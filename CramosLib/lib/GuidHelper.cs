using SequentialGuid;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public static class GuidHelper
    {
        private static long index = Cramos.RealNow().Ticks;

        public static Guid Sequential() => (index++).ToGuid(); // SequentialGuidGenerator.Instance.NewGuid();

         
        public static Guid ToGuid(this long value)
        {
            byte[] guidData = new byte[16];
            Array.Copy(BitConverter.GetBytes(value), guidData, 8);
            return new Guid(guidData);
        }

        public static long ToLong(this Guid guid)
        {
            try
            {
                if (BitConverter.ToInt64(guid.ToByteArray(), 8) != 0)
                    throw new OverflowException("Value was either too large or too small for an Int64.");

                return BitConverter.ToInt64(guid.ToByteArray(), 0);
            } catch (Exception e)
            {
                Log.error("GUID", "Error converting (" + e.Message + ")");
            }

            return 0;
        }

        public static Guid Parse(string pC)
        {
            return Guid.Parse(pC);
        }
        public static bool isEmpty(this Guid pG)
        {
            return pG== Guid.Empty;
        }

    }
}
