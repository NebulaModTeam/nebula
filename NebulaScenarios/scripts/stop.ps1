# Stop scenario test instance Name on Windows: close its window, kill it if it has not quit after DSP_STOP_GRACE seconds.
# Returns once its process is gone. Settings: see common.ps1.
param([string]$Name)
$ErrorActionPreference = 'Stop'
if (-not $Name) { throw 'usage: stop.ps1 NAME' }
. (Join-Path $PSScriptRoot 'common.ps1')

$process = @(Get-Instance)
if (-not $process) { exit 0 }
# What the window's close button does
$process | ForEach-Object { $_.CloseMainWindow() | Out-Null }
$process | Wait-Process -Timeout $StopGrace -ErrorAction SilentlyContinue
$process | Where-Object { -not $_.HasExited } | Stop-Process -Force
$process | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
if (Get-Instance) { throw "$Name does not exit" }
