using System;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public sealed class ChecksumAnalyzer
    {
        public ChecksumType DetectChecksumType(byte[] uid)
        {
            if (uid is null || uid.Length < 2) return ChecksumType.None;

            byte xor = 0;
            for (int i = 0; i < uid.Length - 1; i++) xor ^= uid[i];
            if (xor == uid[^1]) return ChecksumType.Xor;

            int sum = 0;
            for (int i = 0; i < uid.Length - 1; i++) sum += uid[i];
            if ((byte)(-sum) == uid[^1]) return ChecksumType.Lrc;

            return ChecksumType.None;
        }

        public byte[]? RecalculateChecksum(byte[] uidWithoutChecksum, ChecksumType type)
        {
            if (uidWithoutChecksum is null || uidWithoutChecksum.Length == 0) return null;

            byte cs;
            switch (type)
            {
                case ChecksumType.Xor:
                    cs = 0;
                    for (int i = 0; i < uidWithoutChecksum.Length; i++) cs ^= uidWithoutChecksum[i];
                    break;
                case ChecksumType.Lrc:
                    int sum = 0;
                    for (int i = 0; i < uidWithoutChecksum.Length; i++) sum += uidWithoutChecksum[i];
                    cs = (byte)(-sum);
                    break;
                default:
                    return null;
            }

            var result = new byte[uidWithoutChecksum.Length + 1];
            Buffer.BlockCopy(uidWithoutChecksum, 0, result, 0, uidWithoutChecksum.Length);
            result[^1] = cs;
            return result;
        }

        /// <summary>
        /// Validates the BCC byte in every 5-byte ISO14443-A cascade-level
        /// anticollision block. uidLength is the normalized UID length in bytes
        /// (4, 7 or 10), not the length of the supplied anticollision data.
        /// </summary>
        public bool ValidateIso14443aBcc(byte[]? anticollisionData, int uidLength)
        {
            int expectedLength = GetAnticollisionDataLength(uidLength);
            if (expectedLength < 0 || anticollisionData is null ||
                anticollisionData.Length != expectedLength)
                return false;

            for (int offset = 0; offset < expectedLength; offset += 5)
            {
                byte bcc = 0;
                for (int i = 0; i < 4; i++)
                    bcc ^= anticollisionData[offset + i];

                if (bcc != anticollisionData[offset + 4])
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Validates the cascade-tag placement for concatenated 5-byte
        /// ISO14443-A anticollision blocks. Cascade Tag (0x88) is required
        /// on every non-final cascade level and forbidden on the final level.
        /// </summary>
        public bool ValidateIso14443aCascadeTags(byte[]? anticollisionData, int uidLength)
        {
            int expectedLength = GetAnticollisionDataLength(uidLength);
            if (expectedLength < 0 || anticollisionData is null ||
                anticollisionData.Length != expectedLength)
                return false;

            return uidLength switch
            {
                4 => anticollisionData[0] != 0x88,
                7 => anticollisionData[0] == 0x88 &&
                     anticollisionData[5] != 0x88,
                10 => anticollisionData[0] == 0x88 &&
                      anticollisionData[5] == 0x88 &&
                      anticollisionData[10] != 0x88,
                _ => false
            };
        }

        /// <summary>
        /// Validates both BCC values and cascade-tag placement.
        /// The input is concatenated cascade-level anticollision data, not a UID.
        /// </summary>
        public bool ValidateIso14443aAnticollisionData(byte[]? anticollisionData, int uidLength)
        {
            return ValidateIso14443aBcc(anticollisionData, uidLength) &&
                   ValidateIso14443aCascadeTags(anticollisionData, uidLength);
        }

        private static int GetAnticollisionDataLength(int uidLength) => uidLength switch
        {
            4 => 5,
            7 => 10,
            10 => 15,
            _ => -1
        };
    }
}
