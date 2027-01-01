using System;
using System.Collections.Generic;
using System.Linq;

namespace PM5Control.Core.WirelessSecurityLab.Rfid
{
    public enum ValidationSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    public sealed record ValidationIssue(ValidationSeverity Severity, string Code, string Message)
    {
        public override string ToString() => "[" + Severity + "] " + Code + ": " + Message;
    }

    /// <summary>
    /// Validation-only façade for observed RFID snapshots. Deliberately contains
    /// no identity-rebuilding, candidate-generation or command-construction methods.
    /// </summary>
    public static class ChipIdentityFactory
    {
        private static readonly TimeSpan FutureClockTolerance = TimeSpan.FromMinutes(5);

        public static IReadOnlyList<ValidationIssue> Validate(ChipIdentity? identity)
        {
            var issues = new List<ValidationIssue>();
            if (identity is null)
            {
                issues.Add(Error("IdentityMissing", "Identita nebyla zadána."));
                return Array.AsReadOnly(issues.ToArray());
            }

            if (!Enum.IsDefined(identity.Model) || identity.Model == ChipModel.Unknown)
                issues.Add(Error("ModelUnknown", "Model čipu není znám nebo není podporován."));
            if (!Enum.IsDefined(identity.Protocol))
                issues.Add(Error("ProtocolUnknown", "Protokol obsahuje neznámou enum hodnotu."));

            if (RfidModelProfileCatalog.TryGet(identity.Model, out var profile))
            {
                bool profileIsVerified = profile.EvidenceStatus != ProfileEvidenceStatus.Unverified;
                if (!profileIsVerified)
                    issues.Add(Warn("ProfileUnverified", "Profil modelu " + identity.Model + " zatím nemá ověřený zdroj; jeho modelové limity jsou pouze předběžné."));

                if (identity.Protocol != profile.Protocol)
                {
                    string message = "Model " + identity.Model + " očekává protokol " + profile.Protocol + ", záznam uvádí " + identity.Protocol + ".";
                    issues.Add(profileIsVerified
                        ? Error("ProtocolMismatch", message)
                        : Warn("ProtocolMismatchUnverified", message + " Profil není ověřený."));
                }

                if (profile.UsesByteUid)
                {
                    if (!profile.UidLengths.Contains(identity.UidSpan.Length))
                    {
                        string message = "Model " + identity.Model + " uvádí UID délky " + string.Join(", ", profile.UidLengths) + " B; záznam obsahuje " + identity.UidSpan.Length + " B.";
                        issues.Add(profileIsVerified
                            ? Error("UidLength", message)
                            : Warn("UidLengthUnverified", message + " Profil není ověřený."));
                    }
                }
                else if (!identity.UidSpan.IsEmpty)
                {
                    const string message = "Profil modelu uvádí, že nepoužívá bajtové UID.";
                    issues.Add(profileIsVerified
                        ? Error("UidNotApplicable", message)
                        : Warn("UidNotApplicableUnverified", message + " Profil není ověřený."));
                }
            }
            else if (identity.Model == ChipModel.RawUid)
            {
                if (identity.UidSpan.IsEmpty)
                    issues.Add(Error("UidEmpty", "RawUid musí obsahovat alespoň jeden bajt."));
            }

            if (identity.Protocol == RfidProtocol.Iso14443A)
            {
                if (!identity.AtqaSpan.IsEmpty && identity.AtqaSpan.Length != 2)
                    issues.Add(Error("AtqaLength", "ATQA musí mít 2 bajty, nebo být prázdné, pokud nebylo pozorováno."));
                if (identity.AtqaSpan.Length == 2 && identity.AtqaSpan[0] == 0 && identity.AtqaSpan[1] == 0)
                    issues.Add(Warn("AtqaZero", "ATQA 00 00 je neobvyklá hodnota; ověřte zdroj pozorování."));
            }
            else if (!identity.AtqaSpan.IsEmpty || identity.Sak is not null)
            {
                issues.Add(Error("Iso14443FieldsNotApplicable", "ATQA a SAK lze uvádět pouze u identity ISO14443-A."));
            }

            if (identity.Model == ChipModel.HidProxH10301)
            {
                if (!string.Equals(identity.WiegandFormat, "H10301", StringComparison.Ordinal))
                    issues.Add(Error("WiegandFormat", "Model HID Prox musí deklarovat formát H10301."));
                if (identity.FacilityCode is not int facility || facility is < 0 or > 255)
                    issues.Add(Error("FacilityCode", "Facility Code musí být v rozsahu 0–255."));
                if (identity.CardNumber is not int card || card is < 0 or > 65535)
                    issues.Add(Error("CardNumber", "Číslo karty musí být v rozsahu 0–65535."));
            }
            else if (identity.FacilityCode is not null || identity.CardNumber is not null || !string.IsNullOrEmpty(identity.WiegandFormat))
            {
                issues.Add(Error("WiegandFieldsNotApplicable", "Wiegand pole patří pouze k odpovídajícímu HID modelu."));
            }

            return Array.AsReadOnly(issues.ToArray());
        }

