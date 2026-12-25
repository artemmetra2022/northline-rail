$ErrorActionPreference = 'Stop'
# Compile the production, engine-independent logic and its fixtures together.
$drive = Join-Path $PSScriptRoot '../Assets/Rail/Drive'
$sourceFiles = @(Get-ChildItem -LiteralPath $drive -Filter '*.cs' | Where-Object Name -ne 'RailRoute.cs' | ForEach-Object FullName)
$testFiles = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName)
Add-Type -Path ($sourceFiles + $testFiles)
[RailSim.DriveChecks]::Run()
