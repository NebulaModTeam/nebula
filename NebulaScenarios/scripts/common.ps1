# Shared by instance.ps1 and stop.ps1 for instance $Name: where it lives and how to find its process.
# Set the variables to change the defaults.
function Get-Setting([string]$Variable, $Default) {
    $value = [Environment]::GetEnvironmentVariable($Variable)
    if ($value) { $value } else { $Default }
}

$GameDir = Get-Setting DSP_GAME_DIR 'C:\Program Files (x86)\Steam\steamapps\common\Dyson Sphere Program'
# Instances, each in a folder of its name
$TestDir = Get-Setting DSP_TEST_DIR 'C:\DSP-Test'
# A played install's documents folder, which new instances copy their start data from.
$Documents = Get-Setting DSP_DOCUMENTS ([Environment]::GetFolderPath('MyDocuments') + '\Dyson Sphere Program')
$SteamExe = Get-Setting DSP_STEAM_EXE (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamExe
# Plugin folders of other mods, separated by ";", that instance.ps1 copies into each instance's BepInEx\plugins on every start.
$TestPlugins = Get-Setting DSP_TEST_PLUGINS ''
# Seconds an instance gets to quit before stop.ps1 kills it
$StopGrace = [int](Get-Setting DSP_STOP_GRACE 30)

$Dir = Join-Path $TestDir $Name
$Exe = Join-Path $Dir 'DSPGAME.exe'
function Get-Instance { Get-Process -Name DSPGAME -ErrorAction SilentlyContinue | Where-Object Path -eq $Exe }
