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
"static class Bare`n{`n`tpublic static string GetText() => `"[template version 1]`";`n}`n" | Out-File vs-run/template/Bare.cs

dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
dotnet build src/CommunityToolkit.Maui.Markup.SourceGenerators/CommunityToolkit.Maui.Markup.SourceGenerators.csproj -c Debug -v q; if ($LASTEXITCODE) { exit 1 }
New-Item -ItemType Directory vs-run/markup | Out-Null
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.dll | Select-Object -First 1).FullName vs-run/markup
Copy-Item (Get-ChildItem src/CommunityToolkit.Maui.Markup.SourceGenerators/bin/Debug -Recurse -Filter CommunityToolkit.Maui.Markup.SourceGenerators.dll | Select-Object -First 1).FullName vs-run/markup

# The switch that .NET MAUI 11 turns on in every Debug build
$off = '<PropertyGroup><EnableMauiIncrementalHotReload>false</EnableMauiIncrementalHotReload></PropertyGroup></Project>'
Copy-Item vs-run/template vs-run/template-off -Recurse
$project = (Get-Content vs-run/template-off/Template.csproj -Raw).Replace('</Project>', $off); $project | Out-File vs-run/template-off/Template.csproj
Copy-Item proof-gen/app vs-run/app-off -Recurse
$project = (Get-Content vs-run/app-off/HotReloadProof.csproj -Raw).Replace('</Project>', $off); $project | Out-File vs-run/app-off/HotReloadProof.csproj

# Markup, its generator and .NET MAUI as DLLs, without .NET MAUI's build files and generators
dotnet build vs-proof/app/VsProof.csproj -c Debug -v q -o vs-run/maui-dlls; if ($LASTEXITCODE) { exit 1 }
Remove-Item vs-run/maui-dlls/VsProof*, vs-run/maui-dlls/CommunityToolkit* -Recurse
$start = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>WinExe</OutputType><TargetFramework>net11.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><AssemblyName>VsProof</AssemblyName><RootNamespace>VsProof</RootNamespace>'
$markup = '<Reference Include="../markup/CommunityToolkit.Maui.Markup.dll" /><Analyzer Include="../markup/CommunityToolkit.Maui.Markup.SourceGenerators.dll" />'
New-Item -ItemType Directory vs-run/dlls-only, vs-run/no-maui-generators | Out-Null
Copy-Item vs-proof/app/*.cs vs-run/dlls-only; Copy-Item vs-proof/app/*.cs vs-run/no-maui-generators
"$start</PropertyGroup><ItemGroup><Using Include=`"Microsoft.Maui.Controls`" /><Reference Include=`"../maui-dlls/Microsoft.*.dll`" />$markup</ItemGroup></Project>" | Out-File vs-run/dlls-only/App.csproj
"$start<UseMaui>true</UseMaui></PropertyGroup><ItemGroup><PackageReference Include=`"Microsoft.Maui.Controls`" Version=`"11.0.20`" />$markup</ItemGroup><Target Name=`"RemoveMauiGenerators`" AfterTargets=`"ResolvePackageAssets;ResolveTargetingPackAssets`" BeforeTargets=`"CoreCompile;CompileDesignTime;GenerateMSBuildEditorConfigFile`"><ItemGroup><Analyzer Remove=`"@(Analyzer)`" Condition=`"`$([System.String]::Copy('%(Filename)').StartsWith('Microsoft.Maui'))`" /></ItemGroup></Target></Project>" | Out-File vs-run/no-maui-generators/App.csproj

foreach ($pair in @(@('DllsOnly', 'dlls-only/App.csproj'), @('NoMauiGenerators', 'no-maui-generators/App.csproj'), @('TemplateOff', 'template-off/Template.csproj'), @('AppOff', 'app-off/HotReloadProof.csproj'), @('Template', 'template/Template.csproj'))) {
  dotnet new sln -n $pair[0] -o vs-run --format slnx --force | Out-Null; dotnet sln "vs-run/$($pair[0]).slnx" add "vs-run/$($pair[1])" | Out-Null
  dotnet restore "vs-run/$($pair[0]).slnx" -v q; if ($LASTEXITCODE) { "restore failed: $($pair[0])" }
}
dotnet build vs-proof/driver/driver.csproj -v q; if ($LASTEXITCODE) { exit 1 }
& vs-proof/driver/bin/Debug/net11.0-windows/driver.exe $vs.installationVersion.Split('.')[0]
$result = $LASTEXITCODE
New-Item -ItemType Directory vs-logs -Force | Out-Null
foreach ($folder in "$env:TEMP\servicehub\logs", "$env:TEMP\VSLogs") { if (Test-Path $folder) { Copy-Item $folder "vs-logs\$(Split-Path $folder -Leaf)" -Recurse -ErrorAction Continue } }
exit $result
