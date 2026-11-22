using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ArchiveUI.Helpers
{
    public static class DataProcessing
    {
        public static string ByteArrayToString(byte[] ba)
        {
            return BitConverter.ToString(ba).Replace("-", "");
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0)
                throw new ArgumentOutOfRangeException(nameof(bytes));

            string[] units = { "Bytes", "kB", "MB", "GB" };

            decimal size = bytes;
            int unit = 0;

            while (size >= 1000 && unit < units.Length - 1)
            {
                size /= 1000;
                unit++;
            }

            string number = size.ToString(
                unit == 0 ? "0" : "0.##",
                CultureInfo.InvariantCulture
            );

            return $"{number} {(bytes == 1 ? "Byte" : units[unit])}";
        }

        public static bool ContainsUlong(List<byte> bytes, ulong value)
        {
            ReadOnlySpan<byte> span = CollectionsMarshal.AsSpan(bytes);

            for (int i = 0; i <= span.Length - 8; i += 8)
            {
                ReadOnlySpan<byte> slice = span.Slice(i, 8);

                if (BinaryPrimitives.ReadUInt64LittleEndian(slice) == value ||
                    BinaryPrimitives.ReadUInt64BigEndian(slice) == value)
                {
                    return true;
                }
            }

            return false;
        }
    }

}
