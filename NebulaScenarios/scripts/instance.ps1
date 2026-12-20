# Start scenario test instance Name (host, clientA or clientB) on Windows, set up first: own BepInEx and documents
# folders, junctions to the game's folders and copies of its files, a copy of the agent. Rest = game args.
# Settings: see common.ps1.
param([string]$Name)
$ErrorActionPreference = 'Stop'
if (-not $Name) { throw 'usage: instance.ps1 NAME [game args]' }
. (Join-Path $PSScriptRoot 'common.ps1')
$agent = Join-Path (Split-Path $PSScriptRoot) 'NebulaScenarios.Agent\bin'
$plugins = 'nebula-NebulaMultiplayerMod', 'nebula-NebulaMultiplayerModApi'

if (-not (Test-Path "$agent\NebulaScenarios.Agent.dll")) { throw "Scenario agent not built: $agent" }
if (-not (Test-Path "$GameDir\DSPGAME.exe")) { throw "Game not found: $GameDir" }
foreach ($plugin in $plugins) {
    if (-not (Test-Path "$GameDir\BepInEx\plugins\$plugin")) { throw "Nebula not built into the game: $plugin missing" }
}
if (Get-Instance) { throw "$Name still runs; stop it first with stop.ps1 $Name" }

# Own documents folder (saves, options, the menu demo's temp save) through the game's Configs\path.txt,
# so instances starting together do not lock each other's files.
New-Item -ItemType Directory -Force "$Dir\Configs", "$Dir\BepInEx\config", "$Dir\BepInEx\plugins" | Out-Null
[IO.File]::WriteAllText("$Dir\Configs\path.txt", ($Dir -replace '\\', '/') + '/')
# Without achievement data the game stops before the main menu, and without options it waits on its language choice.
$docs = "$Dir\Dyson Sphere Program"
New-Item -ItemType Directory -Force $docs | Out-Null
foreach ($data in 'Achievement', 'Property', 'options.xml') {
    if (Test-Path "$docs\$data") { continue }
    if (-not (Test-Path "$Documents\$data")) { throw "$Documents\$data missing: start the game once without mods" }
    Copy-Item -Recurse "$Documents\$data" $docs
}

# Junctions to the game's folders, BepInEx core and the Nebula plugins, copies of its files: neither needs admin rights.
# What the instance has of its own stays.
function Join-Folder([string]$Link, [string]$Target) {
    if (-not (Test-Path $Link)) { New-Item -ItemType Junction -Path $Link -Value $Target | Out-Null }
}
foreach ($entry in Get-ChildItem -Force $GameDir) {
    $own = Join-Path $Dir $entry.Name
    if ($entry.PSIsContainer) {
        Join-Folder $own $entry.FullName
    }
    elseif (-not (Test-Path $own) -or (Get-Item $own).LastWriteTimeUtc -ne $entry.LastWriteTimeUtc) {
        Copy-Item $entry.FullName $own -Force
    }
}
Join-Folder "$Dir\BepInEx\core" "$GameDir\BepInEx\core"
foreach ($plugin in $plugins) {
    Join-Folder "$Dir\BepInEx\plugins\$plugin" "$GameDir\BepInEx\plugins\$plugin"
}
$ownAgent = "$Dir\BepInEx\plugins\nebula-ScenarioAgent"
if (Test-Path $ownAgent) { Remove-Item -Recurse -Force $ownAgent }
Copy-Item -Recurse $agent $ownAgent
foreach ($plugin in $TestPlugins -split ';' | Where-Object { $_ }) {
    if (-not (Test-Path $plugin -PathType Container)) { throw "DSP_TEST_PLUGINS: $plugin is not a folder" }
    $own = Join-Path "$Dir\BepInEx\plugins" (Split-Path $plugin -Leaf)
    if (Test-Path $own) { Remove-Item -Recurse -Force $own }
    Copy-Item -Recurse $plugin $own
}

# The game quits unless Steam runs logged in. ActiveUser stays set after Steam was killed, so reset it before a start.
$activeProcess = 'HKCU:\Software\Valve\Steam\ActiveProcess'
if (-not (Get-Process -Name steam -ErrorAction SilentlyContinue)) {
    if (-not $SteamExe) { throw 'Steam not found; set DSP_STEAM_EXE' }
    Set-ItemProperty $activeProcess -Name ActiveUser -Value 0 -ErrorAction SilentlyContinue
    Write-Output 'Starting Steam...'
    Start-Process $SteamExe -ArgumentList '-silent'
}
$until = (Get-Date).AddMinutes(3)
while (-not (Get-ItemProperty $activeProcess -ErrorAction SilentlyContinue).ActiveUser) {
    if ((Get-Date) -gt $until) { throw 'Steam not logged in after 3 minutes' }
    Start-Sleep -Seconds 2
}

# Like Steam starts it: the game folder as working directory, the app id in the environment.
$env:SteamAppId = $env:SteamGameId = '1366540'
# Start-Process joins the arguments with spaces and quotes none.
$gameArgs = @('-logFile', "$Dir\player.log") + $args | ForEach-Object { if ($_ -match '\s') { "`"$_`"" } else { $_ } }
Start-Process $Exe -WorkingDirectory $Dir -ArgumentList $gameArgs
