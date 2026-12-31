[CmdletBinding()]
param([string]$GameDir, [switch]$Install, [switch]$Test, [switch]$CheckUpgrade)

$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
if (!$GameDir) {
    $roots = @((Get-Location).Path, (Split-Path -Parent $src))
    $steam = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) { $roots += Join-Path $steam 'steamapps\common\Sons Of The Forest' }
    $GameDir = $roots | Where-Object { Test-Path -LiteralPath (Join-Path $_ 'SonsOfTheForest.exe') -PathType Leaf } | Select-Object -First 1
}
if (!$GameDir -or !(Test-Path -LiteralPath (Join-Path $GameDir 'SonsOfTheForest.exe') -PathType Leaf)) {
    throw 'Pass -GameDir with the path to the folder containing SonsOfTheForest.exe.'
}
$game = (Resolve-Path -LiteralPath $GameDir).ProviderPath
foreach ($f in '_Redloader\net6\SonsSdk.dll','_Redloader\net6\Redloader.dll','_Redloader\Game\Sons.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $game $f) -PathType Leaf)) {
        throw "Missing $f. Launch the game once with SotF Mods Launcher and exit before building."
    }
}
function Require-ClosedGame {
    if (Get-Process -Name SonsOfTheForest -ErrorAction SilentlyContinue) { throw 'Close the game before installation.' }
}
if ($Install -and $CheckUpgrade) { throw 'Use either -Install or -CheckUpgrade.' }
if ($Install) { Require-ClosedGame }

$dotnet = $null
$candidates = @((Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'), (Get-Command 'dotnet.exe' -ErrorAction SilentlyContinue).Source)
foreach ($candidate in $candidates) {
    if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf)) {
        $sdks = @(& $candidate --list-sdks)
        if ($sdks -match '^(8|9|[1-9][0-9]+)\.') { $dotnet = $candidate; break }
    }
}
if (!$dotnet) { throw 'Install .NET SDK 8 or later (not just the runtime).' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
if ($Test) {
    & $dotnet run --project (Join-Path $src 'tests\Offline.csproj') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Offline tests failed. Installation stopped.' }
}
& $dotnet build (Join-Path $src 'TeamTeleport.csproj') -c Release --nologo "-p:GameRoot=$game" --no-incremental
if ($LASTEXITCODE -ne 0) { throw 'Mod build failed. Installation stopped.' }

$dll = Join-Path $src 'bin\Release\net6.0\TeamTeleport.dll'
$manifest = Join-Path $src 'manifest.json'
$meta = [IO.File]::ReadAllText($manifest) | ConvertFrom-Json
$assembly = [Reflection.AssemblyName]::GetAssemblyName($dll)
if ($assembly.Name -cne 'TeamTeleport' -or $meta.id -cne 'TeamTeleport' -or
    $meta.type -cne 'Mod' -or $meta.platform -cne 'Client' -or $meta.version -ne $assembly.Version.ToString(3)) {
    throw 'Assembly and manifest do not match.'
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dist = Join-Path $src 'dist'
[void][IO.Directory]::CreateDirectory($dist)
function Make-Zip([string]$name, [System.Collections.IDictionary]$files) {
    $path = Join-Path $dist $name
    $buffer = New-Object IO.MemoryStream
    try {
        $archive = [IO.Compression.ZipArchive]::new($buffer, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($entry in $files.Keys) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $files[$entry], $entry)
            }
        } finally { $archive.Dispose() }
        [IO.File]::WriteAllBytes($path, $buffer.ToArray())
    } finally { $buffer.Dispose() }
    $archive = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        if ($archive.Entries.Count -ne $files.Count) { throw "Bad archive: $path" }
        foreach ($entry in $files.Keys) {
            $stream = $archive.GetEntry($entry).Open()
            try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash } finally { $stream.Dispose() }
            if ($hash -ne (Get-FileHash -LiteralPath $files[$entry] -Algorithm SHA256).Hash) { throw "Invalid entry $entry" }
        }
    } finally { $archive.Dispose() }
    Write-Host "Verified: $path"
}

