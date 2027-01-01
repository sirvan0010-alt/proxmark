using PM5Control.Core.WirelessSecurityLab.Rfid;

namespace PM5Control.Core.Tests;

public sealed class ManufacturerPrefixAnalyzerTests
{
    private readonly ManufacturerPrefixAnalyzer _analyzer = new();

    [Theory]
    [InlineData(0x02, "ST Microelectronics SA France")]
    [InlineData(0x04, "NXP Semiconductors Germany")]
    [InlineData(0x05, "Infineon Technologies AG Germany")]
    [InlineData(0x07, "Texas Instrument France")]
    [InlineData(0x08, "Fujitsu Limited Japan")]
    [InlineData(0x16, "EM Microelectronic-Marin SA Switzerland")]
    [InlineData(0x28, "Ricoh Japan")]
    [InlineData(0x30, "BeeDar Technology Inc. USA")]
    [InlineData(0x39, "Silicon Craft Technology Thailand")]
    [InlineData(0x40, "Thales DIS (previously Gemalto SA) France")]
    [InlineData(0x50, "Presto Engineering Denmark")]
    [InlineData(0x96, "Trovan Limited Isle of Man")]
    public void DetectManufacturer_UsesUpstreamRegistry(byte code, string expected)
    {
        byte[] uid = { code, 0x11, 0x22, 0x33 };

        Assert.Equal(expected, _analyzer.DetectManufacturer(uid));
    }

    [Fact]
    public void RegistryContainsFullUpstreamSnapshotExceptNoInfoSentinel()
    {
        Assert.True(ManufacturerPrefixAnalyzer.KnownManufacturers.Count >= 140);
        Assert.DoesNotContain((byte)0x00, ManufacturerPrefixAnalyzer.KnownManufacturers.Keys);
    }

    [Fact]
    public void UnknownManufacturerCode_ReturnsNull()
    {
        Assert.Null(_analyzer.DetectManufacturer(new byte[] { 0x97, 0x11, 0x22, 0x33 }));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(11)]
    public void NonIso14443aUidLength_ReturnsNull(int length)
    {
        Assert.Null(_analyzer.DetectManufacturer(new byte[length]));
    }

    [Fact]
    public void NullUid_ReturnsNull()
    {
        Assert.Null(_analyzer.DetectManufacturer(null));
    }

    [Fact]
    public void DirectLookup_ReturnsFalseForUnknownCode()
    {
        Assert.False(_analyzer.TryGetManufacturer(0x97, out var manufacturer));
        Assert.Null(manufacturer);
    }
}
