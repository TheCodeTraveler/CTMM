# Starts Visual Studio, presses F5, edits the running apps and shows what they report (driver/Program.cs)
$ErrorActionPreference = 'Stop'
$framework = 'net11.0-windows10.0.19041.0'
$env:ProofFramework = $framework
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -format json | ConvertFrom-Json | Select-Object -First 1
"Visual Studio: $($vs.displayName) $($vs.catalog.productDisplayVersion)"

New-Item -ItemType Directory vs-run | Out-Null
'<Project />' | Out-File vs-run/Directory.Build.props
'<Project />' | Out-File vs-run/Directory.Build.targets
dotnet new maui -n Template -o vs-run/template; if ($LASTEXITCODE) { exit 1 }
$project = Get-Content vs-run/template/Template.csproj -Raw
$project = [regex]::Replace($project, '<TargetFrameworks.*?</TargetFrameworks>', '')
$project = $project.Replace('<OutputType>', "<TargetFrameworks>$framework</TargetFrameworks><OutputType>")
if ($project -notmatch 'WindowsPackageType') { $project = $project.Replace('<OutputType>', '<WindowsPackageType>None</WindowsPackageType><OutputType>') }
$project | Out-File vs-run/template/Template.csproj
Copy-Item vs-proof/Loop.cs.txt vs-run/template/Loop.cs
# Mixed line endings make Visual Studio open a dialog that blocks the driver
[IO.File]::WriteAllText("$PWD/vs-run/template/Bare.cs", "static class Bare`r`n{`r`n`tpublic static string GetText() => `"[template version 1]`";`r`n}`r`n")

dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
dotnet build src/CommunityToolkit.Maui.Markup.SourceGenerators/CommunityToolkit.Maui.Markup.SourceGenerators.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
dotnet build src/CommunityToolkit.Maui.Markup.Analyzers/CommunityToolkit.Maui.Markup.Analyzers.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
New-Item -ItemType Directory vs-run/markup | Out-Null
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.dll | Select-Object -First 1).FullName vs-run/markup
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup.SourceGenerators/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.SourceGenerators.dll | Select-Object -First 1).FullName vs-run/markup
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup.Analyzers/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.Analyzers.dll | Select-Object -First 1).FullName vs-run/markup

Copy-Item proof-final/app vs-run/app -Recurse
Copy-Item proof-final/app vs-run/app-dll -Recurse
$project = Get-Content vs-run/app-dll/HotReloadProof.csproj -Raw
$project = [regex]::Replace($project, '<ProjectReference Include="[^"]*CommunityToolkit.Maui.Markup.csproj" />', '<Reference Include="../markup/CommunityToolkit.Maui.Markup.dll" />')
$project = [regex]::Replace($project, '<ProjectReference Include="[^"]*SourceGenerators.csproj"[^>]*/>', '<Analyzer Include="../markup/CommunityToolkit.Maui.Markup.SourceGenerators.dll" />')
$project = [regex]::Replace($project, '<ProjectReference Include="[^"]*Analyzers.csproj"[^>]*/>', '<Analyzer Include="../markup/CommunityToolkit.Maui.Markup.Analyzers.dll" />')
if ($project -match 'ProjectReference') { 'project references are left'; exit 1 }
$project | Out-File vs-run/app-dll/HotReloadProof.csproj

foreach ($pair in @(@('Template', 'template/Template.csproj'), @('Projects', 'app/HotReloadProof.csproj'), @('Dlls', 'app-dll/HotReloadProof.csproj'))) {
  dotnet new sln -n $pair[0] -o vs-run --format slnx --force | Out-Null; dotnet sln "vs-run/$($pair[0]).slnx" add "vs-run/$($pair[1])" | Out-Null
  dotnet restore "vs-run/$($pair[0]).slnx" -v q; if ($LASTEXITCODE) { "restore failed: $($pair[0])" }
}
if ($env:VS_PROOF_ONLY -eq 'prepare') { exit 0 }
dotnet build vs-proof/driver/driver.csproj -v q; if ($LASTEXITCODE) { exit 1 }
& vs-proof/driver/bin/Debug/net11.0-windows/driver.exe $vs.installationVersion.Split('.')[0]
$result = $LASTEXITCODE
New-Item -ItemType Directory vs-logs -Force | Out-Null
foreach ($folder in "$env:TEMP\servicehub\logs", "$env:TEMP\VSLogs") { if (Test-Path $folder) { Copy-Item $folder "vs-logs\$(Split-Path $folder -Leaf)" -Recurse -ErrorAction Continue } }
exit $result