# The launcher expects forward slashes and a Mods/ prefix. No SDK or game libraries are redistributed.
$package = [ordered]@{ 'Mods/TeamTeleport/manifest.json' = $manifest; 'Mods/TeamTeleport.dll' = $dll }
Make-Zip "TeamTeleport-$($meta.version).zip" $package
$sourceList = Join-Path $src 'packaging\source-files.txt'
if (!(Test-Path -LiteralPath $sourceList -PathType Leaf)) { throw 'Missing packaging/source-files.txt.' }
$sources = [ordered]@{}
foreach ($line in [IO.File]::ReadAllLines($sourceList)) {
    $file = $line.Trim()
    if (!$file -or $file.StartsWith('#')) { continue }
    $sources["TeamTeleport/$file"] = Join-Path $src ($file -replace '/', '\')
}
Make-Zip "TeamTeleport-$($meta.version)-source.zip" $sources

if ($Install -or $CheckUpgrade) {
    foreach ($item in 'Mods-disabled\TeamTeleport.dll','Mods-disabled\TeamTeleport') {
        if (Test-Path -LiteralPath (Join-Path $game $item)) { throw 'Found a disabled copy. Manage it in SotF Mods Launcher first.' }
    }
    # Only allow upgrading the exact original release. Do not change unrelated mods or launcher profiles.
    $original = @{
        'Mods/TeamTeleport.dll' = 'D7F151F6CFADAE71658B0AD77E9D182E144FC5CC05663475F3D8A6FE292A2A50'
        'Mods/TeamTeleport/manifest.json' = '6D6DEFC67F4DA2DA072F51FEED6C4BD88C5B2E1C1AF25ADB36603206E299F809'
    }
    $existing = @{}
    $mode = 'New installation'
    foreach ($entry in $package.Keys) {
        $target = Join-Path $game $entry
        if (!(Test-Path -LiteralPath $target)) { continue }
        $hash = (Get-FileHash -LiteralPath $target).Hash
        if ($hash -ne $original[$entry] -and $hash -ne (Get-FileHash -LiteralPath $package[$entry]).Hash) {
            throw "Unknown file, not replacing: $target"
        }
        $existing[$entry] = $hash
    }
    if ($existing.Count -gt 0) {
        $mode = 'Already installed'
        foreach ($entry in $package.Keys) {
            if ($existing[$entry] -ne (Get-FileHash -LiteralPath $package[$entry]).Hash) { $mode = 'Upgrade from 1.0.0' }
        }
        if ($mode -eq 'Upgrade from 1.0.0') {
            foreach ($entry in $package.Keys) {
                if ($existing[$entry] -ne $original[$entry]) { throw 'Partial/mixed installation. Check the two TeamTeleport files first.' }
            }
        }
    }
    Write-Host "$mode -> TeamTeleport $($meta.version) | $game"
    if ($CheckUpgrade) { Write-Host 'Dry run only. No game files changed.'; return }
    if ($mode -eq 'Already installed') { return }
    Require-ClosedGame
    if ($existing.Count) {
        $backup = Join-Path $src ('backups\1.0.0-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
        foreach ($entry in $package.Keys) {
            $copy = Join-Path $backup $entry
            [void][IO.Directory]::CreateDirectory((Split-Path -Parent $copy))
            [IO.File]::Copy((Join-Path $game $entry), $copy, $false)
            if ((Get-FileHash -LiteralPath $copy).Hash -ne $original[$entry]) { throw 'Backup check failed.' }
        }
        Write-Host "Verified old version backup: $backup"
    }
    [void][IO.Directory]::CreateDirectory((Join-Path $game 'Mods\TeamTeleport'))
    $written = @()
    try {
        Require-ClosedGame
        foreach ($entry in $package.Keys) {
            $target = Join-Path $game $entry
            if ($existing.Count -and (Get-FileHash -LiteralPath $target).Hash -ne $original[$entry]) { throw "Changed during upgrade: $target" }
            [IO.File]::Copy($package[$entry], $target, [bool]$existing.Count)
            $written += $entry
            if ((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $package[$entry]).Hash) {
                throw "Installed file mismatch: $target"
            }
            Write-Host "Installed and verified: $target"
        }
    } catch {
        if ($existing.Count) {
            foreach ($entry in $written) { [IO.File]::Copy((Join-Path $backup $entry), (Join-Path $game $entry), $true) }
        }
        throw
    }
}
