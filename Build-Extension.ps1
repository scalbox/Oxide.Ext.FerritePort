<#
.SYNOPSIS
    Builds Oxide.Ext.FerritePort.dll into the dist folder.

.DESCRIPTION
    The extension compiles against the assemblies of a Ferrite server with Oxide installed:
    Oxide.Core, Roslyn, Mono.Cecil, Harmony and Ferrite's own fixer. They are never committed
    and never shipped in the DLL, because the server already has them.

    With -FerriteRoot they are taken from a Ferrite server, or an SDK, already on disk: the
    folder that holds bin and the Oxide folder. Without it, the SDK in sdk/ferrite-linux is
    used, and downloaded there on first use by the scripts of rust-ferrite-port (the submodule
    in external/rust-ferrite-port): the server DLLs from Steam, Oxide for Ferrite from
    downloads.oxidemod.com.

    The engines are compiled from the submodule, which must be checked out (Update-Engines.ps1
    does it). Their version, the tag of the submodule, is written into the DLL and shown in the
    server log when the extension loads.

    Needs pwsh 7. The .NET 11 SDK is the one installed on the system when there is one;
    otherwise the official Microsoft archive is downloaded into sdk/tools/<rid>/dotnet-sdk,
    checked against its SHA-512, and used from there: nothing is installed on the system.

    On Linux, run Build-Extension.sh instead: it installs through the distribution's package
    manager what pwsh and .NET need and the system lacks, gets pwsh on .NET 11, then runs this
    script with the same parameters.

.PARAMETER FerriteRoot
    Folder of a Ferrite server or SDK with Oxide installed: it holds bin and oxide (or .oxide).
    Default: sdk/ferrite-linux, downloaded when missing.

.PARAMETER Version
    Version of the DLL, MAJOR.MINOR.PATCH. Default: 0.0.0, a local build. The release workflow
    passes the version of the tag.

.PARAMETER Update
    Brings sdk/ferrite-linux up to date before building: Steam sends only the files that
    changed, and Oxide for Ferrite is downloaded again.

.PARAMETER Help
    Shows this help and exits.

.EXAMPLE
    .\Build-Extension.ps1

    Builds against sdk/ferrite-linux, downloading it on first use.

.EXAMPLE
    .\Build-Extension.ps1 -FerriteRoot D:\Servers\Ferrite

    Builds against a Ferrite server already on disk, downloading nothing.

.EXAMPLE
    .\Build-Extension.ps1 -Version 1.2.0

    Builds version 1.2.0, as the release workflow does for the tag v1.2.0.
#>
#Requires -Version 7.0
[CmdletBinding()]
param(
    [string]$FerriteRoot,
    [string]$Version = '0.0.0',
    [switch]$Update,
    [switch]$Help
)

$ErrorActionPreference = 'Stop'

if ($Help) {
    Get-Help $PSCommandPath -Full
    exit 0
}

$root = $PSScriptRoot
$engines = [System.IO.Path]::Combine($root, 'external', 'rust-ferrite-port')
$common = Join-Path $engines 'common'

if (-not (Test-Path (Join-Path $common 'FerritePluginFixer.cs'))) {
    throw "The engines are missing from $engines`: run .\Update-Engines.ps1 first"
}

if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "-Version must be MAJOR.MINOR.PATCH, not '$Version'"
}

# The tools of rust-ferrite-port's scripts: the platform, the portable downloads, the SDK.
$platformFolder = 'win'
if ($IsLinux) { $platformFolder = 'linux' }
. ([System.IO.Path]::Combine($engines, $platformFolder, 'FerritePlatform.ps1'))
. (Join-Path $common 'FerriteToolchain.ps1')
. (Join-Path $common 'FerriteSdk.ps1')

$sdkDir = Join-Path $root 'sdk'
$toolsDir = Join-Path $sdkDir 'tools'

function Test-DotnetSdk11
{
    <#
    .SYNOPSIS
        Tells whether a dotnet has an SDK 11, which builds net11.0.
    .PARAMETER Dotnet
        The path of the dotnet executable to ask.
    .OUTPUTS
        System.Boolean: $true when it lists an SDK 11.*; $false when it does not, is missing or
        does not start.
    #>
    param([string]$Dotnet)

    if (-not $Dotnet -or -not (Test-Path $Dotnet)) { return $false }
    try
    {
        $sdks = & $Dotnet --list-sdks 2>$null
        return [bool]($sdks | Where-Object { $_ -match '^11\.' })
    }
    catch
    {
        return $false
    }
}

