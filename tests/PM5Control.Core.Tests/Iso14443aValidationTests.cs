using PM5Control.Core.WirelessSecurityLab.Rfid;

namespace PM5Control.Core.Tests;

public sealed class Iso14443aValidationTests
{
    private readonly ChecksumAnalyzer _analyzer = new();

    [Fact]
    public void FourByteUid_AcceptsValidAnticollisionBlock()
    {
        byte[] data = { 0x01, 0x02, 0x03, 0x04, 0x04 };

        Assert.True(_analyzer.ValidateIso14443aBcc(data, 4));
        Assert.True(_analyzer.ValidateIso14443aCascadeTags(data, 4));
        Assert.True(_analyzer.ValidateIso14443aAnticollisionData(data, 4));
    }

    [Fact]
    public void SevenByteUid_AcceptsValidCascadeBlocks()
    {
        byte[] data = { 0x88, 0x01, 0x02, 0x03, 0x88, 0x04, 0x05, 0x06, 0x07, 0x00 };

        Assert.True(_analyzer.ValidateIso14443aBcc(data, 7));
        Assert.True(_analyzer.ValidateIso14443aCascadeTags(data, 7));
        Assert.True(_analyzer.ValidateIso14443aAnticollisionData(data, 7));
    }

    [Fact]
    public void TenByteUid_AcceptsValidCascadeBlocks()
    {
        byte[] data =
        {
            0x88, 0x01, 0x02, 0x03, 0x88,
            0x88, 0x04, 0x05, 0x06, 0x8F,
            0x07, 0x08, 0x09, 0x0A, 0x0C
        };

        Assert.True(_analyzer.ValidateIso14443aBcc(data, 10));
        Assert.True(_analyzer.ValidateIso14443aCascadeTags(data, 10));
        Assert.True(_analyzer.ValidateIso14443aAnticollisionData(data, 10));
    }

    [Fact]
    public void BccCorruption_IsRejected()
    {
        byte[] data = { 0x88, 0x01, 0x02, 0x03, 0x88, 0x04, 0x05, 0x06, 0x07, 0x00 };
        data[4] ^= 0x01;

        Assert.False(_analyzer.ValidateIso14443aBcc(data, 7));
        Assert.False(_analyzer.ValidateIso14443aAnticollisionData(data, 7));
    }

    [Fact]
    public void MissingCascadeTag_IsRejectedEvenWhenBccIsCorrect()
    {
        byte[] data = { 0x01, 0x01, 0x02, 0x03, 0x01, 0x04, 0x05, 0x06, 0x07, 0x00 };

        Assert.True(_analyzer.ValidateIso14443aBcc(data, 7));
        Assert.False(_analyzer.ValidateIso14443aCascadeTags(data, 7));
        Assert.False(_analyzer.ValidateIso14443aAnticollisionData(data, 7));
    }

    [Fact]
    public void CascadeTagOnFinalLevel_IsRejectedEvenWhenBccIsCorrect()
    {
        byte[] data = { 0x88, 0x01, 0x02, 0x03, 0x88, 0x88, 0x05, 0x06, 0x07, 0x8C };

        Assert.True(_analyzer.ValidateIso14443aBcc(data, 7));
        Assert.False(_analyzer.ValidateIso14443aCascadeTags(data, 7));
        Assert.False(_analyzer.ValidateIso14443aAnticollisionData(data, 7));
    }

    [Fact]
    public void CascadeTagInSingleLevelUid_IsRejected()
    {
        byte[] data = { 0x88, 0x01, 0x02, 0x03, 0x88 };

        Assert.True(_analyzer.ValidateIso14443aBcc(data, 4));
        Assert.False(_analyzer.ValidateIso14443aCascadeTags(data, 4));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(11)]
    [InlineData(14)]
    [InlineData(16)]
    public void InvalidUidLengthOrDataLength_IsRejected(int uidLength)
    {
        Assert.False(_analyzer.ValidateIso14443aBcc(new byte[15], uidLength));
        Assert.False(_analyzer.ValidateIso14443aCascadeTags(new byte[15], uidLength));
    }

    [Fact]
    public void NullInput_IsRejected()
    {
        Assert.False(_analyzer.ValidateIso14443aBcc(null, 4));
        Assert.False(_analyzer.ValidateIso14443aCascadeTags(null, 4));
        Assert.False(_analyzer.ValidateIso14443aAnticollisionData(null, 4));
    }
}
