param([string]$Version = '1.1.0')
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+([-.][a-zA-Z0-9.]+)?$') { throw 'Versión no válida' }
$projectRoot = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $projectRoot 'artifacts'
$publishRoot = Join-Path $artifactRoot "CodexBarra-$Version-win-x64"
New-Item -ItemType Directory -Force -Path $publishRoot | Out-Null
dotnet publish (Join-Path $projectRoot 'src/CodexBarra/CodexBarra.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:DebugType=None "-p:Version=$Version" -o $publishRoot
if ($LASTEXITCODE -ne 0) { throw 'Falló dotnet publish' }
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $publishRoot
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination $publishRoot
$exePath = Join-Path $publishRoot 'CodexBarra.exe'
$exeHash = (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash.ToLowerInvariant()
"$exeHash  CodexBarra.exe" | Set-Content -LiteralPath (Join-Path $publishRoot 'SHA256SUMS.txt') -Encoding ascii
$zipPath = Join-Path $artifactRoot "CodexBarra-$Version-win-x64.zip"
Compress-Archive -Path (Join-Path $publishRoot '*') -DestinationPath $zipPath -Force
$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$zipHash  $([IO.Path]::GetFileName($zipPath))" | Set-Content -LiteralPath "$zipPath.sha256" -Encoding ascii
Write-Host "ZIP: $zipPath"
