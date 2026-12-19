param([string]$Version = '1.0.0')

$ErrorActionPreference = 'Stop'
if (-not $env:NUGET_PACKAGES -and (Test-Path 'H:\DevTools\nuget')) {
    $env:NUGET_PACKAGES = 'H:\DevTools\nuget'
}
$outDir = Join-Path $PSScriptRoot 'Release'
$old = Join-Path $outDir 'old'

foreach ($project in @('ExpansionStore.Api\ExpansionStore.Api.csproj', 'Templates\ExpansionStore.Templates.csproj')) {
    $name = [IO.Path]::GetFileNameWithoutExtension($project)
    $package = Join-Path $outDir "$name.$Version.nupkg"
    if (Test-Path $package) {
        New-Item -ItemType Directory -Force $old | Out-Null
        Move-Item $package (Join-Path $old ((Get-Date -Format 'yyyy-MM-dd_HHmmss') + "_$name.$Version.nupkg")) -Force
    }
    dotnet pack (Join-Path $PSScriptRoot $project) -c Release -p:PackageVersion=$Version -o $outDir -v q -nologo | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "pack failed: $name"
    }
    Write-Output ("{0}  SHA256 {1}" -f (Split-Path $package -Leaf), (Get-FileHash $package -Algorithm SHA256).Hash)
}
