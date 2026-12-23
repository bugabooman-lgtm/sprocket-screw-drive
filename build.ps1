# Builds ScrewDrive.dll on Windows against your own Sprocket install (the game's .NET 6 runtime, BepInEx core and
# the interop assemblies BepInEx generated). Needs the .NET SDK (any version 6 or newer) for its C# compiler.
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Sprocket "C:\Program Files (x86)\Steam\steamapps\common\Sprocket"
param(
  [string]$Sprocket = "C:\Program Files (x86)\Steam\steamapps\common\Sprocket",
  [switch]$Install
)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Get-ChildItem "$env:ProgramFiles\dotnet\sdk\*\Roslyn\bincore\csc.dll" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
if (-not $csc) { throw "csc.dll not found: install the .NET SDK (winget install Microsoft.DotNet.SDK.8)" }
if (-not (Test-Path "$Sprocket\BepInEx\interop")) { throw "No BepInEx\interop in $Sprocket : install BepInEx and start the game once" }
$skip = 'coreclr.dll','clrjit.dll','clretwrc.dll','dbgshim.dll','hostpolicy.dll','hostfxr.dll','mscorrc.dll','msquic.dll','mscordbi.dll'
$refs = @()
Get-ChildItem "$Sprocket\dotnet\*.dll" | Where-Object { $skip -notcontains $_.Name -and $_.Name -notlike 'mscordaccore*' -and $_.Name -notlike '*.Native*' } | ForEach-Object { $refs += "-r:$($_.FullName)" }
'BepInEx.Core','BepInEx.Unity.IL2CPP','BepInEx.Unity.Common','0Harmony','Il2CppInterop.Runtime','Il2CppInterop.Common' | ForEach-Object { $refs += "-r:$Sprocket\BepInEx\core\$_.dll" }
Get-ChildItem "$Sprocket\BepInEx\interop\*.dll" | ForEach-Object { $refs += "-r:$($_.FullName)" }
New-Item -ItemType Directory -Force "$here\bin" | Out-Null
$defs = @()
if (-not (Test-Path "$Sprocket\BepInEx\interop\UnityEngine.ScreenCaptureModule.dll")) { $defs += "-define:NO_SCREENSHOT"; Write-Host "No screen capture module in this game build: notes will have no screenshot" }
$src = Get-ChildItem "$here\src\*.cs" | ForEach-Object { $_.FullName }
& dotnet $csc.FullName -nologo -noconfig -nostdlib+ -target:library -langversion:10 -nullable:disable -optimize+ -deterministic `
  -nowarn:CS0618,CS1701,CS1702,CS0436,CS8981 "-out:$here\bin\ScrewDrive.dll" @defs @refs @src
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "BUILD OK: $here\bin\ScrewDrive.dll"
if ($Install) {
  New-Item -ItemType Directory -Force "$Sprocket\BepInEx\plugins\ScrewDrive" | Out-Null
  Copy-Item "$here\bin\ScrewDrive.dll" "$Sprocket\BepInEx\plugins\ScrewDrive\" -Force
  Write-Host "Installed to $Sprocket\BepInEx\plugins\ScrewDrive"
}
