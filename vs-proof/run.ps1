# Starts Visual Studio, presses F5, edits the running app and shows what it reports (driver/Program.cs)
$ErrorActionPreference = 'Stop'
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -format json | ConvertFrom-Json | Select-Object -First 1
"Visual Studio: $($vs.displayName) $($vs.catalog.productDisplayVersion)"
dotnet new sln -n VsProof -o vs-proof --format slnx --force; dotnet sln vs-proof/VsProof.slnx add vs-proof/app/VsProof.csproj; dotnet restore vs-proof/VsProof.slnx
dotnet new sln -n Control -o vs-proof --format slnx --force; dotnet sln vs-proof/Control.slnx add vs-proof/control/Control.csproj; dotnet restore vs-proof/Control.slnx
dotnet build vs-proof/driver/driver.csproj -v q; if ($LASTEXITCODE) { exit 1 }
& vs-proof/driver/bin/Debug/net11.0-windows/driver.exe $vs.installationVersion.Split('.')[0]
exit $LASTEXITCODE
