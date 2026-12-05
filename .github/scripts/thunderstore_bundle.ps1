$ErrorActionPreference = 'Stop'

$nebulaReleaseFolderName = 'nebula-NebulaMultiplayerMod'
$apiReleaseFolderName = 'nebula-NebulaMultiplayerModApi'
$releaseFolder = Join-Path 'dist' 'release'
$nebulaFolder = Join-Path $releaseFolder $nebulaReleaseFolderName
$apiFolder = Join-Path $releaseFolder $apiReleaseFolderName

if (-not (Test-Path -LiteralPath $nebulaFolder -PathType Container)) {
    throw "$nebulaFolder does not exist"
}
if (-not (Test-Path -LiteralPath $apiFolder -PathType Container)) {
    throw "$apiFolder does not exist"
}

$pluginInfo = Get-Content -Raw 'NebulaPatcher\PluginInfo.cs'
$pluginName = [regex]::Match($pluginInfo, 'PLUGIN_NAME = "(.*)";').Groups[1].Value
$pluginVersion = (Get-Content -Raw 'version.json' | ConvertFrom-Json).version

$apiPluginInfo = Get-Content -Raw 'NebulaAPI\NebulaModAPI.cs'
$apiName = [regex]::Match($apiPluginInfo, 'API_NAME = "(.*)";').Groups[1].Value
$apiVersion = (Get-Content -Raw 'NebulaAPI\version.json' | ConvertFrom-Json).version
if (-not $pluginName -or -not $pluginVersion -or -not $apiName -or -not $apiVersion) {
    throw 'Unable to read plugin or API metadata'
}

$changelog = Get-Content -Raw 'CHANGELOG.md'
$versionMatches = [regex]::Matches($changelog, '(?m)^\s*(\d+\.\d+(?:\.\d+)?(?:\.\d+)?):')
if ($versionMatches.Count -lt 2 -or $versionMatches[0].Groups[1].Value -ne $pluginVersion) {
    throw "CHANGELOG.md latest version does not match version.json ($pluginVersion)"
}
$bodyStart = $versionMatches[0].Index + $versionMatches[0].Length
$bodyLength = $versionMatches[1].Index - $bodyStart
$releaseBody = $changelog.Substring($bodyStart, $bodyLength).Trim()
Set-Content -LiteralPath (Join-Path $releaseFolder 'BODY.md') `
    -Value "# Alpha Version $pluginVersion`n`n### Changes`n$releaseBody" -Encoding utf8

$manifest = [ordered]@{
    name = $pluginName
    description = 'With this mod you will be able to play with your friends in the same game! Now supports combat mode in game version 0.10.35'
    version_number = $pluginVersion
    dependencies = @(
        'xiaoye97-BepInEx-5.4.17'
        "nebula-$apiName-$apiVersion"
        'PhantomGamers-IlLine-1.0.0'
        'starfi5h-BulletTime-1.6.0'
        'starfi5h-ErrorAnalyzer-1.3.3'
        'starfi5h-NebulaCompatibilityAssist-0.5.1'
    )
    website_url = 'https://github.com/NebulaModTeam/nebula'
}
$manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $nebulaFolder 'manifest.json') -Encoding utf8

$apiManifest = [ordered]@{
    name = $apiName
    description = 'API for other mods to work with the Nebula Multiplayer Mod. (Does NOT require Nebula)'
    version_number = $apiVersion
    dependencies = @('xiaoye97-BepInEx-5.4.17')
    website_url = 'https://github.com/NebulaModTeam/nebula'
}
$apiManifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $apiFolder 'manifest.json') -Encoding utf8

Copy-Item -LiteralPath 'thunderstore_icon.png' -Destination (Join-Path $nebulaFolder 'icon.png') -Force
Copy-Item -LiteralPath 'NebulaAPI\icon.png' -Destination (Join-Path $apiFolder 'icon.png') -Force
Copy-Item -LiteralPath 'README.md' -Destination (Join-Path $nebulaFolder 'README.md') -Force
Copy-Item -LiteralPath 'NebulaAPI\README.md' -Destination (Join-Path $apiFolder 'README.md') -Force
Copy-Item -LiteralPath 'CHANGELOG.md' -Destination (Join-Path $nebulaFolder 'CHANGELOG.md') -Force
Add-Content -LiteralPath (Join-Path $apiFolder 'README.md') -Value "`n$(Get-Content -Raw 'NebulaAPI\CHANGELOG.md')" -NoNewline
Copy-Item -LiteralPath 'LICENSE' -Destination (Join-Path $nebulaFolder 'nebula.LICENSE') -Force
Copy-Item -Path 'Licenses\*' -Destination $nebulaFolder -Recurse -Force
Copy-Item -LiteralPath 'LICENSE' -Destination (Join-Path $apiFolder 'nebula.LICENSE') -Force

$nebulaArchive = Join-Path $releaseFolder 'nebula-thunderstore.zip'
$apiArchive = Join-Path $releaseFolder 'nebula-api-thunderstore.zip'
$githubArchive = Join-Path $releaseFolder "Nebula_$pluginVersion.zip"
Compress-Archive -Path (Join-Path $nebulaFolder '*') -DestinationPath $nebulaArchive -Force
Compress-Archive -Path (Join-Path $apiFolder '*') -DestinationPath $apiArchive -Force

$tempFolder = Join-Path 'dist' 'tmp'
try {
    New-Item -Path $tempFolder -ItemType Directory -Force | Out-Null
    Copy-Item -LiteralPath $nebulaFolder -Destination $tempFolder -Recurse -Force
    Copy-Item -LiteralPath $apiFolder -Destination $tempFolder -Recurse -Force
    Compress-Archive -Path (Join-Path $tempFolder '*') -DestinationPath $githubArchive -Force
}
finally {
    Remove-Item -LiteralPath $tempFolder -Recurse -Force -ErrorAction SilentlyContinue
}

$tcliPath = $env:TCLI_PATH
if ([string]::IsNullOrWhiteSpace($tcliPath) -or
    -not (Test-Path -LiteralPath $tcliPath -PathType Leaf)) {
    throw "Thunderstore CLI not found: $tcliPath"
}
$apiPublishOutput = & $tcliPath publish --file $apiArchive 2>&1
$apiPublishExitCode = $LASTEXITCODE
if ($apiPublishExitCode -ne 0) {
    $apiPublishResponse = $apiPublishOutput -join ' '
    if ($apiPublishResponse -match 'Status code:\s*400\s+BadRequest' -and
        $apiPublishResponse -match 'Package of the same namespace, name and version already exists') {
        Write-Host "INFO: Thunderstore API package version $apiVersion already exists; continuing. Response: $apiPublishResponse"
    }
    else {
        Write-Output $apiPublishOutput
        throw "Thunderstore upload failed for $apiArchive (exit code $apiPublishExitCode)"
    }
}
else {
    Write-Output $apiPublishOutput
}
& $tcliPath publish --file $nebulaArchive
if ($LASTEXITCODE -ne 0) {
    throw "Thunderstore upload failed for $nebulaArchive (exit code $LASTEXITCODE)"
}
