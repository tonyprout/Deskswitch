$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet publish .\DeskSwitch.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\publish
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Host 'Built publish\DeskSwitch.exe'
