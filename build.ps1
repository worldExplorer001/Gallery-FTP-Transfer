param(
    [string]$OutputDirectory = ""
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $root "dist"
}
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$cscCandidates = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
)
$csc = $cscCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw "Windows .NET Framework C# compiler was not found."
}

$sourceDirectory = Join-Path $root "src"
$sources = @(
    "Media.cs",
    "FtpClient.cs",
    "Scanner.cs",
    "CopyService.cs",
    "ReportWriter.cs",
    "AutomationOptions.cs",
    "AutomationDialog.cs",
    "ThemeUi.cs",
    "ThemedMessageBoxForm.cs",
    "MainForm.cs",
    "Program.cs",
    "AssemblyInfo.cs"
) | ForEach-Object { Join-Path $sourceDirectory $_ }

$executable = Join-Path $OutputDirectory "Gallery-FTP-Transfer.exe"
& $csc `
    /nologo `
    /target:winexe `
    /platform:anycpu `
    /optimize+ `
    /out:"$executable" `
    /win32manifest:"$(Join-Path $sourceDirectory 'app.manifest')" `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$hash = Get-FileHash -LiteralPath $executable -Algorithm SHA256
Set-Content -LiteralPath (Join-Path $OutputDirectory "SHA256.txt") `
    -Value "$($hash.Hash)  Gallery-FTP-Transfer.exe" `
    -Encoding utf8

Get-Item -LiteralPath $executable |
    Select-Object FullName, Length, LastWriteTime