function Resolve-DotnetSdk
{
    <#
    .SYNOPSIS
        Finds the dotnet to build with, downloading a portable .NET 11 SDK when there is none.
    .DESCRIPTION
        Tries, in order, the dotnet on the PATH, the usual places of an installed .NET, and the
        portable one in sdk/tools/<rid>/dotnet-sdk, and takes the first that has an SDK 11.
        Otherwise the official archive of the latest SDK 11 is downloaded there from Microsoft,
        checked against the SHA-512 its release metadata publishes.
    .OUTPUTS
        System.String: the path of the dotnet executable.
    #>
    $platform = Get-FerritePlatform
    $executable = 'dotnet' + $platform.ExecutableSuffix
    $destination = Join-Path (Get-FerritePlatformToolsDir $toolsDir) 'dotnet-sdk'

    $candidates = @()
    $onPath = Get-Command 'dotnet' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($onPath) { $candidates += $onPath.Source }
    foreach ($dotnetRoot in $platform.DotnetRoots) {
        if ($dotnetRoot) { $candidates += (Join-Path $dotnetRoot $executable) }
    }
    $candidates += (Join-Path $destination $executable)

    foreach ($candidate in $candidates) {
        if (Test-DotnetSdk11 $candidate) { return $candidate }
    }

    Write-Host '.NET 11 SDK not found on the system nor in sdk/tools.' -ForegroundColor Yellow
    $metadata = Get-FerriteJson 'https://builds.dotnet.microsoft.com/dotnet/release-metadata/11.0/releases.json'
    $latest = [string]$metadata.'latest-sdk'
    $release = $metadata.releases | Where-Object { $_.sdk -and $_.sdk.version -eq $latest } | Select-Object -First 1
    $pattern = $platform.RuntimeArchive -replace '^dotnet-runtime-', 'dotnet-sdk-'
    $file = $null
    if ($release) {
        $file = $release.sdk.files |
                Where-Object { $_.rid -eq $platform.Rid -and $_.name -like $pattern } |
                Select-Object -First 1
    }
    if (-not $file) {
        throw "No $($platform.Rid) archive ($pattern) for the .NET SDK $latest in the release metadata"
    }

    Install-FerritePortableArchive -Uri $file.url -Destination $destination -Description "portable .NET SDK $latest" `
        -HashAlgorithm 'SHA512' -ExpectedHash ([string]$file.hash).ToUpperInvariant()

    $dotnet = Join-Path $destination $executable
    if ($IsLinux) { Set-FerriteExecutable $dotnet }
    if (-not (Test-DotnetSdk11 $dotnet)) {
        throw "The downloaded .NET SDK $latest does not start: $dotnet"
    }
    return $dotnet
}

$dotnet = Resolve-DotnetSdk

# The server assemblies: the ones given, or the SDK of rust-ferrite-port's scripts.
if (-not $FerriteRoot) {
    $FerriteRoot = Resolve-FerriteServerSdk -SdkDir $sdkDir -ToolsDir $toolsDir -Platform linux -Update:$Update
}

$FerriteRoot = (Resolve-Path $FerriteRoot).Path
$ferriteBin = Join-Path $FerriteRoot 'bin'
if (-not (Test-Path (Join-Path $ferriteBin 'Ferrite.Mods.Fix.dll'))) {
    throw "No bin/Ferrite.Mods.Fix.dll in $FerriteRoot`: -FerriteRoot must be a Ferrite server or SDK"
}

# Oxide is in oxide or .oxide (the Pterodactyl egg), otherwise in the first folder that has it.
# -Force: on Linux a folder whose name starts with a dot is hidden.
$oxideDir = $null
foreach ($name in 'oxide', '.oxide', (Join-Path 'oxide' '.oxide')) {
    $candidate = Join-Path $FerriteRoot $name
    if (Test-Path (Join-Path $candidate 'Oxide.Core.dll')) {
        $oxideDir = $candidate
        break
    }
}
if (-not $oxideDir) {
    $found = Get-ChildItem $FerriteRoot -Recurse -Force -Filter 'Oxide.Core.dll' -File -ErrorAction SilentlyContinue |
            Select-Object -First 1
    if ($found) { $oxideDir = $found.DirectoryName }
}
if (-not $oxideDir) {
    throw "Oxide is not installed in $FerriteRoot`: no Oxide.Core.dll found"
}

# The tag the submodule sits on, or its commit when it is between two tags.
$enginesVersion = (& git -C $engines describe --tags --always 2>$null)
if (-not $enginesVersion) { $enginesVersion = 'unknown' }

Write-Host "Ferrite bin: $ferriteBin"
Write-Host "Oxide:       $oxideDir"
Write-Host "Engines:     rust-ferrite-port $enginesVersion"
Write-Host "Version:     $Version"
Write-Host ".NET SDK:    $dotnet"
Write-Host ''

# The portable SDK is not where the system looks for .NET: DOTNET_ROOT points to it, only for
# this build. An installed SDK is left to find itself (on Linux its dotnet is often a link in
# /usr/bin, which is not its root).
$previousDotnetRoot = $env:DOTNET_ROOT
$portableSdk = Join-Path (Get-FerritePlatformToolsDir $toolsDir) 'dotnet-sdk'
if ($dotnet.StartsWith($portableSdk, [System.StringComparison]::OrdinalIgnoreCase)) {
    $env:DOTNET_ROOT = $portableSdk
}

# The first run of an SDK prints a welcome, installs an HTTPS development certificate and turns
# telemetry on: none of it is needed to build. Only for this build too.
$quietDotnet = [ordered]@{
    DOTNET_NOLOGO                      = '1'
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE  = '1'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_CLI_TELEMETRY_OPTOUT        = '1'
}
$previousQuiet = @{}
foreach ($name in $quietDotnet.Keys) {
    $previousQuiet[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, $quietDotnet[$name])
}

$project = Join-Path $root 'Oxide.Ext.FerritePort.csproj'
$dist = Join-Path $root 'dist'
& $dotnet build $project --configuration Release --nologo `
    "-p:FerriteBin=$ferriteBin" "-p:OxideDir=$oxideDir" "-p:EnginesVersion=$enginesVersion" `
    "-p:Version=$Version" "-p:OutDir=$dist$([System.IO.Path]::DirectorySeparatorChar)"
$buildExitCode = $LASTEXITCODE
$env:DOTNET_ROOT = $previousDotnetRoot
foreach ($name in $quietDotnet.Keys) {
    [Environment]::SetEnvironmentVariable($name, $previousQuiet[$name])
}
if ($buildExitCode -ne 0) {
    throw "dotnet build failed with exit code $buildExitCode"
}

$dll = Join-Path $dist 'Oxide.Ext.FerritePort.dll'
Write-Host ''
Write-Host "Built: $dll" -ForegroundColor Green
