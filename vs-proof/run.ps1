# Starts Visual Studio, presses F5, edits the running apps and shows what they report (driver/Program.cs)
$ErrorActionPreference = 'Stop'
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -format json | ConvertFrom-Json | Select-Object -First 1
"Visual Studio: $($vs.displayName) $($vs.catalog.productDisplayVersion)"
dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
dotnet build src/CommunityToolkit.Maui.Markup.SourceGenerators/CommunityToolkit.Maui.Markup.SourceGenerators.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
New-Item -ItemType Directory vs-proof/markup | Out-Null
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.dll | Select-Object -First 1).FullName vs-proof/markup
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup.SourceGenerators/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.SourceGenerators.dll | Select-Object -First 1).FullName vs-proof/markup
New-Item -ItemType Directory vs-proof/app-dll | Out-Null
Copy-Item vs-proof/app/*.cs vs-proof/app-dll
Copy-Item vs-proof/app-dll.csproj.txt vs-proof/app-dll/VsProofDll.csproj
foreach ($pair in @(@('Maui', 'maui/Maui.csproj'), @('Dll', 'app-dll/VsProofDll.csproj'), @('VsProof', 'app/VsProof.csproj'))) {
  dotnet new sln -n $pair[0] -o vs-proof --format slnx --force | Out-Null; dotnet sln "vs-proof/$($pair[0]).slnx" add "vs-proof/$($pair[1])" | Out-Null; dotnet restore "vs-proof/$($pair[0]).slnx" -v q; if ($LASTEXITCODE) { exit 1 }
}
dotnet build vs-proof/driver/driver.csproj -v q; if ($LASTEXITCODE) { exit 1 }
& vs-proof/driver/bin/Debug/net11.0-windows/driver.exe $vs.installationVersion.Split('.')[0]
$result = $LASTEXITCODE
New-Item -ItemType Directory vs-logs -Force | Out-Null
foreach ($folder in "$env:TEMP\servicehub\logs", "$env:TEMP\VSLogs") { if (Test-Path $folder) { Copy-Item $folder "vs-logs\$(Split-Path $folder -Leaf)" -Recurse -ErrorAction Continue } }
Get-ChildItem "$env:APPDATA\Microsoft\VisualStudio" -Recurse -Filter ActivityLog.xml -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName "vs-logs\$($_.Directory.Name)-ActivityLog.xml" }
exit $result
