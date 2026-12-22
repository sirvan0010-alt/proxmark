using PM5Control.Core.WirelessSecurityLab.Rfid;

namespace PM5Control.Core.Tests;

public sealed class UidGeneratorTests
{
    private readonly UidGenerator _generator = new();

    [Fact]
    public void BitFlip_ProducesEightIndependentSingleBitChanges()
    {
        byte[] input = { 0x00 };
        var results = _generator.GenerateCandidates(input, FuzzingStrategy.BitFlip, 8).ToArray();

        Assert.Equal(8, results.Length);
        Assert.Equal(new[] { "01", "02", "04", "08", "10", "20", "40", "80" },
            results.Select(candidate => candidate.Hex));
        Assert.All(results, candidate => Assert.Equal("RAW/UNVALIDATED", candidate.Protocol));
    }

    [Fact]
    public void NibbleMutation_ExcludesNoOpValues()
    {
        byte[] input = { 0xA5 };
        var results = _generator.GenerateCandidates(input, FuzzingStrategy.NibbleByteMutation, 100).ToArray();

        Assert.Equal(30, results.Length);
        Assert.DoesNotContain(results, candidate => candidate.Hex == "A5");
        Assert.Equal(30, results.Select(candidate => candidate.Hex).Distinct().Count());
    }

    [Fact]
    public void IncrementalDecremental_UsesBigEndianWholeUidArithmetic()
    {
        byte[] input = { 0x00, 0xFF };
        var results = _generator.GenerateCandidates(input, FuzzingStrategy.IncrementalDecremental, 100).ToArray();

        Assert.Contains(results, candidate => candidate.Hex == "00FE");
        Assert.Contains(results, candidate => candidate.Hex == "0100");
        Assert.DoesNotContain(results, candidate => candidate.Hex == "00FF");
        Assert.Equal(new byte[] { 0x00, 0xFF }, input);
    }

    [Fact]
    public void PatternBased_IncludesLastValidAscendingSequence()
    {
        var oneByte = _generator.GenerateCandidates(new byte[] { 0x00 }, FuzzingStrategy.PatternBased, 300).ToArray();
        var fourBytes = _generator.GenerateCandidates(new byte[] { 0x01, 0x02, 0x03, 0x04 }, FuzzingStrategy.PatternBased, 300).ToArray();

        Assert.Contains(oneByte, candidate => candidate.Hex == "FF");
        Assert.Contains(fourBytes, candidate => candidate.Hex == "FCFDFEFF");
    }

    [Fact]
    public void SuffixByteSweep_IsExplicitlyNamedAndEnumeratesByteValues()
    {
        var results = _generator.GenerateCandidates(new byte[] { 0x12, 0x34 }, FuzzingStrategy.SuffixByteSweep, 300).ToArray();

        Assert.Equal(256, results.Length);
        Assert.Contains(results, candidate => candidate.Hex == "1200");
        Assert.Contains(results, candidate => candidate.Hex == "12FF");
        Assert.All(results, candidate => Assert.Equal("SuffixByteSweep", candidate.Source));
    }

    [Fact]
    public void PrefixPreserving_LongUidGeneration_IsDeterministicAndKeepsFirstByte()
    {
        byte[] input = { 0x04, 0x10, 0x20, 0x30 };
        var first = _generator.GenerateCandidates(input, FuzzingStrategy.PrefixPreserving, 100).ToArray();
        var second = _generator.GenerateCandidates(input, FuzzingStrategy.PrefixPreserving, 100).ToArray();

        Assert.Equal(first.Select(candidate => candidate.Hex), second.Select(candidate => candidate.Hex));
        Assert.All(first, candidate => Assert.Equal((byte)0x04, candidate.Uid[0]));
        Assert.All(first, candidate => Assert.Equal("PrefixPreserving", candidate.Source));
    }

    [Fact]
    public void CandidateLimit_IsAppliedDuringGeneration()
    {
        var results = _generator.GenerateCandidates(new byte[] { 0x04, 0x11, 0x22 },
            FuzzingStrategy.PrefixPreserving, 7).ToArray();

        Assert.Equal(7, results.Length);
    }

    [Fact]
    public void InvalidLimitsAndUnknownFlags_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _generator.GenerateCandidates(new byte[] { 0x01 }, FuzzingStrategy.BitFlip, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _generator.GenerateCandidates(new byte[] { 0x01 }, FuzzingStrategy.BitFlip, UidGenerator.MaximumCandidateCount + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _generator.GenerateCandidates(new byte[] { 0x01 }, (FuzzingStrategy)0x400, 10));
    }

    [Fact]
    public void CandidateEquality_IncludesProtocolAndHandlesNullUidSymmetrically()
    {
        var comparer = new UidEqualityComparer();
        var first = new UidCandidate { Uid = new byte[] { 0x01 }, Protocol = "A" };
        var otherProtocol = new UidCandidate { Uid = new byte[] { 0x01 }, Protocol = "B" };
        var malformed = new UidCandidate { Uid = null!, Protocol = "A" };

        Assert.False(comparer.Equals(first, otherProtocol));
        Assert.False(comparer.Equals(first, malformed));
        Assert.True(comparer.Equals(malformed, new UidCandidate { Uid = null!, Protocol = "A" }));
        Assert.Equal(comparer.GetHashCode(first), comparer.GetHashCode(new UidCandidate { Uid = new byte[] { 0x01 }, Protocol = "A" }));
    }
}