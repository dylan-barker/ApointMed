$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$report = Join-Path $root 'artifacts/vulnerable-packages.json'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $report) | Out-Null

dotnet list (Join-Path $root 'AppointMed.sln') package --vulnerable --include-transitive --format json |
    Set-Content -Encoding utf8 $report
if ($LASTEXITCODE -ne 0) {
    throw "dotnet list package failed with exit code $LASTEXITCODE"
}

function Test-VulnerableNode($node) {
    if ($null -eq $node) {
        return $false
    }
    if ($node -is [string]) {
        return $false
    }
    if ($node -is [System.Collections.IEnumerable]) {
        foreach ($item in $node) {
            if (Test-VulnerableNode $item) {
                return $true
            }
        }
        return $false
    }
    if ($node -is [System.Management.Automation.PSCustomObject]) {
        foreach ($property in $node.PSObject.Properties) {
            if ($property.Name -eq 'vulnerabilities' -and @($property.Value).Count -gt 0) {
                return $true
            }
            if (Test-VulnerableNode $property.Value) {
                return $true
            }
        }
    }
    return $false
}

$data = Get-Content -Raw $report | ConvertFrom-Json
if (Test-VulnerableNode $data) {
    Write-Error "Vulnerable NuGet packages found. Review $report."
    Get-Content $report | Write-Error
    exit 1
}

Write-Output 'No known vulnerable NuGet packages found.'
