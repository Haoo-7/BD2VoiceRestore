param(
    [string]$FileJsonPath = "$env:USERPROFILE\AppData\LocalLow\Gamfs\BrownDust II\com.unity.addressables\file.json",
    [string]$AssemblyCSharpPath = '',
    [string]$CatalogJsonPath = "$env:USERPROFILE\AppData\LocalLow\Gamfs\BrownDust II\com.unity.addressables\catalog_alpha.json"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($AssemblyCSharpPath)) {
    if (-not [string]::IsNullOrWhiteSpace($env:BD2_GAME_DIR)) {
        $AssemblyCSharpPath = Join-Path $env:BD2_GAME_DIR 'BrownDust II_Data\Managed\Assembly-CSharp.dll'
    } else {
        foreach ($drive in @('C', 'D', 'E', 'F')) {
            $candidate = "${drive}:\Neowiz\Browndust2\BrownDust2_10000002\BrownDust II_Data\Managed\Assembly-CSharp.dll"
            if (Test-Path $candidate) {
                $AssemblyCSharpPath = $candidate
                break
            }
        }
    }
}
if ([string]::IsNullOrWhiteSpace($AssemblyCSharpPath) -or -not (Test-Path $AssemblyCSharpPath)) {
    throw "Assembly-CSharp.dll not found. Pass -AssemblyCSharpPath <path> or set `$env:BD2_GAME_DIR."
}

$repoRoot = Split-Path $PSScriptRoot -Parent
$pwshDir = Split-Path (Get-Process -Id $PID).Path

Add-Type -Path (Join-Path $pwshDir 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $pwshDir 'Microsoft.CodeAnalysis.CSharp.dll')
Add-Type -AssemblyName System.Reflection.Metadata

$sourceFiles = @(
    (Join-Path $repoRoot 'BD2VoiceRestore\VoiceBundleIndex.cs'),
    (Join-Path $repoRoot 'BD2VoiceRestore\Fsb5BankIndex.cs'),
    (Join-Path $repoRoot 'BD2VoiceRestore.Tests\VoiceBundleIndexTests.cs')
)

$parseOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new(
    [Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Latest
)

$syntaxTrees = [System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
foreach ($file in $sourceFiles) {
    $text = [System.IO.File]::ReadAllText($file, [System.Text.Encoding]::UTF8)
    $syntaxTrees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $parseOptions, $file))
}

$refs = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
$null = [System.Text.Json.JsonDocument]
$runtimeAssemblies = [AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { -not $_.IsDynamic -and $_.Location }
foreach ($asm in $runtimeAssemblies) {
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($asm.Location))
}
$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile([System.Reflection.Metadata.MetadataReader].Assembly.Location))

$compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
    'BD2VoiceRestore.Tests.InMemory',
    $syntaxTrees,
    $refs,
    [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
)

$ms = [System.IO.MemoryStream]::new()
$emit = $compilation.Emit($ms)
if (-not $emit.Success) {
    $emit.Diagnostics | ForEach-Object { Write-Host $_.ToString() }
    throw "Test compilation failed."
}

$ms.Position = 0
$testAsm = [System.Reflection.Assembly]::Load($ms.ToArray())
$ms.Dispose()

$testType = $testAsm.GetType('BD2VoiceRestore.Tests.VoiceBundleIndexTests', $true)
$runMethod = $testType.GetMethod(
    'Run',
    [System.Reflection.BindingFlags]::Public -bor [System.Reflection.BindingFlags]::Static,
    $null,
    [Type[]]@([string], [string], [string]),
    $null)
$exitCode = $runMethod.Invoke($null, @($FileJsonPath, $AssemblyCSharpPath, $CatalogJsonPath))
if ($exitCode -ne 0) {
    throw "Tests exited with code $exitCode"
}
