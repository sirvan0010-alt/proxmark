# RFID model profile evidence register

This document records what the current profile fields can safely assert. A datasheet-backed profile is limited to the exact product family and revision cited; it does not identify an arbitrary card from UID length alone.

## Profile status

| Model | Evidence status | Supported assertions | Deliberately not asserted |
|---|---|---|---|
| MIFARE Classic 1K | DatasheetReviewed | ISO/IEC 14443 Type A; 4-byte NUID or 7-byte UID; 16-byte blocks; 1024-byte EEPROM | A 4-byte NUID is not guaranteed unique; UID length does not prove authenticity or exact chip identity |
| MIFARE Classic 4K | DatasheetReviewed | ISO/IEC 14443 Type A; 4-byte NUID or 7-byte UID; 16-byte blocks; 4096-byte EEPROM | A 4-byte NUID is not guaranteed unique; UID length does not prove authenticity or exact chip identity |
| MIFARE Ultralight (generic family) | Unverified | Provisional 7-byte serial and 4-byte page organization | No single capacity; use explicit variant profiles when known |
| MIFARE Ultralight EV1 48 B | DatasheetReviewed | 7-byte UID; 80-byte total EEPROM; 48-byte user R/W area | UID/ATQA alone do not prove exact silicon variant |
| MIFARE Ultralight EV1 128 B | DatasheetReviewed | 7-byte UID; 164-byte total EEPROM; 128-byte user R/W area | UID/ATQA alone do not prove exact silicon variant |
| MIFARE Ultralight C | DatasheetReviewed | 7-byte UID; 192-byte total EEPROM; 144-byte user R/W area | Total EEPROM is not all user-writable memory |
| MIFARE Ultralight Nano | ManufacturerDocumentReviewed | 7-byte UID; 40-byte user memory | Total EEPROM size is not asserted because the cited NXP fact sheet does not specify it |
| EM4100 | Unverified | Manufacturer datasheet describes a read-only 64-bit transmitted memory frame | The 64-bit frame is not equivalent to a 5-byte UID field; framing, header and parity need a dedicated parser contract |
| HID Prox H10301 | Unverified | Upstream Proxmark implementation documents a 26-bit Wiegand format and facility/card-number bounds | No HID-published primary format specification was located in this review; do not promote status on upstream code alone |

## Primary sources

1. NXP, **MF1S50YYX_V1**, MIFARE Classic EV1 1K, Product data sheet Rev. 3.2, 23 May 2018: https://www.nxp.com/docs/en/data-sheet/MF1S50YYX_V1.pdf
   - Sections 1.3–1.4 and 2: 7-byte UID and 4-byte NUID delivery variants.
   - Section 2.1 and 8.6: 1 kB EEPROM, 16 sectors, four 16-byte blocks per sector.
2. NXP, **MF1S70YYX_V1**, MIFARE Classic EV1 4K, Product data sheet Rev. 3.2, 23 November 2017: https://www.nxp.com/docs/en/data-sheet/MF1S70YYX_V1.pdf
   - Sections 1.3–1.4 and 2: 7-byte UID and 4-byte NUID delivery variants.
   - Sections 2.1 and 8.6: 4 kB EEPROM, 32 sectors of four blocks and 8 sectors of 16 blocks, each block 16 bytes.
3. NXP, **MF0ULX1**, MIFARE Ultralight EV1 product data sheet: https://www.nxp.com/docs/en/data-sheet/MF0ULX1.pdf
   - 640-bit / 80-byte EEPROM with 48-byte user R/W area; 1312-bit / 164-byte EEPROM with 128-byte user R/W area; 7-byte UID.
4. NXP, **MF0ICU2**, MIFARE Ultralight C product data sheet: https://www.nxp.com/docs/en/data-sheet/MF0ICU2.pdf
   - 1536-bit / 192-byte total EEPROM; 36 pages / 144 bytes user R/W area; 7-byte UID.
5. NXP, **MIFARE Ultralight Nano** fact sheet: https://www.nxp.com/docs/en/fact-sheet/MIFARE-ULTRALIGHT-NANO-FS.pdf
   - 40-byte user memory, 7-byte UID and ISO/IEC 14443 Type A. The cited fact sheet does not state total EEPROM size, so the profile leaves it unknown.
5. EM Microelectronic, **EM4100**, Read Only Contactless Identification Device, 2004 datasheet (copy hosted by a third-party mirror): https://cxem.net/guard/files/3-83_EM4100.pdf
   - Describes a factory-programmed 64-bit memory array and read-only RF transponder operation. Kept unverified in code because the current identity model does not distinguish frame bits from an extracted identifier.
6. Proxmark upstream H10301 implementation: https://github.com/Proxmark/proxmark3/blob/master/client/hidcardformats.c
   - Implementation reference only, not a vendor primary specification. HID profile remains unverified.

## Ultralight variant memory model

The generic `MifareUltralight` family entry remains an unverified compatibility fallback. Explicit profiles are now available:

| Variant | User R/W memory | Total EEPROM | Page size |
|---|---:|---:|---:|
| EV1 48 B | 48 B | 80 B | 4 B |
| EV1 128 B | 128 B | 164 B | 4 B |
| C | 144 B | 192 B | 4 B |
| Nano | 40 B | Not asserted | 4 B |

The profile separates `UserMemoryCapacityBytes` from `MemoryCapacityBytes` (total EEPROM). A full memory dump can contain manufacturer, UID, lock, OTP, counter and configuration pages in addition to user data. The validator uses total EEPROM only when the cited primary source establishes it. Nano's user-memory figure is known, but its total EEPROM is intentionally left null rather than guessed. The generic profile retains its 192-byte diagnostic envelope only as a family fallback.

## Promotion policy

- `DatasheetReviewed`: only when the cited primary datasheet directly supports the fields represented by that exact profile.
- `ManufacturerDocumentReviewed`: a primary manufacturer fact sheet supports the limited claims, but it is not mislabelled as a product datasheet.
- `UpstreamReviewed`: only when the exact upstream revision and the narrow implementation claim are recorded. Upstream code is not automatically equivalent to a silicon datasheet.
- `Unverified`: retain when the enum combines multiple variants or when the model fields do not represent the source's data semantics without ambiguity.

No physical PM5 or card read is claimed by this document.
