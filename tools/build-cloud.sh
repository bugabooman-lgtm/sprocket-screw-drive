#!/bin/bash
# Cloud build (no game files): compiles small reference stubs that mirror the game's interop assemblies
# (names and member signatures copied from the references inside SprocketLAN 6.19.2's DLL), then the plugin against them.
set -e
HERE="$(cd "$(dirname "$0")/.." && pwd)"
STUBSRC="${STUBSRC:-$HERE/tools/stubs}"
REF="${REF:?set REF to the ref/net6.0 folder of the Microsoft.NETCore.App.Ref 6.0 NuGet package}"
CSC="$(ls /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll | sort -V | tail -1)"
OUT="$HERE/obj/stubs"; mkdir -p "$OUT" "$HERE/bin"
BCL=""; for f in "$REF"/*.dll; do BCL="$BCL -r:$f"; done
build() { local name="$1"; shift; local refs=""; for d in "$@"; do refs="$refs -r:$OUT/$d.dll"; done
  dotnet "$CSC" -nologo -noconfig -nostdlib+ -target:library -nowarn:CS0626,CS0660,CS0661,CS8981 -out:"$OUT/$name.dll" $BCL $refs "$STUBSRC/$name.cs"; }
build Il2CppInterop.Runtime
build Il2Cppmscorlib Il2CppInterop.Runtime
build UnityEngine.CoreModule Il2CppInterop.Runtime Il2Cppmscorlib
B="Il2CppInterop.Runtime Il2Cppmscorlib UnityEngine.CoreModule"
build UnityEngine.PhysicsModule $B
build UnityEngine.UIModule $B
build UnityEngine.UI $B
build Unity.TextMeshPro $B UnityEngine.UI
build Unity.InputSystem $B
build UnityEngine.ScreenCaptureModule $B
build Sprocket.Application $B
build Sprocket.VehicleControl $B
build Sprocket.VehicleFramework $B UnityEngine.PhysicsModule
build Sprocket.VehicleCrew $B Sprocket.VehicleFramework
build Sprocket.CrewTasks $B Sprocket.VehicleFramework Sprocket.VehicleControl
build Sprocket.ContinuousTracks $B
build Sprocket.Vehicles.ContinuousTracks $B Sprocket.ContinuousTracks Sprocket.VehicleFramework UnityEngine.PhysicsModule
build BepInEx.Core
build BepInEx.Unity.IL2CPP BepInEx.Core
build 0Harmony
REFS=""; for f in "$OUT"/*.dll; do REFS="$REFS -r:$f"; done
dotnet "$CSC" -nologo -noconfig -nostdlib+ -target:library -langversion:10 -nullable:disable -optimize+ -deterministic \
  -nowarn:CS0618,CS1701,CS1702,CS0436,CS8981 -out:"$HERE/bin/ScrewDrive.dll" $BCL $REFS $(find "$HERE/src" -name '*.cs')
echo BUILD OK
