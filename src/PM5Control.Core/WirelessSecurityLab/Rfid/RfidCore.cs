using System;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    internal static class RfidCore
    {
        internal static byte[] Copy(byte[]? value) =>
            value is null || value.Length == 0 ? Array.Empty<byte>() : (byte[])value.Clone();

        internal static byte[] Copy(ReadOnlySpan<byte> value) =>
            value.IsEmpty ? Array.Empty<byte>() : value.ToArray();
    }
}