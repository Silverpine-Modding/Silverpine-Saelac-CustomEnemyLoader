$ErrorActionPreference = 'Stop'
$gameRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$monoRunner = Join-Path $gameRoot 'Plugin Development\SaltExtraDebug\Tests\Items\MonoHost\bin\Release\net9.0\Items.MonoHost.dll'
if (!(Test-Path -LiteralPath $monoRunner)) { throw 'The optional Salt Extra Debug test Mono host must already be built.' }
$sdk = Join-Path (Split-Path (Get-Command dotnet).Source) 'sdk'
$compiler = Join-Path $sdk ((dotnet --version) + '\Roslyn\bincore\csc.dll')
$managed = Join-Path $gameRoot 'Silverpine_Data\Managed'
$output = Join-Path $PSScriptRoot 'bin\Release'
[IO.Directory]::CreateDirectory($output) | Out-Null
$checks = Join-Path $output 'DebugPlacementMono.exe'
$references = @(
    "-r:$managed\mscorlib.dll", "-r:$managed\System.dll", "-r:$managed\System.Core.dll",
    "-r:$managed\netstandard.dll", "-r:$managed\UnityEngine.CoreModule.dll",
    "-r:$managed\Assembly-CSharp.dll", "-r:$gameRoot\BepInEx\core\0Harmony.dll"
)
dotnet $compiler -nologo -nostdlib -target:exe "-out:$checks" @references (Join-Path $PSScriptRoot 'DebugPlacementMono.cs')
if ($LASTEXITCODE) { throw 'Could not compile the placement checks.' }
dotnet $monoRunner $gameRoot $checks
if ($LASTEXITCODE) { throw 'Placement hook checks failed.' }
