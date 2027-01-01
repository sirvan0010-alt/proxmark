using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public enum ProfileEvidenceStatus
    {
        Unverified = 0,
        DatasheetReviewed = 1,
        UpstreamReviewed = 2,
        ManufacturerDocumentReviewed = 3
    }

    /// <summary>
    /// Descriptive validation profile for a chip model. It contains no firmware
    /// command identifiers, simulation parameters or executable operations.
    /// </summary>
    public sealed class RfidModelProfile
    {
        private readonly int[] _uidLengths;

        public RfidModelProfile(
            ChipModel model,
            RfidProtocol protocol,
            bool usesByteUid,
            IEnumerable<int>? uidLengths,
            int? memoryUnitBytes,
            int? memoryCapacityBytes,
            ProfileEvidenceStatus evidenceStatus = ProfileEvidenceStatus.Unverified,
            string? evidenceReference = null,
            int? userMemoryCapacityBytes = null)
        {
            Model = model;
            Protocol = protocol;
            UsesByteUid = usesByteUid;
            _uidLengths = uidLengths?.ToArray() ?? Array.Empty<int>();
            MemoryUnitBytes = memoryUnitBytes;
            MemoryCapacityBytes = memoryCapacityBytes;
            UserMemoryCapacityBytes = userMemoryCapacityBytes;
            EvidenceStatus = evidenceStatus;
            EvidenceReference = evidenceReference ?? string.Empty;
        }

        public ChipModel Model { get; }
        public RfidProtocol Protocol { get; }
        public bool UsesByteUid { get; }
        public int[] UidLengths => (int[])_uidLengths.Clone();
        public int? MemoryUnitBytes { get; }
        /// <summary>Total EEPROM/dump size, when documented; not user-writable capacity.</summary>
        public int? MemoryCapacityBytes { get; }
        /// <summary>User read/write area only; excludes UID, OTP, lock/configuration pages and counters.</summary>
        public int? UserMemoryCapacityBytes { get; }
        public ProfileEvidenceStatus EvidenceStatus { get; }
        public string EvidenceReference { get; }
    }

    public static class RfidModelProfileCatalog
    {
        private static readonly IReadOnlyDictionary<ChipModel, RfidModelProfile> Profiles =
            new ReadOnlyDictionary<ChipModel, RfidModelProfile>(
                new Dictionary<ChipModel, RfidModelProfile>
                {
                    [ChipModel.MifareClassic1K] = new(ChipModel.MifareClassic1K, RfidProtocol.Iso14443A, true, new[] { 4, 7 }, 16, 1024, ProfileEvidenceStatus.DatasheetReviewed, "https://www.nxp.com/docs/en/data-sheet/MF1S50YYX_V1.pdf"),
                    [ChipModel.MifareClassic4K] = new(ChipModel.MifareClassic4K, RfidProtocol.Iso14443A, true, new[] { 4, 7 }, 16, 4096, ProfileEvidenceStatus.DatasheetReviewed, "https://www.nxp.com/docs/en/data-sheet/MF1S70YYX_V1.pdf"),
                    // Generic family profile is deliberately unverified and has no single capacity.
                    [ChipModel.MifareUltralight] = new(ChipModel.MifareUltralight, RfidProtocol.Iso14443A, true, new[] { 7 }, 4, null),
                    [ChipModel.MifareUltralightEv1_48] = new(ChipModel.MifareUltralightEv1_48, RfidProtocol.Iso14443A, true, new[] { 7 }, 4, 80, ProfileEvidenceStatus.DatasheetReviewed, "https://www.nxp.com/docs/en/data-sheet/MF0ULX1.pdf", 48),
                    [ChipModel.MifareUltralightEv1_128] = new(ChipModel.MifareUltralightEv1_128, RfidProtocol.Iso14443A, true, new[] { 7 }, 4, 164, ProfileEvidenceStatus.DatasheetReviewed, "https://www.nxp.com/docs/en/data-sheet/MF0ULX1.pdf", 128),
                    [ChipModel.MifareUltralightC] = new(ChipModel.MifareUltralightC, RfidProtocol.Iso14443A, true, new[] { 7 }, 4, 192, ProfileEvidenceStatus.DatasheetReviewed, "https://www.nxp.com/docs/en/data-sheet/MF0ICU2.pdf", 144),
                    // The NXP fact sheet states user memory, not total EEPROM; leave total capacity unknown.
                    [ChipModel.MifareUltralightNano] = new(ChipModel.MifareUltralightNano, RfidProtocol.Iso14443A, true, new[] { 7 }, 4, null, ProfileEvidenceStatus.ManufacturerDocumentReviewed, "https://www.nxp.com/docs/en/fact-sheet/MIFARE-ULTRALIGHT-NANO-FS.pdf", 40),
                    [ChipModel.Em4100] = new(ChipModel.Em4100, RfidProtocol.Em4100, true, new[] { 5 }, null, null),
                    [ChipModel.HidProxH10301] = new(ChipModel.HidProxH10301, RfidProtocol.HidProx, false, Array.Empty<int>(), null, null)
                });

        public static IReadOnlyCollection<RfidModelProfile> All { get; } =
            Array.AsReadOnly(Profiles.Values.ToArray());

        public static bool TryGet(ChipModel model, out RfidModelProfile profile) =>
            Profiles.TryGetValue(model, out profile!);

        public static IReadOnlyList<ValidationIssue> ValidateCatalog()
        {
            var issues = new List<ValidationIssue>();
            foreach (var profile in Profiles.Values)
                issues.AddRange(Validate(profile));
            return Array.AsReadOnly(issues.ToArray());
        }

        public static IReadOnlyList<ValidationIssue> Validate(RfidModelProfile? profile)
        {
            var issues = new List<ValidationIssue>();
            if (profile is null)
            {
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileNull", "Profil nesmí být null."));
                return Array.AsReadOnly(issues.ToArray());
            }

            if (profile.Model == ChipModel.Unknown || !Enum.IsDefined(profile.Model))
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileModel", "Profil musí mít známý model."));
            if (!Enum.IsDefined(profile.Protocol) || profile.Protocol == RfidProtocol.Unknown)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileProtocol", "Profil musí mít známý protokol."));
            if (profile.UsesByteUid && profile.UidLengths.Length == 0)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileUidLengths", "Profil používající bajtové UID musí uvést délky."));
            if (!profile.UsesByteUid && profile.UidLengths.Length != 0)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileUidNotApplicable", "Profil bez bajtového UID nesmí deklarovat jeho délky."));

            int[] lengths = profile.UidLengths;
            if (lengths.Any(length => length <= 0))
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileUidLength", "Délky UID musí být kladné."));
            if (lengths.Distinct().Count() != lengths.Length)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileUidDuplicate", "Profil obsahuje duplicitní délku UID."));

            if (profile.MemoryUnitBytes is int unit && unit <= 0)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileMemoryUnit", "Velikost paměťové jednotky musí být kladná."));
            if (profile.MemoryCapacityBytes is int capacity &&
                (capacity <= 0 || profile.MemoryUnitBytes is not int memoryUnit || capacity % memoryUnit != 0))
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileMemoryCapacity", "Kapacita musí být kladná a dělitelná velikostí paměťové jednotky."));
            if (profile.UserMemoryCapacityBytes is int userCapacity &&
                (userCapacity <= 0 || (profile.MemoryUnitBytes is int userUnit && userCapacity % userUnit != 0)))
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileUserMemoryCapacity", "Uživatelská kapacita musí být kladná a zarovnaná podle velikosti paměťové jednotky."));
            if (profile.UserMemoryCapacityBytes is int userBytes && profile.MemoryCapacityBytes is int totalBytes && userBytes > totalBytes)
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileUserMemoryExceedsTotal", "Uživatelská kapacita nesmí převyšovat celkovou EEPROM."));

            if (!Enum.IsDefined(profile.EvidenceStatus))
                issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileEvidenceStatus", "Profil obsahuje neznámý stav důkazu."));

            if (profile.EvidenceStatus != ProfileEvidenceStatus.Unverified)
            {
                if (!Uri.TryCreate(profile.EvidenceReference, UriKind.Absolute, out var evidenceUri) ||
                    evidenceUri.Scheme != Uri.UriSchemeHttps)
                {
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, "ProfileEvidenceReference",
                        "Ověřený profil musí uvádět konkrétní absolutní HTTPS odkaz na zdroj důkazu."));
                }
            }

            return Array.AsReadOnly(issues.ToArray());
        }
    }
}