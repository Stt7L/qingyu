param([string]$Dotnet = "dotnet", [string]$Output = 'dist-qingyu')
$ErrorActionPreference='Stop'
$env:DOTNET_CLI_HOME=Join-Path $PSScriptRoot '.tools\dotnet-home'
$env:NUGET_PACKAGES=Join-Path $PSScriptRoot '.tools\nuget'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_NOLOGO='1'
$env:TEMP=Join-Path $PSScriptRoot '.tools\temp'
$env:TMP=$env:TEMP
$env:CLEARSPACE_TEST_ROOT=Join-Path $PSScriptRoot '.artifacts'
New-Item -ItemType Directory -Force $env:TEMP,$env:CLEARSPACE_TEST_ROOT | Out-Null
& $Dotnet --list-sdks
if($LASTEXITCODE -ne 0){throw 'dotnet SDK unavailable'}
& $Dotnet run --project (Join-Path $PSScriptRoot 'tests\ClearSpace.Tests') -c Release
if($LASTEXITCODE -ne 0){throw 'Isolated tests failed; no release published.'}
& $Dotnet run --project (Join-Path $PSScriptRoot 'tests\Qingyu.UiTests') -c Release
if($LASTEXITCODE -ne 0){throw 'UI component tests failed; no release published.'}
& $Dotnet publish (Join-Path $PSScriptRoot 'src\ClearSpace.App') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false -o (Join-Path $PSScriptRoot $Output)
if($LASTEXITCODE -ne 0){throw 'Publish failed'}
Get-Item (Join-Path (Join-Path $PSScriptRoot $Output) 'Qingyu.exe') | Select FullName,Length,LastWriteTime
