$ErrorActionPreference = 'Stop'
$tripSource = Join-Path $PSScriptRoot '../Assets/Rail/Drive/Trip.cs'
$checks = Join-Path $PSScriptRoot 'DriveChecks.cs'
Add-Type -Path $tripSource, $checks
[RailSim.DriveChecks]::Run()
