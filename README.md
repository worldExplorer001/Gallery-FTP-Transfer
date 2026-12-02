# Gallery-FTP-Transfer

[中文说明](README.zh-CN.md)

A portable Windows app for browsing and transferring files from an Android phone over the local network. It is designed to make repeated photo and video transfers simpler: connect to the phone, scan once, choose folders or files, and copy or move them to a selected computer folder.

The project is open for inspection because trust matters for a tool that receives your LAN address and phone credentials. The program does not require a cloud account, does not upload files to a remote service, and does not write passwords to its runtime log.

## Interface

| Dark theme | Light theme |
|---|---|
| ![Dark interface](images/ui-dark.png) | ![Light interface](images/ui-light.png) |

![Automation settings](images/automation-config.png)

## Requirements

- Windows 10 or Windows 11.
- The .NET Framework 4.x included with Windows.
- Phone and computer on the same trusted Wi-Fi network.
- FTP remote management enabled in the phone's file manager.
- Phone FTP IP address, account, and password.

Python is **not required**. Python examples are provided only for external automation.

## Download and run

### 1. Standalone EXE

[Download the standalone EXE](Gallery-FTP-Transfer.exe) and double-click it. No installation is required.

### 2. Portable package

Download `Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip`, extract it, then double-click `Gallery-FTP-Transfer.exe`.

The package includes user documentation, privacy information, automation examples, and interface previews.

### 3. Source-included package

The public tool package includes the source tree, so a separate source download is not required. Developers can either:

- Run the included prebuilt `Gallery-FTP-Transfer.exe`.
- Run `build.ps1` to rebuild the executable from `src/`.

The build uses the C# compiler bundled with Windows .NET Framework. No external SDK or Python environment is required.

## Quick use

1. Start FTP remote management in the phone's file manager.
2. Open `Gallery-FTP-Transfer.exe`.
3. Enter the phone IP, account, and password.
4. Select **Connect and Read**.
5. Select **Start Scan**.
6. Choose folders or individual files.
7. Choose a computer folder.
8. Select Copy or Move and start the task.

Use Copy first. Move deletes phone files only after the local copy has been written and size-checked.

## Before connecting

- Confirm both devices are on the same Wi-Fi.
- Keep the phone's remote-management screen active.
- Allow Windows access to the private network.
- Do not use guest Wi-Fi or a network with device isolation enabled.
- Check that the target folder exists and has enough free space.

The Automation Settings window includes a local environment check and FTP port check.

## Safety and trust

- FTP is unencrypted and should only be used on a trusted local network.
- Passwords are not written to normal runtime logs or result JSON.
- Automation configuration files can contain a password if you explicitly save one.
- Source code is included for review.
- `docs/SECURITY_PRIVACY.md` explains data handling.
- `docs/VERSION_HISTORY.md` records release history and validation.
- `SHA256SUMS.txt` can be used to verify file integrity.
- The executable has no commercial code-signing certificate yet. You may rebuild it from source if preferred.

## Documentation

- [Detailed user guide (Chinese)](docs/USER_GUIDE.md)
- [Version history](docs/VERSION_HISTORY.md)
- [Security and privacy](docs/SECURITY_PRIVACY.md)
- [Automation interface](automation/README.md)
- [Roadmap and known gaps](TODO/README.md)

Version and privacy files are kept inside `docs/` so the package root remains simple.

## What comes next

The project roadmap focuses on automated tests, CI builds, signed releases, resumable transfers, reconnect handling, a versioned automation schema, installer support, and broader Android FTP compatibility.

See [TODO/README.md](TODO/README.md) for the visual priority table and the gap analysis against mature desktop projects.

## License

No open-source license has been selected yet. The maintainer must add a license before public distribution. See [docs/LICENSE_PENDING.md](docs/LICENSE_PENDING.md).
