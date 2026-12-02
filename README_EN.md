# Gallery-FTP-Transfer

[简体中文](README.md) | **English**

A portable Windows LAN file transfer application for browsing, scanning, copying, and moving files from Android phones.

Designed for repeated photo and video organization: connect to your phone, scan its files, select folders or individual files, and transfer them to your computer.

## Interface Preview

| Dark Theme                      | Light Theme                      |
| ------------------------------- | -------------------------------- |
| ![深色界面](images/ui-dark.png)<br> | ![浅色界面](images/ui-light.png)<br> |
![自动化配置](images/automation-config.png)

## Download

|Release Package|Contents|Recommended For|
|---|---|---|
|[`Gallery-FTP-Transfer.exe`](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.exe)|A standalone executable file.|Users who want to run the application directly without downloading an archive.|
|[`Gallery-FTP-Transfer.zip`](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.zip)|A ZIP archive containing the same application as the standalone EXE.|Users who prefer downloading or storing the application as a compressed package.|
|[`Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip`](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip)|EXE, complete source code, documentation, automation examples, interface previews, and checksum files.|Recommended for source code review, rebuilding, offline documentation access, or keeping a complete project archive.|

The complete public package includes `SHA256SUMS.txt`.

To verify the integrity of the extracted executable in PowerShell:

```
Get-FileHash .\Gallery-FTP-Transfer.exe -Algorithm SHA256
```

Compare the resulting hash with the corresponding `Gallery-FTP-Transfer.exe` entry in `SHA256SUMS.txt`.

## Project Overview

Gallery-FTP-Transfer turns the FTP remote management service built into many Android file managers into a browsable file source on Windows.

It can scan common media and document files, calculate folder sizes, record scanning errors, and copy or move selected files and folders. No additional client application is required on the phone.

Because the application handles local network addresses and phone credentials, its source code is publicly available for inspection and independent builds. Users do not have to rely exclusively on the prebuilt executable.

## ⭐ Quick Start

1. Enable FTP remote management in your phone's file manager. Keep the FTP management screen active.
    
2. Launch `Gallery-FTP-Transfer.exe`.
    
3. Enter the phone's IP address or hostname, port, account, and password.
    
4. Click **Connect and Read**.
    
5. Click **Start Scan**.
    
6. Select folders or individual files.
    
7. Choose a destination folder on your computer.
    
8. Select **Copy** or **Move**, then start the task.
    

We recommend using **Copy** the first time.

**Move** deletes the original phone file only after the local file has been written and successfully verified. The application cannot recover files that have already been deleted from the phone.

## System Requirements

- Windows 10 or Windows 11.
    
- .NET Framework 4.x included with Windows.
    
- Phone and computer connected to the same trusted Wi-Fi network.
    
- FTP remote management enabled in the phone's file manager.
    
- Phone FTP IP address or hostname, port, account, and password.
    

**Python is not required.** Python examples are provided only for external automation.

## Before You Connect

- Make sure the phone and computer are connected to the same trusted private network.
    
- Allow access to private networks when prompted by Windows Firewall.
    
- Do not use guest Wi-Fi, public Wi-Fi, or networks with AP isolation or client isolation enabled.
    
- Keep the phone's FTP remote management screen active during transfers.
    
- Make sure the destination folder exists, is writable, and has enough free space.
    

The Automation Settings window also provides local environment checks and FTP port checks.

## Features

- Connects to Android FTP remote management and automatically tries ports `2121` and `21`.
    
- Browses phone folders, marks priority scan directories, and scans media and document files.
    
- Filters and sorts files by type, name, extension, size, modification time, or path.
    
- Supports individual file selection, `Shift` range selection, folder selection, and selecting all current results.
    
- Uses temporary `.part` files and length verification for copying. Move deletes the original phone file only after the local file has been completely written.
    
- Generates Markdown scan reports and CSV file lists.
    
- Displays separate scanning and transfer progress, file reading speed, overall transfer speed, and disk write speed.
    
- Provides dark and light themes, in-window notifications, and optional notification sounds.
    
- Supports GUI, command-line interface, status JSON, and result JSON automation capabilities.
    

## Security and Privacy

- FTP remote management is generally unencrypted. Only transfer files over trusted local networks. Never expose the FTP port directly to the public internet.
    
- The application does not include telemetry or cloud upload functionality.
    
- Passwords are not written to normal runtime logs, status JSON, or result JSON.
    
- If you explicitly save automation settings, the configuration file may contain the phone password. Restrict access to this file and do not commit it to a public repository.
    
- Copy does not delete files from the phone. Move deletes the original phone file only after the local file has been completely written and its length has been verified.
    
- Local logs and scan reports may contain IP addresses, folder paths, and file names. Remove sensitive information before sharing diagnostic reports publicly.
    
- The executable does not currently have a commercial code-signing certificate. Windows may display an "Unknown Publisher" warning. You can verify the checksum or rebuild the application from the included source code.
    

For details, see the Security and Privacy documentation.

## Documentation

- Complete User Guide (Chinese)
    
- v1.0.0 GitHub Release Notes
    
- Version History
    
- Security and Privacy
    
- Automation Interface and Examples
    
- Roadmap and Known Gaps
    
- Source Build Script
    

See the `docs/` directory for detailed documentation.

## Build from Source

The public release package already includes the source code.

Run the following command from the package root directory:

```
.\build.ps1
```

The build script uses the C# compiler included with Windows .NET Framework. Visual Studio, the .NET SDK, and Python are not required.

## License

Gallery-FTP-Transfer is licensed under the **GNU General Public License v3.0 only (**`**GPL-3.0-only**`**)**.

You are free to use, study, share, modify, and redistribute this project, provided that you comply with the terms of the license.

When distributing modified versions, you must fulfill the GPL requirements regarding source code availability and license notices.

This software is provided without any warranty.

See the [`LICENSE`](LICENSE) file for the complete license text.