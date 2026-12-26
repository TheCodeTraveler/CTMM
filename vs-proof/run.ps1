# Starts Visual Studio, presses F5, edits two constructors and a Build() method, applies Hot Reload and shows what the running app reports
$ErrorActionPreference = 'Stop'
$log = Join-Path $PWD 'vs-proof.log'; $env:VS_PROOF_LOG = $log; Remove-Item $log -ErrorAction Ignore
$app = Join-Path $PWD 'vs-proof\app'
function Shot($name) { try { Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $p = New-Object System.Drawing.Bitmap $b.Width, $b.Height; [System.Drawing.Graphics]::FromImage($p).CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size); $p.Save((Join-Path $PWD "$name.png")) } catch { "no picture: $_" } }
# Visual Studio rejects calls while it is busy
function Retry($what, $action) { for ($i = 0; $i -lt 60; $i++) { try { return & $action } catch { $e = $_; Start-Sleep -Milliseconds 1000 } } Shot "failed-$what"; throw "$what : $e" }
function WaitFor($text, $seconds) { for ($i = 0; $i -lt $seconds * 2; $i++) { if ((Test-Path $log) -and (Select-String -Path $log -SimpleMatch $text -Quiet)) { "OK: $text"; return } Start-Sleep -Milliseconds 500 } "NOT SEEN within $seconds s: $text"; Shot "missing-$($text -replace '\W','_')" }
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -format json | ConvertFrom-Json | Select-Object -First 1
"Visual Studio: $($vs.displayName) $($vs.catalog.productDisplayVersion)"
dotnet new sln -n VsProof -o vs-proof --format slnx --force; dotnet sln vs-proof/VsProof.slnx add vs-proof/app/VsProof.csproj; dotnet restore vs-proof/VsProof.slnx
$major = $vs.installationVersion.Split('.')[0]
$dte = New-Object -ComObject "VisualStudio.DTE.$major.0"
Retry 'show' { $dte.MainWindow.Visible = $true; $dte.UserControl = $true }
Retry 'open' { $dte.Solution.Open((Resolve-Path 'vs-proof\VsProof.slnx').Path) }
Start-Sleep 20
Retry 'startup' { $dte.Solution.SolutionBuild.StartupProjects = 'app\VsProof.csproj' } 
Retry 'build' { $dte.Solution.SolutionBuild.Build($true) }
"build failures: $(Retry 'buildinfo' { $dte.Solution.SolutionBuild.LastBuildInfo })"
Retry 'f5' { $dte.Debugger.Go($false) }
WaitFor '[version 1 news]' 120
Start-Sleep 10
# PowerShell doesn't always see the document of the window that OpenFile returns, so look for it in every place
function GetDocument($path) {
  $window = $dte.ItemOperations.OpenFile($path)
  if ($window.Document) { return $window.Document }
  foreach ($d in $dte.Documents) { if ($d.FullName -eq $path) { return $d } }
  if ($dte.ActiveDocument.FullName -eq $path) { return $dte.ActiveDocument }
  $dte.ExecuteCommand('File.OpenFile', "`"$path`"")
  if ($dte.ActiveDocument.FullName -eq $path) { return $dte.ActiveDocument }
  throw "no document: active is '$($dte.ActiveDocument.FullName)', open: $(($dte.Documents | ForEach-Object { $_.Name }) -join ', ')"
}
function Edit($file, $old, $new, $save) {
  $path = Join-Path $app $file
  Retry "edit-$file" {
    $document = GetDocument $path; $document.Activate()
    $text = [System.IO.File]::ReadAllText($path)
    if (-not $text.Contains($old)) { throw "'$old' is not in $file" }
    $selection = $document.Selection
    $selection.StartOfDocument($false)
    if (-not $selection.FindText($old, 0)) { $selection.StartOfDocument($false); if ($selection.FindText($new, 0)) { return }; throw "'$old' not found in the editor" }
    $selection.Text = $new
    if ($save) { $document.Save() | Out-Null }
  }
  "edited $file, saved on disk: $([System.IO.File]::ReadAllText($path).Contains($new))"
  Retry 'apply' { $dte.ExecuteCommand('Debug.ApplyCodeChanges') }
}
Edit 'SearchPage.cs' 'version 1' 'version 2' $false
WaitFor '[version 2 news] readonlyFieldIsContent=True' 60
Edit 'BuildPage.cs' 'build version 1' 'build version 2' $true
WaitFor '[build version 2]' 60
Retry 'save' { $dte.Documents.SaveAll() }
Edit 'SearchPage.cs' 'version 2' 'version 3' $true
WaitFor '[version 3 news] readonlyFieldIsContent=True' 60
Shot 'end'
Get-Content $log
Retry 'output' { foreach ($pane in $dte.ToolWindows.OutputWindow.OutputWindowPanes) { "--- $($pane.Name)"; $d = $pane.TextDocument; $d.StartPoint.CreateEditPoint().GetText($d.EndPoint) } } | Out-File vs-output.txt
Select-String -Path vs-output.txt -Pattern 'Hot Reload|ENC\d|error' | Select-Object -First 40 | ForEach-Object { $_.Line }
