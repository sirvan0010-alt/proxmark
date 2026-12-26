using System;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public readonly record struct ChecksumDetection(bool XorMatches, bool LrcMatches)
    {
        public bool Any => XorMatches || LrcMatches;
        public bool Ambiguous => XorMatches && LrcMatches;
        public ChecksumType Primary => XorMatches ? ChecksumType.Xor :
            LrcMatches ? ChecksumType.Lrc : ChecksumType.None;
    }

    /// <summary>
    /// Detects generic XOR/LRC byte relations and ISO14443-A anticollision BCC.
    /// A generic XOR/LRC match is not proof that a protocol uses that checksum.
    /// </summary>
    public sealed class ChecksumAnalyzer
    {
        public ChecksumType DetectChecksumType(byte[]? uid) => Detect(uid).Primary;

        public ChecksumDetection Detect(byte[]? uid) =>
            uid is null ? default : Detect(uid.AsSpan());

        public ChecksumDetection Detect(ReadOnlySpan<byte> data)
        {
            if (data.Length < 2) return default;

            byte xor = 0;
            int sum = 0;
            for (int i = 0; i < data.Length - 1; i++)
            {
                xor ^= data[i];
                sum += data[i];
            }

            byte last = data[^1];
            return new ChecksumDetection(xor == last, unchecked((byte)(-sum)) == last);
        }

        public byte[]? RecalculateChecksum(byte[]? dataWithoutChecksum, ChecksumType type)
        {
            if (dataWithoutChecksum is null || dataWithoutChecksum.Length == 0)
                return null;
            if (type is not (ChecksumType.Xor or ChecksumType.Lrc))
                return null;

            byte checksum = 0;
            int sum = 0;
            for (int i = 0; i < dataWithoutChecksum.Length; i++)
            {
                checksum ^= dataWithoutChecksum[i];
                sum += dataWithoutChecksum[i];
            }

            var result = new byte[dataWithoutChecksum.Length + 1];
            Buffer.BlockCopy(dataWithoutChecksum, 0, result, 0, dataWithoutChecksum.Length);
            result[^1] = type == ChecksumType.Xor ? checksum : unchecked((byte)(-sum));
            return result;
        }

        public bool ValidateIso14443aBcc(byte[]? anticollisionData, int uidLength)
        {
            int expectedLength = GetAnticollisionDataLength(uidLength);
            if (expectedLength < 0 || anticollisionData is null || anticollisionData.Length != expectedLength)
                return false;

            for (int offset = 0; offset < expectedLength; offset += 5)
            {
                byte bcc = 0;
                for (int i = 0; i < 4; i++) bcc ^= anticollisionData[offset + i];
                if (bcc != anticollisionData[offset + 4]) return false;
            }
            return true;
        }

        public bool ValidateIso14443aCascadeTags(byte[]? anticollisionData, int uidLength)
        {
            int expectedLength = GetAnticollisionDataLength(uidLength);
            if (expectedLength < 0 || anticollisionData is null || anticollisionData.Length != expectedLength)
                return false;

            return uidLength switch
            {
                4 => anticollisionData[0] != 0x88,
                7 => anticollisionData[0] == 0x88 && anticollisionData[5] != 0x88,
                10 => anticollisionData[0] == 0x88 &&
                      anticollisionData[5] == 0x88 &&
                      anticollisionData[10] != 0x88,
                _ => false
            };
        }

        public bool ValidateIso14443aAnticollisionData(byte[]? anticollisionData, int uidLength) =>
            ValidateIso14443aBcc(anticollisionData, uidLength) &&
            ValidateIso14443aCascadeTags(anticollisionData, uidLength);

        private static int GetAnticollisionDataLength(int uidLength) => uidLength switch
        {
            4 => 5,
            7 => 10,
            10 => 15,
            _ => -1
        };
    }
}