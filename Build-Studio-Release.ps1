param(
    [string]$Version = '1.0.0',
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = $PSScriptRoot
if (-not $env:NUGET_PACKAGES -and (Test-Path 'H:\DevTools\nuget')) {
    $env:NUGET_PACKAGES = 'H:\DevTools\nuget'
}
$outDir = Join-Path $root 'Release'
$stageRoot = Join-Path $outDir 'staging'

function Invoke-Build([string]$project) {
    Write-Output "build $project"
    dotnet build $project -c Release -v q -nologo | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "build failed: $project"
    }
}

function New-Folder([string]$path) {
    if (-not (Test-Path $path)) {
        New-Item -ItemType Directory -Path $path | Out-Null
    }
    return $path
}

function New-Zip([string]$stage, [string]$zipName) {
    $zip = Join-Path $outDir $zipName
    if (Test-Path $zip) {
        $old = Join-Path $outDir 'old'
        New-Folder $old | Out-Null
        Move-Item $zip (Join-Path $old ((Get-Date -Format 'yyyy-MM-dd_HHmmss') + '_' + $zipName)) -Force
    }
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $start = (Get-Item $stage).FullName.TrimEnd('\').Length + 1
        foreach ($file in Get-ChildItem $stage -Recurse -File) {
            $name = $file.FullName.Substring($start).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $name, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally {
        $archive.Dispose()
    }
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash
    $size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Output ("{0}  {1} MB  SHA256 {2}" -f $zipName, $size, $hash)
}

if (Test-Path $stageRoot) {
    $oldStage = Join-Path $outDir ('old\staging_' + (Get-Date -Format 'yyyy-MM-dd_HHmmss'))
    foreach ($file in Get-ChildItem $stageRoot -Recurse -File) {
        $target = Join-Path $oldStage $file.FullName.Substring($stageRoot.Length + 1)
        New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
        Move-Item $file.FullName $target
    }
}
New-Folder $stageRoot | Out-Null

$stage = New-Folder (Join-Path $stageRoot 'Studio')
if (-not $SkipBuild) {
    Invoke-Build (Join-Path $root 'CardArt\ExpansionStore.CardArt.csproj')
    Write-Output 'publish Expansion Store Studio'
    dotnet publish (Join-Path $root 'Studio\ExpansionStore.Studio.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:Version=$Version -p:DebugType=none -o (Join-Path $outDir 'Studio') -v q -nologo | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw 'publish failed: Expansion Store Studio'
    }
}
Copy-Item (Join-Path $outDir 'Studio\ExpansionStore.Studio.exe') $stage
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $stage
$cardArt = New-Folder (Join-Path $stage 'BepInEx\plugins\ExpansionStoreCardArt')
Copy-Item (Join-Path $root 'CardArt\bin\Release\ExpansionStore.CardArt.dll') $cardArt
New-Zip $stage "ExpansionStore-Studio-$Version.zip"
