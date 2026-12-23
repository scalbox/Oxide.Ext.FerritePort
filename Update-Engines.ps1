<#
.SYNOPSIS
    Downloads the engines of rust-ferrite-port into external/rust-ferrite-port, or moves them to
    another published version.

.DESCRIPTION
    The engines (the plugin fixer, the extension patcher and the shims) come from
    rust-ferrite-port, a git submodule in external/rust-ferrite-port, pinned to one of its
    release tags. This script:

      - downloads the submodule when it is missing (a fresh clone without --recursive);
      - fetches the tags published on GitHub;
      - moves the submodule to the tag given with -Version, or to the latest one;
      - stages the change and writes work/commit-message.txt, ready for git commit -F (not
        before the first commit, whose message describes the whole first version).

    It never commits: check the build first (Build-Extension.ps1), then commit.

    Only published versions are used, never the tip of main: every version of the extension
    says which release of rust-ferrite-port it is built with.

    Needs pwsh 7 and git. On Windows, a missing git is reported with the winget command that
    installs it. On Linux, run Update-Engines.sh instead: it installs git and what pwsh needs
    through the distribution's package manager, gets pwsh on .NET 11, then runs this script with
    the same parameters.

.PARAMETER Version
    The tag to move to, for example v1.2.6.Default: the latest tag published.

.PARAMETER List
    Lists the published tags and the current one, and changes nothing.

.PARAMETER Help
    Shows this help and exits.

.EXAMPLE
    .\Update-Engines.ps1

    Downloads the engines if they are missing, then moves them to the latest version.

.EXAMPLE
    .\Update-Engines.ps1 -Version v1.2.6

    Moves the engines to rust-ferrite-port v1.2.6.

.EXAMPLE
    .\Update-Engines.ps1 -List

    Shows the current version and the published ones.
#>
#Requires -Version 7.0
[CmdletBinding()]
param(
    [string]$Version,
    [switch]$List,
    [switch]$Help
)

$ErrorActionPreference = 'Stop'

if ($Help) {
    Get-Help $PSCommandPath -Full
    exit 0
}

if (-not (Get-Command 'git' -CommandType Application -ErrorAction SilentlyContinue)) {
    if ($IsLinux) {
        throw 'git is not installed: run ./Update-Engines.sh, which installs it with the package manager'
    }
    throw 'git is not installed. Install it with: winget install --id Git.Git -e (then open a new terminal)'
}

$root = $PSScriptRoot
$relative = 'external/rust-ferrite-port'
$engines = [System.IO.Path]::Combine($root, 'external', 'rust-ferrite-port')

function Invoke-Git {
    <#
    .SYNOPSIS
        Runs git in a folder and stops the script when it fails.
    .PARAMETER Folder
        The folder git runs in, passed as git -C.
    .PARAMETER Arguments
        The git command and its arguments.
    .OUTPUTS
        System.Object[]: what git wrote, standard output and error together.
    #>
    param([string]$Folder, [string[]]$Arguments)

    $output = & git -C $Folder @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed: $output"
    }
    return $output
}

if (-not (Test-Path (Join-Path $engines '.git'))) {
    Write-Host 'Downloading the engines (rust-ferrite-port) ...' -ForegroundColor Cyan
    Invoke-Git $root @('submodule', 'update', '--init', '--', $relative) | Out-Null
}

# --force: a release published again has moved its tag, and git would refuse to update it here.
Invoke-Git $engines @('fetch', '--tags', '--force', '--quiet') | Out-Null

# Published versions, newest first: only tags of the form vMAJOR.MINOR.PATCH.
$tags = @(Invoke-Git $engines @('tag', '--list', 'v*') |
        Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } |
        Sort-Object { [version]($_.Substring(1)) } -Descending)
if ($tags.Count -eq 0) {
    throw 'rust-ferrite-port has no published version (no vMAJOR.MINOR.PATCH tag)'
}

$current = & git -C $engines describe --tags --exact-match 2>$null
if ($LASTEXITCODE -ne 0) {
    $current = 'commit ' + (Invoke-Git $engines @('rev-parse', '--short', 'HEAD'))
}

if ($List) {
    Write-Host "Current: $current"
    Write-Host "Published: $($tags -join ', ')"
    exit 0
}

$target = $Version
if (-not $target) { $target = $tags[0] }
if ($tags -notcontains $target) {
    throw "rust-ferrite-port has no version $target. Published: $($tags -join ', ')"
}

if ($current -eq $target) {
    Write-Host "The engines are already at rust-ferrite-port $target." -ForegroundColor Green
    exit 0
}

Invoke-Git $engines @('checkout', '--quiet', $target) | Out-Null
Invoke-Git $root @('add', '--', $relative) | Out-Null

Write-Host "Engines moved: $current -> $target" -ForegroundColor Green
Write-Host ''

$build = '.\Build-Extension.ps1'
if ($IsLinux) { $build = './Build-Extension.sh' }

# Before the first commit, work/commit-message.txt describes the whole first version: it stays.
& git -C $root rev-parse --quiet --verify HEAD *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Next: build with $build. No commit yet: work/commit-message.txt is left as it is."
    exit 0
}

$work = Join-Path $root 'work'
New-Item -ItemType Directory -Force $work | Out-Null
$message = Join-Path $work 'commit-message.txt'
Set-Content -Path $message -Value "Use rust-ferrite-port $target" -Encoding ascii

Write-Host 'Next:'
Write-Host "  1. build: $build"
Write-Host '  2. commit: git commit -F work/commit-message.txt'
