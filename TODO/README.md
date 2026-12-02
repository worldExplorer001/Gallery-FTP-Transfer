# Roadmap and Gap Analysis

This folder tracks work that is intentionally left for future releases. The current version is usable, but it should not yet be described as a fully mature desktop product.

## Priority overview

| Priority | Area                     | Why it matters                                       | Current state             | Target                           |
| -------- | ------------------------ | ---------------------------------------------------- | ------------------------- | -------------------------------- |
| P0       | License                  | Required for legal open-source distribution          | Not selected              | Add MIT / Apache-2.0 / GPL       |
| P0       | Signed release           | Reduces SmartScreen and supply-chain risk            | Unsigned EXE              | Authenticode signing             |
| P0       | Automated tests          | Prevents regressions in FTP parsing and copy safety  | Local scripted validation | Unit + integration test suite    |
| P1       | CI/CD                    | Makes releases repeatable                            | Manual build              | GitHub Actions build and release |
| P1       | Reconnect and resume     | Large transfers are sensitive to Wi-Fi interruptions | Stop with clear warning   | Reconnect and resume             |
| P1       | Versioned automation API | Other tools need stable contracts                    | JSON output documented    | JSON Schema and API version      |
| P2       | Config import            | Saved automation JSON cannot be loaded back yet      | Save only                 | Load, validate and migrate       |
| P2       | Installer                | Portable use is simple but lacks installation flow   | Portable EXE/ZIP          | Installer and uninstaller        |
| P2       | Multi-language UI        | Open-source audience is international                | Chinese UI                | Resource-based translations      |
| P3       | Accessibility            | Keyboard and screen-reader quality should improve    | Basic keyboard support    | Full accessibility review        |

## Maturity comparison

| Area | Current project | Mature open-source desktop project |
|---|---|---|
| Architecture | Clear modules, single desktop executable | Layered architecture, DI, formal API boundaries |
| Testing | Mock FTP and end-to-end scenarios | Automated unit, integration, compatibility and UI tests |
| Release process | PowerShell build script | CI matrix, reproducible builds, release automation |
| Security | Checksums, temporary files, size validation | Code signing, SBOM, dependency audit, threat model |
| Recovery | Stops safely on disconnect | Reconnect, resume, retry and transaction recovery |
| Configuration | Visual setup and JSON export | Import, migration, validation and schema version |
| Observability | Local log and result JSON | Structured diagnostics and redacted support bundle |
| Documentation | User, security, automation and history docs | Versioned docs site and contributor guide |
| Platform | Windows 10/11 | Wider testing and installer/update channels |

## Planned improvements

### Transfer reliability

- Resume partial downloads after reconnect.
- Preserve completed-file state across application restarts.
- Detect duplicate phone files using metadata and content hashes.
- Add optional transfer verification by file hash.

### FTP compatibility

- Add more Android file-manager LIST format parsers.
- Add EPSV and UTF-8 capability fallback tests.
- Test multiple OEM FTP servers and large directory trees.
- Record server-specific compatibility notes.

### Automation

- Publish a versioned JSON output schema.
- Add a loadable configuration template.
- Add progress callbacks for external process monitors.
- Provide additional examples for common automation frameworks.

### Product quality

- Add automated test and release pipelines.
- Add an installer and uninstaller.
- Add English UI localization.
- Add code signing and release provenance.
- Add accessibility and high-DPI review.

## Label guidance

| Label | Meaning |
|---|---|
| P0 | Required before a mature public release |
| P1 | High-value reliability or integration work |
| P2 | Product polish and broader adoption |
| P3 | Long-term quality improvements |