        public static IReadOnlyList<ValidationIssue> ValidateData(ChipIdentity? identity, ChipData? data)
        {
            var issues = new List<ValidationIssue>();
            if (identity is null)
            {
                issues.Add(Error("IdentityMissing", "Bez identity nelze přiřadit význam paměťovým datům."));
                return Array.AsReadOnly(issues.ToArray());
            }
            if (data is null || (!data.HasBlock0 && !data.HasMemory))
                return Array.AsReadOnly(issues.ToArray());

            switch (identity.Model)
            {
                case ChipModel.MifareClassic1K:
                case ChipModel.MifareClassic4K:
                    ValidateClassicData(issues, identity, data);
                    break;
                case ChipModel.MifareUltralight:
                case ChipModel.MifareUltralightEv1_48:
                case ChipModel.MifareUltralightEv1_128:
                case ChipModel.MifareUltralightC:
                case ChipModel.MifareUltralightNano:
                    ValidateUltralightData(issues, identity, data);
                    break;
                case ChipModel.Em4100:
                case ChipModel.HidProxH10301:
                    issues.Add(Warn("DataNotApplicable", "Tento LF model nemá paměťový layout popsaný poli Block0/Memory."));
                    break;
                case ChipModel.RawUid:
                    issues.Add(Warn("DataNotApplicable", "Pro RawUid není definován modelový význam polí Block0/Memory."));
                    break;
                default:
                    issues.Add(Error("ModelUnknown", "Paměťová data nelze validovat pro neznámý model."));
                    break;
            }

            return Array.AsReadOnly(issues.ToArray());
        }

        public static IReadOnlyList<ValidationIssue> Validate(CardSnapshot? snapshot) =>
            Validate(snapshot, DateTimeOffset.UtcNow);

