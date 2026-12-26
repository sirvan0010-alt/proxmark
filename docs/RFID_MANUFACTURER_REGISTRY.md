# ISO14443-A manufacturer registry

The Core manufacturer lookup is a data-only lookup for the manufacturer identifier in the first byte of a normalized ISO14443-A UID. It does not identify an exact chip model, prove authenticity, or establish that a credential is authorized.

## Source and version

- Upstream repository: [RfidResearchGroup/proxmark3](https://github.com/RfidResearchGroup/proxmark3)
- Source file: `client/src/cmdhf14a.c`
- Pinned source commit: `f18ee01f0340654fd1bb3436d848a945e2066b43`
- Source table comment: based on ISO/IEC JTC1/SC17 Standing Document 5, updated 20 September 2024.

The table is mirrored as a versioned snapshot in `ManufacturerPrefixAnalyzer.cs`. The upstream `0x00` entry is a “no tag-info available” sentinel and is deliberately not exposed as a manufacturer.

## Interpretation

- Pass the normalized UID bytes, not the 5-byte cascade-level anticollision blocks.
- Only 4-, 7- and 10-byte ISO14443-A UID lengths are accepted by `DetectManufacturer`.
- Unknown codes and unsupported lengths return `null`.
- The first UID byte is only a manufacturer-code lookup key. It is not a cryptographic identity, proof of chip authenticity, or a reliable exact-product identifier.
- The registry is a snapshot. Updating it requires recording a new upstream commit and reviewing the data diff.

## Validation

The xUnit tests cover the previously misassigned values (including `0x08`, `0x28`, `0x30`, `0x39`, `0x40` and `0x50`), representative additional entries, unknown values, invalid UID lengths and null input.
