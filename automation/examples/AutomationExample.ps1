[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$HostName,

    [string]$Port = "auto",
    [string]$User = "",
    [string]$Password = "",

    [Parameter(Mandatory = $true)]
    [string]$Destination,

    [ValidateSet("copy", "move")]
    [string]$Operation = "copy",

    [string[]]$Folders = @(),
    [string[]]$Types = @("图片", "视频", "音频", "文档", "压缩包", "安装包"),

    [switch]$Yes,
    [switch]$Silent
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$exe = Join-Path $repositoryRoot "Gallery-FTP-Transfer.exe"
if (-not (Test-Path -LiteralPath $exe)) {
    throw "Executable not found: $exe"
}
if ($Operation -eq "move" -and -not $Yes) {
    throw "Move deletes phone files. Pass -Yes explicitly."
}

New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$resultPath = Join-Path $Destination ".galleryftp-result.json"
$statusPath = Join-Path $Destination ".galleryftp-progress.json"
$reportPath = Join-Path $Destination "scan-report"

$arguments = @(
    "--automation",
    "--host", $HostName,
    "--port", $Port,
    "--user", $User,
    "--password", $Password,
    "--destination", $Destination,
    "--operation", $Operation,
    "--types", ($Types -join ","),
    "--result-json", $resultPath,
    "--status-json", $statusPath,
    "--report-dir", $reportPath
)
if ($Folders.Count -gt 0) {
    $arguments += @("--folders", ($Folders -join ","))
}
if ($Yes) {
    $arguments += "--yes"
}
if ($Silent) {
    $arguments += "--silent"
}

function Quote-ProcessArgument([string]$value) {
    if ($value -match '[\s"]') {
        return '"' + $value.Replace('"', '\"') + '"'
    }
    return $value
}

$argumentLine = ($arguments | ForEach-Object { Quote-ProcessArgument $_ }) -join " "
$process = Start-Process `
    -FilePath $exe `
    -ArgumentList $argumentLine `
    -WindowStyle Hidden `
    -Wait `
    -PassThru

if (Test-Path -LiteralPath $resultPath) {
    Get-Content -LiteralPath $resultPath -Raw
} else {
    throw "Automation finished without a result file. Exit code: $($process.ExitCode)"
}
exit $process.ExitCode
