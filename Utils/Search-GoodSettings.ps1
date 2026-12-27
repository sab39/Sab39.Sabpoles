<#
.SYNOPSIS
Searches for settings that make good worlds, unattended, for as long as you give it.

.DESCRIPTION
Tries lots of settings, starting from random changes and going on to variations on whatever did best. Settings have to get
through longer and longer stages, in more and more worlds. What counts as good, and what it's allowed to change, are in
search.json, beside this.

Each batch has a folder of its own under Worlds\Searches, with a report in it, report.md, that's written whenever settings get
through a stage and when the batch stops. The folder has its own copy of the probe, so a batch isn't affected by changes to the
code, and doesn't get in the way of building it.

It stops after Hours, or on Ctrl+C, or when there's a file called stop in the batch's folder. However it stops, running it again
with the same Name carries on from there. If it's cut off without being able to save, that's from the last time each world was saved.

.EXAMPLE
Search-GoodSettings.ps1 first -Hours 8

.EXAMPLE
Search-GoodSettings.ps1 second -From first -Hours 8

Starts a new batch from the best of an earlier one, as far as search.json still allows what they changed.
#>
[CmdletBinding()]
param(
    # What to call the batch. One that's already there is carried on with.
    [Parameter(Mandatory)]
    [ValidatePattern('^[\w\- ]+$')]
    [string] $Name,

    # How long to run for, in real hours. Until it's stopped, if this is 0.
    [double] $Hours = 0,

    # Earlier batches to start a new one from the best of.
    [string[]] $From = @(),

    # How many worlds to run at once. Three quarters of the processors, if this is 0.
    [int] $Jobs = 0,

    # What to look for and what can be changed, for a new batch.
    [string] $Settings = (Join-Path $PSScriptRoot 'search.json')
)

$ErrorActionPreference = 'Stop'

$searches = Join-Path $PSScriptRoot '..\Worlds\Searches'
$folder = Join-Path $searches $Name
$probe = Join-Path $folder 'probe'
$isNew = -not (Test-Path (Join-Path $folder 'batch.json'))

if (-not $isNew -and $From.Count -gt 0) { throw "There's already a batch called $Name, so it can't start from another." }

if ($isNew)
{
    dotnet build (Join-Path $PSScriptRoot '..\Sab39.Sabpoles.Probe') -c Release --nologo -v quiet -o $probe
    if ($LASTEXITCODE -ne 0) { throw 'The probe failed to build.' }
}

$folder = (Resolve-Path $folder).Path
$invariant = [cultureinfo]::InvariantCulture

$arguments = @('search', $folder, '--settings', $Settings)
foreach ($earlier in $From) { $arguments += '--from', (Resolve-Path (Join-Path $searches $earlier)).Path }
if ($Hours -gt 0) { $arguments += '--hours', $Hours.ToString($invariant) }
if ($Jobs -gt 0) { $arguments += '--jobs', $Jobs }

# Or the machine throttles it once the display goes off.
Invoke-KeepAwake.ps1 { & (Join-Path $probe 'Sab39.Sabpoles.Probe.exe') @arguments }
