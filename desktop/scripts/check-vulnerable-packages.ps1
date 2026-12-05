Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-OptionalItems($Object, [string]$Name) {
    if ($null -eq $Object) {
        return @()
    }

    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property -or $null -eq $property.Value) {
        return @()
    }

    return @($property.Value | Where-Object { $null -ne $_ })
}

$report = dotnet list LostieLauncher.slnx package --vulnerable --include-transitive --format json --output-version 1 | Out-String
if ($LASTEXITCODE -ne 0) {
    Write-Host $report
    Write-Error "dotnet list package failed (exit code $LASTEXITCODE)."
    exit 1
}
Write-Host $report

$json = $report | ConvertFrom-Json
$vulnerable = @(foreach ($project in Get-OptionalItems $json 'projects') {
    foreach ($framework in Get-OptionalItems $project 'frameworks') {
        $packages = @(Get-OptionalItems $framework 'topLevelPackages') + @(Get-OptionalItems $framework 'transitivePackages')
        foreach ($package in $packages) {
            if (@(Get-OptionalItems $package 'vulnerabilities').Count -gt 0) {
                '{0}@{1} ({2})' -f $package.id, $package.resolvedVersion, $framework.framework
            }
        }
    }
})

if ($vulnerable.Count -gt 0) {
    Write-Error "Vulnerable NuGet packages detected:`n$($vulnerable -join "`n")"
    exit 1
}

Write-Host 'No vulnerable NuGet packages detected.'