        public static IReadOnlyList<ValidationIssue> Validate(CardSnapshot? snapshot, DateTimeOffset now)
        {
            var issues = new List<ValidationIssue>();
            if (snapshot is null)
            {
                issues.Add(Error("SnapshotMissing", "Snímek nebyl zadán."));
                return Array.AsReadOnly(issues.ToArray());
            }

            if (snapshot.Identity is null)
                issues.Add(Error("IdentityMissing", "Snímek neobsahuje identitu."));
            else
            {
                issues.AddRange(Validate(snapshot.Identity));
                issues.AddRange(ValidateData(snapshot.Identity, snapshot.Data));
            }

            if (snapshot.Provenance is null)
                issues.Add(Error("ProvenanceMissing", "Snímek neobsahuje provenienci."));
            else
            {
                string source = snapshot.Provenance.Source?.Trim() ?? string.Empty;
                if (source.Length == 0 || string.Equals(source, "Unknown", StringComparison.OrdinalIgnoreCase))
                    issues.Add(Warn("ProvenanceUnknown", "Původ pozorování není vyplněn."));
                if (snapshot.Provenance.CapturedAt is DateTimeOffset captured && captured > now + FutureClockTolerance)
                    issues.Add(Error("CapturedAtFuture", "Čas pořízení je více než pět minut v budoucnosti."));
                if (string.Equals(source, "ReadCard", StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(snapshot.Provenance.Reader))
                    issues.Add(Warn("ReaderMissing", "Zdroj ReadCard nemá uvedenou čtečku."));
            }

            return Array.AsReadOnly(issues.ToArray());
        }

        public static bool IsConsistent(ChipIdentity? identity) => !HasErrors(Validate(identity));
        public static bool IsConsistent(CardSnapshot? snapshot) => !HasErrors(Validate(snapshot));

        private static void ValidateUltralightData(List<ValidationIssue> issues, ChipIdentity identity, ChipData data)
        {
            if (data.HasBlock0)
                issues.Add(Error("Block0NotApplicable", "Ultralight používá stránky po 4 bajtech; samostatný 16bajtový Classic Block0 sem nepatří."));
            if (data.MemorySpan.Length % 4 != 0)
                issues.Add(Error("MemoryAlignment", "Paměť Ultralight musí být uložena po 4bajtových stránkách."));
            if (data.MemorySpan.IsEmpty)
                return;

            if (RfidModelProfileCatalog.TryGet(identity.Model, out var profile) && profile.MemoryCapacityBytes is int totalCapacity)
            {
                if (data.MemorySpan.Length > totalCapacity)
                    issues.Add(Warn("MemoryCapacity", "Pozorovaný dump přesahuje doloženou celkovou EEPROM varianty " + identity.Model + " (" + totalCapacity + " B); ověřte model a rozsah dat."));
            }
            else if (identity.Model == ChipModel.MifareUltralight && data.MemorySpan.Length > 192)
            {
                // Generic family fallback only; Nano total EEPROM is intentionally unknown.
                issues.Add(Warn("MemoryVariant", "Data přesahují 192 B, což je největší doložená celková EEPROM v aktuálně pokrytých variantách; ověřte konkrétní model a rozsah dumpu."));
            }
        }

        private static void ValidateClassicData(List<ValidationIssue> issues, ChipIdentity identity, ChipData data)
        {
            ReadOnlySpan<byte> block0 = data.Block0Span;
            if (!block0.IsEmpty && block0.Length != 16)
                issues.Add(Error("Block0Length", "MIFARE Classic Block0 musí mít 16 bajtů."));

            if (block0.Length == 16 && identity.UidSpan.Length == 4)
            {
                if (!block0[..4].SequenceEqual(identity.UidSpan))
                    issues.Add(Warn("Block0UidMismatch", "UID v Block0 se liší od UID identity."));
                byte bcc = (byte)(block0[0] ^ block0[1] ^ block0[2] ^ block0[3]);
                if (block0[4] != bcc)
                    issues.Add(Warn("Block0BccMismatch", "BCC v Block0 neodpovídá XOR prvních čtyř bajtů."));
                if (identity.Sak is byte sak && block0[5] != sak)
                    issues.Add(Warn("Block0SakMismatch", "SAK v Block0 se liší od pozorovaného SAK."));
                if (identity.AtqaSpan.Length == 2 &&
                    (block0[6] != identity.AtqaSpan[0] || block0[7] != identity.AtqaSpan[1]))
                    issues.Add(Warn("Block0AtqaMismatch", "ATQA v Block0 se liší od pozorované hodnoty."));
            }

            ReadOnlySpan<byte> memory = data.MemorySpan;
            if (!memory.IsEmpty)
            {
                if (memory.Length % 16 != 0)
                    issues.Add(Error("MemoryAlignment", "MIFARE Classic paměť musí být zarovnána po 16bajtových blocích."));
                int capacity = identity.Model == ChipModel.MifareClassic4K ? 4096 : 1024;
                if (memory.Length > capacity)
                    issues.Add(Error("MemoryCapacity", "Uložená paměť překračuje kapacitu modelu."));
                if (block0.Length == 16 && memory.Length >= 16 && !memory[..16].SequenceEqual(block0))
                    issues.Add(Warn("Block0MemoryMismatch", "Samostatný Block0 se liší od prvních 16 bajtů úplného dumpu."));
            }
        }

        private static bool HasErrors(IReadOnlyList<ValidationIssue> issues) =>
            issues.Any(issue => issue.Severity == ValidationSeverity.Error);

        private static ValidationIssue Error(string code, string message) =>
            new(ValidationSeverity.Error, code, message);

        private static ValidationIssue Warn(string code, string message) =>
            new(ValidationSeverity.Warning, code, message);
    }
}