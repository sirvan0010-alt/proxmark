# RFID model profile evidence register

This document records what the current profile fields can safely assert. A datasheet-backed profile is limited to the exact product family and revision cited; it does not identify an arbitrary card from UID length alone.

## Profile status

| Model | Evidence status | Supported assertions | Deliberately not asserted |
|---|---|---|---|
| MIFARE Classic 1K | DatasheetReviewed | ISO/IEC 14443 Type A; 4-byte NUID or 7-byte UID; 16-byte blocks; 1024-byte EEPROM | A 4-byte NUID is not guaranteed unique; UID length does not prove authenticity or exact chip identity |
| MIFARE Classic 4K | DatasheetReviewed | ISO/IEC 14443 Type A; 4-byte NUID or 7-byte UID; 16-byte blocks; 4096-byte EEPROM | A 4-byte NUID is not guaranteed unique; UID length does not prove authenticity or exact chip identity |
| MIFARE Ultralight (generic family) | Unverified | Provisional 7-byte serial and 4-byte page organization | No single capacity: EV1, C and Nano differ; generic enum does not distinguish variants |
| EM4100 | Unverified | Manufacturer datasheet describes a read-only 64-bit transmitted memory frame | The 64-bit frame is not equivalent to a 5-byte UID field; framing, header and parity need a dedicated parser contract |
| HID Prox H10301 | Unverified | Upstream Proxmark implementation documents a 26-bit Wiegand format and facility/card-number bounds | No HID-published primary format specification was located in this review; do not promote status on upstream code alone |

## Primary sources

1. NXP, **MF1S50YYX_V1**, MIFARE Classic EV1 1K, Product data sheet Rev. 3.2, 23 May 2018: https://www.nxp.com/docs/en/data-sheet/MF1S50YYX_V1.pdf
   - Sections 1.3–1.4 and 2: 7-byte UID and 4-byte NUID delivery variants.
   - Section 2.1 and 8.6: 1 kB EEPROM, 16 sectors, four 16-byte blocks per sector.
2. NXP, **MF1S70YYX_V1**, MIFARE Classic EV1 4K, Product data sheet Rev. 3.2, 23 November 2017: https://www.nxp.com/docs/en/data-sheet/MF1S70YYX_V1.pdf
   - Sections 1.3–1.4 and 2: 7-byte UID and 4-byte NUID delivery variants.
   - Sections 2.1 and 8.6: 4 kB EEPROM, 32 sectors of four blocks and 8 sectors of 16 blocks, each block 16 bytes.
3. NXP, **MIFARE Ultralight EV1** fact sheet: https://www.nxp.com/docs/en/fact-sheet/MIFARE-ULTRALIGHT-EV1-FS.pdf
   - Identifies 384-bit and 1024-bit user-memory variants (48/128 bytes) and a unique 7-byte serial number.
4. NXP, **MF0ICU2**, MIFARE Ultralight C product data sheet: https://www.nxp.com/docs/en/data-sheet/MF0ICU2.pdf
   - 48 pages × 4 bytes = 192 bytes total EEPROM; pages 4–39 provide 144 bytes user read/write area.
5. EM Microelectronic, **EM4100**, Read Only Contactless Identification Device, 2004 datasheet (copy hosted by a third-party mirror): https://cxem.net/guard/files/3-83_EM4100.pdf
   - Describes a factory-programmed 64-bit memory array and read-only RF transponder operation. Kept unverified in code because the current identity model does not distinguish frame bits from an extracted identifier.
6. Proxmark upstream H10301 implementation: https://github.com/Proxmark/proxmark3/blob/master/client/hidcardformats.c
   - Implementation reference only, not a vendor primary specification. HID profile remains unverified.

## Ultralight memory envelope used by validation

The generic `MifareUltralight` model currently covers multiple products. NXP's family documentation lists 48/128 bytes user memory for Ultralight EV1, 144 bytes user read/write memory for Ultralight C, and 192 bytes total EEPROM for Ultralight C. Therefore the generic validator:
- requires 4-byte page alignment;
- does not infer a single exact capacity for the generic family;
- does not warn merely because an observation is larger than 64 bytes;
- emits a warning above 192 bytes, which exceeds the largest total EEPROM size documented for the currently covered family variants.

This 192-byte envelope is a diagnostic guardrail, not a proof that every Ultralight-family part accepts 192 bytes of user data.

## Promotion policy

- `DatasheetReviewed`: only when the cited primary datasheet directly supports the fields represented by that exact profile.
- `UpstreamReviewed`: only when the exact upstream revision and the narrow implementation claim are recorded. Upstream code is not automatically equivalent to a silicon datasheet.
- `Unverified`: retain when the enum combines multiple variants or when the model fields do not represent the source's data semantics without ambiguity.

No physical PM5 or card read is claimed by this document.
