using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Buffers.Binary;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    /// <summary>
    /// Offline raw-byte candidate generator. It does not communicate with hardware
    /// and does not establish that a candidate is a valid ISO14443-A UID.
    /// </summary>
    public sealed class UidGenerator
    {
        public const int MaximumUidLength = 64;
        public const int MaximumCandidateCount = 10000;

        public IEnumerable<UidCandidate> GenerateCandidates(
            byte[] baseUid,
            FuzzingStrategy strategies,
            int maxCandidates = 1000)
        {
            if (baseUid is null) throw new ArgumentNullException(nameof(baseUid));
            if (maxCandidates < 0 || maxCandidates > MaximumCandidateCount)
                throw new ArgumentOutOfRangeException(nameof(maxCandidates),
                    $"Candidate limit must be between 0 and {MaximumCandidateCount}.");
            if ((strategies & ~FuzzingStrategy.All) != 0)
                throw new ArgumentOutOfRangeException(nameof(strategies), "Unknown strategy flags are not supported.");
            if (baseUid.Length > MaximumUidLength)
                throw new ArgumentOutOfRangeException(nameof(baseUid),
                    $"UID byte input cannot exceed {MaximumUidLength} bytes.");
            if (baseUid.Length == 0 || maxCandidates == 0 || strategies == FuzzingStrategy.None)
                return Array.Empty<UidCandidate>();

            // Snapshot caller-owned input. Candidate generation is eager and bounded by
            // the number of unique results accepted below.
            var uid = (byte[])baseUid.Clone();
            var candidates = new List<UidCandidate>(Math.Min(maxCandidates, 256));
            var indexes = new Dictionary<UidCandidate, int>(new UidEqualityComparer());

            void Add(UidCandidate candidate)
            {
                if (indexes.TryGetValue(candidate, out int index))
                {
                    var existing = candidates[index];
                    var sources = existing.Source.Split('+', StringSplitOptions.RemoveEmptyEntries)
                        .ToHashSet(StringComparer.Ordinal);
                    sources.Add(candidate.Source);
                    candidates[index] = existing with { Source = string.Join("+", sources.OrderBy(s => s, StringComparer.Ordinal)) };
                    return;
                }

                if (candidates.Count >= maxCandidates) return;
                indexes.Add(candidate, candidates.Count);
                candidates.Add(candidate);
            }

            void Consume(IEnumerable<UidCandidate> sequence)
            {
                foreach (var candidate in sequence)
                {
                    Add(candidate);
                    if (candidates.Count >= maxCandidates) break;
                }
            }

            if (strategies.HasFlag(FuzzingStrategy.BitFlip) && candidates.Count < maxCandidates)
                Consume(GenerateBitFlips(uid));
            if (strategies.HasFlag(FuzzingStrategy.NibbleByteMutation) && candidates.Count < maxCandidates)
                Consume(GenerateNibbleMutations(uid));
            if (strategies.HasFlag(FuzzingStrategy.IncrementalDecremental) && candidates.Count < maxCandidates)
                Consume(GenerateIncrementalDecremental(uid));
            if (strategies.HasFlag(FuzzingStrategy.PatternBased) && candidates.Count < maxCandidates)
                Consume(GeneratePatternBased(uid));
            if (strategies.HasFlag(FuzzingStrategy.ChecksumBrute) && candidates.Count < maxCandidates)
                Consume(GenerateSuffixByteSweep(uid));
            if (strategies.HasFlag(FuzzingStrategy.ManufacturerPrefix) && candidates.Count < maxCandidates)
                Consume(GeneratePrefixPreserving(uid));

            return candidates;
        }

        private static UidCandidate Candidate(byte[] uid, string source) =>
            new() { Uid = uid, Protocol = "RAW/UNVALIDATED", Source = source };

        private static IEnumerable<UidCandidate> GenerateBitFlips(byte[] uid)
        {
            for (int i = 0; i < uid.Length; i++)
            for (int bit = 0; bit < 8; bit++)
            {
                var mutated = (byte[])uid.Clone();
                mutated[i] ^= (byte)(1 << bit);
                yield return Candidate(mutated, "BitFlip");
            }
        }

        private static IEnumerable<UidCandidate> GenerateNibbleMutations(byte[] uid)
        {
            for (int i = 0; i < uid.Length; i++)
            {
                for (int nibble = 0; nibble < 16; nibble++)
                {
                    byte highValue = (byte)((uid[i] & 0x0F) | (nibble << 4));
                    if (highValue != uid[i])
                    {
                        var high = (byte[])uid.Clone();
                        high[i] = highValue;
                        yield return Candidate(high, "Nibble");
                    }

                    byte lowValue = (byte)((uid[i] & 0xF0) | nibble);
                    if (lowValue != uid[i])
                    {
                        var low = (byte[])uid.Clone();
                        low[i] = lowValue;
                        yield return Candidate(low, "Nibble");
                    }
                }
            }
        }

        private static IEnumerable<UidCandidate> GenerateIncrementalDecremental(byte[] uid, int radius = 10)
        {
            for (int offset = -radius; offset <= radius; offset++)
            {
                if (offset == 0) continue;
                var candidate = (byte[])uid.Clone();
                if (TryAddOffset(candidate, offset))
                    yield return Candidate(candidate, "Sequential");
            }
        }

        private static bool TryAddOffset(byte[] uid, int offset)
        {
            int carry = offset;
            for (int i = uid.Length - 1; i >= 0 && carry != 0; i--)
            {
                int sum = uid[i] + carry;
                uid[i] = (byte)(sum & 0xFF);
                carry = sum >> 8;
            }
            return carry == 0;
        }

        private static IEnumerable<UidCandidate> GeneratePatternBased(byte[] uid)
        {
            yield return Candidate(uid.Reverse().ToArray(), "Pattern");
            yield return Candidate(Enumerable.Repeat(uid[0], uid.Length).ToArray(), "Pattern");

            if (uid.Length <= 4)
            {
                // start + length - 1 must be <= 255; therefore start <= 256 - length.
                for (int start = 0; start <= 256 - uid.Length; start++)
                {
                    var sequence = Enumerable.Range(start, uid.Length).Select(value => (byte)value).ToArray();
                    yield return Candidate(sequence, "Pattern");
                }
            }
        }

        // Legacy enum name retained for source compatibility. This is a raw last-byte
        // sweep, not a checksum calculation or validation operation.
        private static IEnumerable<UidCandidate> GenerateSuffixByteSweep(byte[] uid)
        {
            if (uid.Length == 0) yield break;
            var prefix = uid.AsSpan(0, uid.Length - 1).ToArray();
            for (int value = 0; value < 256; value++)
            {
                var mutated = new byte[uid.Length];
                Buffer.BlockCopy(prefix, 0, mutated, 0, prefix.Length);
                mutated[^1] = (byte)value;
                yield return Candidate(mutated, "SuffixByteSweep");
            }
        }

        // Legacy enum name retained. Preserving byte zero does not identify a manufacturer.
        // Longer suffixes are generated deterministically from the input and sample index.
        private static IEnumerable<UidCandidate> GeneratePrefixPreserving(byte[] uid)
        {
            if (uid.Length < 2) yield break;
            int restLength = uid.Length - 1;
            byte[] material = new byte[uid.Length + 8];
            Buffer.BlockCopy(uid, 0, material, 0, uid.Length);

            for (int sample = 0; sample < (restLength <= 2 ? 1 << (8 * restLength) : 100); sample++)
            {
                var full = new byte[uid.Length];
                full[0] = uid[0];

                if (restLength <= 2)
                {
                    for (int j = 0; j < restLength; j++)
                        full[1 + j] = (byte)((sample >> (8 * j)) & 0xFF);
                }
                else
                {
                    int written = 0;
                    int block = 0;
                    while (written < restLength)
                    {
                        BinaryPrimitives.WriteInt32LittleEndian(material.AsSpan(uid.Length, 4), sample);
                        BinaryPrimitives.WriteInt32LittleEndian(material.AsSpan(uid.Length + 4, 4), block++);
                        byte[] digest = SHA256.HashData(material);
                        int count = Math.Min(digest.Length, restLength - written);
                        Buffer.BlockCopy(digest, 0, full, 1 + written, count);
                        written += count;
                    }
                }

                yield return Candidate(full, "PrefixPreserving");
            }
        }
    }
}