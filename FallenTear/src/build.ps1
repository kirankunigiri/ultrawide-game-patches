param([Parameter(Mandatory)][string]$GameDir)
$ErrorActionPreference='Stop'
$g=(Resolve-Path $GameDir).Path
if(!(Test-Path "$g\BepInEx\interop\Assembly-CSharp.dll")){throw 'Start the game once with BepInEx installed first.'}
$out=New-Item -Force -ItemType Directory "$PSScriptRoot/out"
$sdk=(dotnet --list-sdks | Select-Object -Last 1)
if($sdk -notmatch '^([^ ]+) \[(.*)\]'){throw 'Install the .NET 8 SDK.'}
$csc=Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$core="$g\BepInEx\core"
$m="$g\BepInEx\interop"
$refs=Get-ChildItem "$g\dotnet\*.dll" -Exclude *Native* | Where-Object Name -Match '^System\.|^netstandard|^mscorlib' | ForEach-Object {'/r:"'+$_.FullName+'"'}
$refs+='BepInEx.Core BepInEx.Unity.IL2CPP Il2CppInterop.Runtime 0Harmony'.Split(' ') | ForEach-Object {'/r:"'+$core+'\'+$_+'.dll"'}
$refs+='Assembly-CSharp Assembly-CSharp-firstpass Sirenix.Serialization Il2Cppmscorlib UnityEngine.CoreModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.UIModule UnityEngine.UI UnityEngine.InputLegacyModule UnityEngine.Physics2DModule Unity.InputSystem'.Split(' ') | ForEach-Object {'/r:"'+$m+'\'+$_+'.dll"'}
$refs | Set-Content "$out/refs.rsp" -Encoding utf8
dotnet $csc /nologo /nostdlib /t:library /optimize /deterministic "/out:$PSScriptRoot/../dist/BepInEx/plugins/Raoah.dll" "@$out/refs.rsp" "$PSScriptRoot/Raoah.cs" "$PSScriptRoot/Travel.cs" "$PSScriptRoot/Sprint.cs" "$PSScriptRoot/LiveMap.cs"
if($LASTEXITCODE){throw 'Compilation failed.'}
