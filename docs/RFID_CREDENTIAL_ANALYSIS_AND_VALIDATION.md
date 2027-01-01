# RFID Credential Analysis and Validation — superseded legacy specification

**Status:** Historical reference only. This document was originally written for the unfinished, dormant Windows-only Proxmark5 Control Center. It is not the active product specification and must not be used to constrain new ProxmarkStudio implementation work.

**Active project:** [sirvan0010-alt/ProxmarkStudio](https://github.com/sirvan0010-alt/ProxmarkStudio)

**Active project plan:** [ProxmarkStudio Master Project Plan](https://github.com/sirvan0010-alt/ProxmarkStudio/blob/feature/wireless-workbench/docs/MASTER_PROJECT_PLAN.md)

**Maintained firmware/client source:** [RfidResearchGroup/proxmark3](https://github.com/RfidResearchGroup/proxmark3)

**Historical Iceman fork:** [iceman1001/proxmark3](https://github.com/iceman1001/proxmark3) — archived/deprecated; use for historical source comparison, not as the current upstream baseline.

## Supersession notice

The previous version contained product-level restrictions on credential testing, candidate generation, UID sweeps, emulation and live-reader validation. Those restrictions are superseded for the new ProxmarkStudio project and must not be copied into AI-agent instructions as binding scope rules.

This replacement page is intentionally an index rather than a new feature restriction list. It preserves the historical topic areas that may be useful for technical research:

- LF/HF card identification and protocol classification;
- identifier structure and format analysis;
- cryptographic and protocol security assessment;
- reader-field and protocol observation;
- credential data models and evidence capture;
- test-data and candidate-generation architecture;
- MIFARE Classic memory layout and dump handling;
- emulation workflow and Proxmark client integration;
- laboratory test design, test automation and hardware verification;
- reporting, provenance, repeatability and regression tests.

## Current implementation authority

Determine requirements and implementation scope from ProxmarkStudio's current source, issues and Master Project Plan. Verify all firmware/client behaviour against the maintained RRG source. Do not treat this legacy document, its old acceptance criteria or its former implementation sequence as current instructions.

The original technical discussion remains available in the repository history. New design decisions and implementation status must be recorded in ProxmarkStudio.
