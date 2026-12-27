using System;
using System.Collections.Generic;
using System.Linq;
using PM5Control.Core.WirelessSecurityLab.Rfid;

namespace PM5Control.Core.Tests;

public sealed class RfidFoundationTests
{
    [Fact]
    public void ChipIdentity_CopiesByteArraysOnInputAndOutput()
    {
        byte[] uid = { 0x11, 0x22, 0x33, 0x44 };
        byte[] atqa = { 0x04, 0x00 };
        var identity = new ChipIdentity(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A, uid, atqa, 0x08);

        uid[0] = 0xFF;
        atqa[0] = 0xFF;
        byte[] returned = identity.Uid;
        returned[1] = 0xFF;

        Assert.Equal(new byte[] { 0x11, 0x22, 0x33, 0x44 }, identity.Uid);
        Assert.Equal(new byte[] { 0x04, 0x00 }, identity.Atqa);
    }

    [Fact]
    public void ChipIdentity_EqualityUsesValues()
    {
        var a = new ChipIdentity(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A,
            new byte[] { 1, 2, 3, 4 }, new byte[] { 4, 0 }, 8);
        var b = new ChipIdentity(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A,
            new byte[] { 1, 2, 3, 4 }, new byte[] { 4, 0 }, 8);

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void ChipData_CopiesAllArrays()
    {
        byte[] block0 = new byte[16];
        byte[] memory = new byte[32];
        var data = new ChipData(block0, memory);
        block0[0] = 1;
        memory[0] = 1;
        byte[] result = data.Memory;
        result[0] = 2;

        Assert.Equal(0, data.Block0[0]);
        Assert.Equal(0, data.Memory[0]);
    }

    [Fact]
    public void ClassicValidation_UsesModelSpecificBlockAndMemoryRules()
    {
        var identity = new ChipIdentity(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A,
            new byte[] { 0x11, 0x22, 0x33, 0x44 }, new byte[] { 0x04, 0x00 }, 0x08);
        var bad = ChipIdentityFactory.ValidateData(identity, new ChipData(block0: new byte[15], memory: new byte[17]));
        Assert.Contains(bad, issue => issue.Code == "Block0Length");
        Assert.Contains(bad, issue => issue.Code == "MemoryAlignment");
    }

    [Fact]
    public void UltralightRejectsClassicBlock0AndMisalignedMemory()
    {
        var identity = new ChipIdentity(ChipModel.MifareUltralight, RfidProtocol.Iso14443A,
            new byte[] { 4, 1, 2, 3, 4, 5, 6 }, new byte[] { 0x44, 0x00 }, 0);
        var issues = ChipIdentityFactory.ValidateData(identity, new ChipData(block0: new byte[16], memory: new byte[5]));

        Assert.Contains(issues, issue => issue.Code == "Block0NotApplicable");
        Assert.Contains(issues, issue => issue.Code == "MemoryAlignment");
    }

    [Fact]
    public void UnverifiedProfileProducesWarningsInsteadOfHardModelRejection()
    {
        var identity = new ChipIdentity(ChipModel.MifareUltralight, RfidProtocol.Em4100,
            new byte[] { 1, 2, 3, 4, 5, 6 });
        var issues = ChipIdentityFactory.Validate(identity);

        Assert.Contains(issues, issue => issue.Code == "ProfileUnverified" && issue.Severity == ValidationSeverity.Warning);
        Assert.Contains(issues, issue => issue.Code == "ProtocolMismatchUnverified" && issue.Severity == ValidationSeverity.Warning);
        Assert.Contains(issues, issue => issue.Code == "UidLengthUnverified" && issue.Severity == ValidationSeverity.Warning);
        Assert.DoesNotContain(issues, issue => issue.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void ClassicProfilesAcceptBothDocumentedUidRepresentations()
    {
        foreach (var model in new[] { ChipModel.MifareClassic1K, ChipModel.MifareClassic4K })
        {
            foreach (int length in new[] { 4, 7 })
            {
                var identity = new ChipIdentity(model, RfidProtocol.Iso14443A, new byte[length]);
                var issues = ChipIdentityFactory.Validate(identity);
                Assert.DoesNotContain(issues, issue => issue.Code == "UidLength");
                Assert.DoesNotContain(issues, issue => issue.Code == "UidLengthUnverified");
                Assert.DoesNotContain(issues, issue => issue.Code == "ProfileUnverified");
            }
        }
    }

    [Fact]
    public void ClassicProfilesRejectUndocumentedUidLength()
    {
        var identity = new ChipIdentity(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A, new byte[5]);
        Assert.Contains(ChipIdentityFactory.Validate(identity),
            issue => issue.Code == "UidLength" && issue.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void UltralightAcceptsKnownLargeFamilyMemorySizesWithoutVariantWarning()
    {
        var identity = new ChipIdentity(ChipModel.MifareUltralight, RfidProtocol.Iso14443A,
            new byte[] { 4, 1, 2, 3, 4, 5, 6 });
        foreach (int length in new[] { 128, 144, 192 })
        {
            var issues = ChipIdentityFactory.ValidateData(identity, new ChipData(memory: new byte[length]));
            Assert.DoesNotContain(issues, issue => issue.Code == "MemoryVariant");
            Assert.DoesNotContain(issues, issue => issue.Code == "MemoryAlignment");
        }
    }

    [Fact]
    public void UltralightWarnsWhenObservedMemoryExceedsKnownFamilyEnvelope()
    {
        var identity = new ChipIdentity(ChipModel.MifareUltralight, RfidProtocol.Iso14443A,
            new byte[] { 4, 1, 2, 3, 4, 5, 6 });
        var issues = ChipIdentityFactory.ValidateData(identity, new ChipData(memory: new byte[196]));
        Assert.Contains(issues, issue => issue.Code == "MemoryVariant" && issue.Severity == ValidationSeverity.Warning);
    }

    [Fact]
    public void UltralightVariantProfilesExposeDistinctDocumentedMemoryLimits()
    {
        Assert.True(RfidModelProfileCatalog.TryGet(ChipModel.MifareUltralightEv1_48, out var ev1_48));
        Assert.True(RfidModelProfileCatalog.TryGet(ChipModel.MifareUltralightEv1_128, out var ev1_128));
        Assert.True(RfidModelProfileCatalog.TryGet(ChipModel.MifareUltralightC, out var ultralightC));
        Assert.True(RfidModelProfileCatalog.TryGet(ChipModel.MifareUltralightNano, out var nano));

        Assert.Equal(80, ev1_48.MemoryCapacityBytes);
        Assert.Equal(48, ev1_48.UserMemoryCapacityBytes);
        Assert.Equal(164, ev1_128.MemoryCapacityBytes);
        Assert.Equal(128, ev1_128.UserMemoryCapacityBytes);
        Assert.Equal(192, ultralightC.MemoryCapacityBytes);
        Assert.Equal(144, ultralightC.UserMemoryCapacityBytes);
        Assert.Null(nano.MemoryCapacityBytes);
        Assert.Equal(40, nano.UserMemoryCapacityBytes);
        Assert.Equal(ProfileEvidenceStatus.ManufacturerDocumentReviewed, nano.EvidenceStatus);
        Assert.All(new[] { ev1_48, ev1_128, ultralightC, nano }, profile =>
        {
            Assert.NotEqual(ProfileEvidenceStatus.Unverified, profile.EvidenceStatus);
            Assert.Equal(new[] { 7 }, profile.UidLengths);
        });
        Assert.Empty(RfidModelProfileCatalog.ValidateCatalog());
    }

    [Fact]
    public void UltralightVariantValidationUsesExactTotalEepromWhenKnown()
    {
        var ev1_48 = new ChipIdentity(ChipModel.MifareUltralightEv1_48, RfidProtocol.Iso14443A,
            new byte[] { 4, 1, 2, 3, 4, 5, 6 });
        Assert.DoesNotContain(ChipIdentityFactory.ValidateData(ev1_48, new ChipData(memory: new byte[80])),
            issue => issue.Code == "MemoryCapacity");
        Assert.Contains(ChipIdentityFactory.ValidateData(ev1_48, new ChipData(memory: new byte[84])),
            issue => issue.Code == "MemoryCapacity" && issue.Severity == ValidationSeverity.Warning);

        var nano = new ChipIdentity(ChipModel.MifareUltralightNano, RfidProtocol.Iso14443A,
            new byte[] { 4, 1, 2, 3, 4, 5, 6 });
        Assert.DoesNotContain(ChipIdentityFactory.ValidateData(nano, new ChipData(memory: new byte[192])),
            issue => issue.Code == "MemoryCapacity" || issue.Code == "MemoryVariant");
    }

    [Fact]
    public void ExplicitUltralightVariantsAreRecognizedAsVerifiedProfiles()
    {
        foreach (var model in new[]
        {
            ChipModel.MifareUltralightEv1_48,
            ChipModel.MifareUltralightEv1_128,
            ChipModel.MifareUltralightC,
            ChipModel.MifareUltralightNano
        })
        {
            var identity = new ChipIdentity(model, RfidProtocol.Iso14443A, new byte[7]);
            var issues = ChipIdentityFactory.Validate(identity);
            Assert.DoesNotContain(issues, issue => issue.Code == "ProfileUnverified");
            Assert.DoesNotContain(issues, issue => issue.Code == "UidLength");
        }
    }

    [Fact]
    public void VerifiedProfileRequiresAnAbsoluteHttpsEvidenceReference()
    {
        var profile = new RfidModelProfile(
            ChipModel.MifareClassic1K, RfidProtocol.Iso14443A, true, new[] { 4 }, 16, 1024,
            ProfileEvidenceStatus.DatasheetReviewed, "datasheet.pdf");

        Assert.Contains(RfidModelProfileCatalog.Validate(profile),
            issue => issue.Code == "ProfileEvidenceReference" && issue.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void VerifiedProfileAcceptsAnHttpsEvidenceReference()
    {
        var profile = new RfidModelProfile(
            ChipModel.MifareClassic1K, RfidProtocol.Iso14443A, true, new[] { 4 }, 16, 1024,
            ProfileEvidenceStatus.DatasheetReviewed, "https://example.org/datasheet");

        Assert.DoesNotContain(RfidModelProfileCatalog.Validate(profile),
            issue => issue.Code == "ProfileEvidenceReference");
    }

    [Fact]
    public void ProfileRejectsUnknownEvidenceStatus()
    {
        var profile = new RfidModelProfile(
            ChipModel.MifareClassic1K, RfidProtocol.Iso14443A, true, new[] { 4 }, 16, 1024,
            (ProfileEvidenceStatus)999, "https://example.org/source");

        Assert.Contains(RfidModelProfileCatalog.Validate(profile),
            issue => issue.Code == "ProfileEvidenceStatus" && issue.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void SnapshotValidationReportsMissingIdentityAndProvenance()
    {
        var issues = ChipIdentityFactory.Validate(new CardSnapshot(), DateTimeOffset.UtcNow);
        Assert.Contains(issues, issue => issue.Code == "IdentityMissing");
        Assert.Contains(issues, issue => issue.Code == "ProvenanceMissing");
    }

    [Fact]
    public void SnapshotValidationUsesSuppliedClockAndCaseInsensitiveSource()
    {
        DateTimeOffset now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        var snapshot = new CardSnapshot
        {
            Identity = new ChipIdentity(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A,
                new byte[] { 1, 2, 3, 4 }),
            Provenance = new CaptureProvenance
            {
                Source = "readcard",
                Reader = "",
                CapturedAt = now.AddMinutes(6)
            }
        };
        var issues = ChipIdentityFactory.Validate(snapshot, now);

        Assert.Contains(issues, issue => issue.Code == "CapturedAtFuture");
        Assert.Contains(issues, issue => issue.Code == "ReaderMissing");
    }

    [Fact]
    public void ModelProfileCatalogIsReadOnlyAndInternallyValid()
    {
        Assert.NotEmpty(RfidModelProfileCatalog.All);
        Assert.Empty(RfidModelProfileCatalog.ValidateCatalog());

        var profile = RfidModelProfileCatalog.All.First();
        int[] lengths = profile.UidLengths;
        lengths[0] = 999;
        Assert.NotEqual(999, profile.UidLengths[0]);
    }

    [Fact]
    public void PatternReportCopiesPrefixAndEntropyMap()
    {
        byte[] prefix = { 1, 2 };
        var entropy = new Dictionary<int, double> { [0] = 0.5 };
        var report = new PatternReport { CommonPrefix = prefix, ByteEntropy = entropy };

        prefix[0] = 9;
        entropy[0] = 9;
        byte[] returned = report.CommonPrefix!;
        returned[1] = 9;

        Assert.Equal(new byte[] { 1, 2 }, report.CommonPrefix);
        Assert.Equal(0.5, report.ByteEntropy[0]);
        Assert.IsNotType<Dictionary<int, double>>(report.ByteEntropy);
    }

    [Fact]
    public void PatternAnalyzerDoesNotInferSequenceFromTwoSamplesOrSortInput()
    {
        var analyzer = new UidPatternAnalyzer();
        var two = analyzer.Analyze(new[]
        {
            new byte[] { 0, 0, 0, 1 },
            new byte[] { 0, 0, 0, 2 }
        });
        Assert.False(two.SequentialCorrelationDetected);

        var shuffled = analyzer.Analyze(new[]
        {
            new byte[] { 0, 0, 0, 2 },
            new byte[] { 0, 0, 0, 1 },
            new byte[] { 0, 0, 0, 3 }
        });
        Assert.False(shuffled.SequentialCorrelationDetected);
    }

    [Fact]
    public void PatternAnalyzerUsesFullWidthBigIntegerAndPreservesOrder()
    {
        var report = new UidPatternAnalyzer().Analyze(new[]
        {
            new byte[] { 1, 0, 0, 0, 0, 0, 0, 0, 0 },
            new byte[] { 1, 0, 0, 0, 0, 0, 0, 0, 1 },
            new byte[] { 1, 0, 0, 0, 0, 0, 0, 0, 2 }
        });
        Assert.True(report.SequentialCorrelationDetected);
    }

    [Fact]
    public void ChecksumAnalyzerReportsBothGenericRelations()
    {
        var analyzer = new ChecksumAnalyzer();
        var result = analyzer.Detect(new byte[] { 0x80, 0x80, 0x00, 0x00 });

        Assert.True(result.XorMatches);
        Assert.True(result.LrcMatches);
        Assert.True(result.Ambiguous);
    }

    [Fact]
    public void CandidateScorerDoesNotMutateInput()
    {
        var candidate = new UidCandidate { Uid = new byte[] { 1, 2, 3, 4 }, Protocol = "RAW/UNVALIDATED" };
        var report = new PatternReport { CommonPrefix = new byte[] { 1, 2, 3, 4 } };
        var scored = new CandidateScorer().ScoreCandidates(new[] { candidate }, report);

        Assert.Equal(0, candidate.Score);
        Assert.NotSame(candidate, scored[0]);
        Assert.True(scored[0].Score > 0);
    }

    [Fact]
    public void EvidenceLogReturnsPointInTimeSnapshot()
    {
        var log = new EvidenceLog();
        log.LogGeneration(new UidCandidate { Uid = new byte[] { 1, 2, 3, 4 } }, FuzzingStrategy.BitFlip);
        var first = log.GetEvidence();
        log.Clear();

        Assert.Single(first);
        Assert.Empty(log.GetEvidence());
    }

    [Fact]
    public void InvalidPatternReportEntropyAndCandidateScoreAreRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new PatternReport { ByteEntropy = new Dictionary<int, double> { [0] = double.NaN } });
        Assert.Throws<ArgumentOutOfRangeException>(() => new PatternReport { PrefixConfidence = double.NaN });
        Assert.Throws<ArgumentOutOfRangeException>(() => new UidCandidate { Score = double.NaN });
    }
}
