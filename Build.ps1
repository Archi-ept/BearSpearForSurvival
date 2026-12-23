param([Parameter(Mandatory)][string]$GameDir)
$ErrorActionPreference="Stop"
$root=(Resolve-Path -LiteralPath $GameDir).Path
Add-Type -Path "$PSHOME\Microsoft.CodeAnalysis.dll","$PSHOME\Microsoft.CodeAnalysis.CSharp.dll"

$refs=@(Get-ChildItem 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App\6.*\*.dll' | Where-Object {$_.Name -match '^(System\.(Numerics.Vectors|Private.CoreLib|Runtime|Collections|Linq|Reflection|Console|ObjectModel)|netstandard|mscorlib)\.dll$'})
$refs+=Get-Item "$root\MelonLoader\net6\MelonLoader.dll","$root\MelonLoader\net6\0Harmony.dll","$root\MelonLoader\net6\Il2CppInterop.Runtime.dll","$root\MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll","$root\MelonLoader\Il2CppAssemblies\UnityEngine.CoreModule.dll","$root\MelonLoader\Il2CppAssemblies\Il2Cppmscorlib.dll","$root\MelonLoader\Il2CppAssemblies\UnityEngine.PhysicsModule.dll"
$r=[Microsoft.CodeAnalysis.MetadataReference[]]($refs | ForEach-Object {[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_.FullName)})
$main=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$PSScriptRoot\Mod.cs"))
$tree=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$PSScriptRoot\Combat.cs"))
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('BearSpearForSurvival',[Microsoft.CodeAnalysis.SyntaxTree[]]@($tree,$main),$r,$opt)
$s=[IO.MemoryStream]::new()
$resources=[Microsoft.CodeAnalysis.ResourceDescription[]]@(
    foreach($file in 'World.bin','Spear.rgba'){
        $path=Join-Path $PSScriptRoot $file
        $open={ [IO.File]::OpenRead($path) }.GetNewClosure()
        [Microsoft.CodeAnalysis.ResourceDescription]::new($file,[Func[IO.Stream]]$open,$true)
    }
)
$result=$c.Emit($s,$null,$null,$null,$resources)
$result.Diagnostics | ForEach-Object ToString
if(!$result.Success){throw 'Build failed'}
[IO.File]::WriteAllBytes("$PSScriptRoot\BearSpearForSurvival.dll",$s.ToArray())

