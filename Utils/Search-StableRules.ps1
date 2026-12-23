<#
.SYNOPSIS
Runs the probe over and over with random seeds and randomly tweaked rules, looking for rules under
which a population establishes itself and keeps going without falling back to re-founding.

.DESCRIPTION
Each run has a fresh random seed and, except every BaselineEvery'th run, which keeps the rules as
they are for comparison, a few rules picked at random, each multiplied by a random factor of e to
a normal sample times Spread. The probe's report goes to the terminal as it runs. When a run ends,
the probe appends one line of JSON to OutFile with the seed, the rules it changed, the outcome, and
the living population by generation every SnapshotEvery seconds. Any run can be repeated exactly
from its seed and rules, with the probe's --seed and --set.

The probe is rebuilt and its starting values read afresh before every run, so changes to them are
picked up without restarting this; each result records every rule's value as its run had it.
Changes to this script itself still need a restart.

A run ends early, as "refounded", the moment founding starts again after the population was first
established: that is, once it falls below RefoundingPopulation. Otherwise it runs for Seconds of
simulated time and ends as "survived", or "never-established" if founding never finished.

Runs until stopped with Ctrl+C. A run interrupted that way writes nothing.
#>
[CmdletBinding()]
param(
    # Where each finished run's result is appended, one line of JSON per run.
    [string] $OutFile = (Join-Path $PSScriptRoot 'stability-sweep.local.jsonl'),

    # How long each run lasts, in simulated seconds.
    [int] $Seconds = 1800,

    # How often the result records the living population by generation, in simulated seconds.
    [int] $SnapshotEvery = 30,

    # How often the probe prints its full report to the terminal, in simulated seconds.
    [int] $ReportEvery = 300,

    # How many rules each tweaked run changes, picked at random between these.
    [int] $MinTweaks = 1,
    [int] $MaxTweaks = 4,

    # How far a tweak moves a rule: the standard deviation of the log of the factor it's
    # multiplied by, so 0.2 is mostly within about 20% either way.
    [double] $Spread = 0.2,

    # Every this many runs, one with the rules unchanged; 0 for none.
    [int] $BaselineEvery = 10,

    # Rules never tweaked: units, the thresholds that decide what counts as surviving, things that
    # only change how it looks, and how often brains step, which mostly changes how long runs take.
    [string[]] $Exclude = @(
        'EnergyPerArea', 'GridSquareSize', 'PlantHue', 'PlantCap',
        'StartingPopulation', 'RenourishingPopulation', 'RefoundingPopulation', 'FoundingFades',
        'FullFoundingPopulation', 'NoFoundingPopulation', 'FullDroppingPopulation', 'NoDroppingPopulation', 'FounderBatch',
        'BrainStepsPerSecond'
    )
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot '..\Sab39.Sabpoles.Probe'

function Invoke-Probe { dotnet run --project $project -c Release --no-build -- @args }

# Builds the probe and reads the rules' starting values, before every run, so that a change to the
# code or its starting values is picked up without restarting this. Release, so it never touches
# the Debug output a run in Visual Studio uses. A failed build, such as one caught halfway through
# an edit, is tried again a minute later rather than ending the sweep.
function Get-StartingRules
{
    while ($true)
    {
        $built = dotnet build $project -c Release --nologo -v quiet 2>&1
        if ($LASTEXITCODE -eq 0) { return Invoke-Probe --list-rules | ConvertFrom-Json -AsHashtable }

        $built | Select-String -Pattern 'error' | Select-Object -First 5 | ForEach-Object { Write-Warning $_ }
        Write-Warning 'The probe failed to build; trying again in a minute.'
        Start-Sleep -Seconds 60
    }
}

function Get-Gaussian
{
    $u1 = 1 - [Random]::Shared.NextDouble()
    $u2 = [Random]::Shared.NextDouble()
    [Math]::Sqrt(-2 * [Math]::Log($u1)) * [Math]::Cos(2 * [Math]::PI * $u2)
}

Write-Host "Results to $OutFile" -ForegroundColor Cyan

$invariant = [cultureinfo]::InvariantCulture
$run = 0
$survived = 0
$failures = 0
$baseline = $null

while ($true)
{
    $run++

    $previous = $baseline
    $baseline = Get-StartingRules
    $candidates = @($baseline.Keys | Where-Object { $_ -notin $Exclude } | Sort-Object)

    if ($null -ne $previous)
    {
        $changed = @($baseline.Keys | Where-Object { $previous[$_] -ne $baseline[$_] } | Sort-Object | ForEach-Object { '{0} {1:G4} -> {2:G4}' -f $_, $previous[$_], $baseline[$_] })
        if ($changed.Count -gt 0) { Write-Host "Starting values changed: $($changed -join ', ')" -ForegroundColor Magenta }
    }

    $seed = Get-Random -Minimum 0 -Maximum ([int]::MaxValue)

    $tweaks = [ordered]@{}
    if ($BaselineEvery -le 0 -or $run % $BaselineEvery -ne 0)
    {
        $count = Get-Random -Minimum $MinTweaks -Maximum ($MaxTweaks + 1)
        foreach ($name in @($candidates | Get-Random -Count $count))
        {
            $value = $baseline[$name] * [Math]::Exp((Get-Gaussian) * $Spread)

            # Fractions and chances past 1 stop meaning anything, and a sabpole never quite reaches
            # its adult size, so an adulthood fraction of 1 would mean nothing ever grows up.
            if ($name -match '(Fraction|Chance)$|^LearnedInheritance$') { $value = [Math]::Min($value, 0.99) }

            $tweaks[$name] = $value
        }
    }

    $described = 'rules unchanged'
    if ($tweaks.Count -gt 0)
    {
        $described = @($tweaks.GetEnumerator() | ForEach-Object { '{0} {1:G4} -> {2:G4}' -f $_.Key, $baseline[$_.Key], $_.Value }) -join ', '
    }
    Write-Host ''
    Write-Host "=== run ${run}: seed $seed, $described" -ForegroundColor Cyan

    $setArgs = @($tweaks.GetEnumerator() | ForEach-Object { '--set'; "$($_.Key)=$($_.Value.ToString('R', $invariant))" })

    Invoke-Probe --seed $seed --seconds $Seconds --every $ReportEvery --snapshot $SnapshotEvery --stop-on-refounding --result $OutFile @setArgs

    if ($LASTEXITCODE -ne 0)
    {
        $failures++
        Write-Warning "Run $run failed: the probe exited with $LASTEXITCODE."
        if ($failures -ge 3) { throw 'Three runs in a row failed; stopping.' }
        continue
    }

    $failures = 0
    $result = Get-Content $OutFile -Tail 1 | ConvertFrom-Json
    if ($result.outcome -eq 'survived') { $survived++ }

    $colour = $result.outcome -eq 'survived' ? 'Green' : 'Yellow'
    Write-Host ("=== run ${run}: {0} at t {1:F0} s; established at {2}, max generation {3}, population peak {4}, lowest once established {5}. Survived {6} of {7} so far." -f `
        $result.outcome, $result.simulatedSeconds, ($result.establishedAt ?? 'never'), $result.maxGeneration,
        $result.peakPopulation, ($result.lowestEstablished ?? '-'), $survived, $run) -ForegroundColor $colour
}
