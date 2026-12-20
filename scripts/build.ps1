param(
    [string]$GameDir = '',
    [string]$BepInExDir = '',
    [string]$OutDir = (Join-Path (Split-Path $PSScriptRoot -Parent) 'dist')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Resolve-BD2GameDir([string]$Explicit) {
    if (-not [string]::IsNullOrWhiteSpace($Explicit)) { return $Explicit }
    if (-not [string]::IsNullOrWhiteSpace($env:BD2_GAME_DIR)) { return $env:BD2_GAME_DIR }
    foreach ($drive in @('C', 'D', 'E', 'F')) {
        $candidate = "${drive}:\Neowiz\Browndust2\BrownDust2_10000002"
        if (Test-Path (Join-Path $candidate 'BrownDust II.exe')) { return $candidate }
    }
    throw "BrownDust 2 installation not found. Pass -GameDir <path> or set `$env:BD2_GAME_DIR."
}

$GameDir = Resolve-BD2GameDir $GameDir
if ([string]::IsNullOrWhiteSpace($BepInExDir)) {
    $BepInExDir = if (-not [string]::IsNullOrWhiteSpace($env:BEPINEX_DIR)) { $env:BEPINEX_DIR } else { $GameDir }
}

$repoRoot = Split-Path $PSScriptRoot -Parent
$srcDir = Join-Path $repoRoot 'BD2VoiceRestore'
$managedDir = Join-Path $GameDir 'BrownDust II_Data\Managed'
$bepCoreDir = Join-Path $BepInExDir 'BepInEx\core'

if (-not (Test-Path $managedDir)) {
    throw "Game Managed directory not found: $managedDir"
}
if (-not (Test-Path $bepCoreDir)) {
    throw "BepInEx core directory not found: $bepCoreDir"
}

$pwshDir = Split-Path (Get-Process -Id $PID).Path
$codeAnalysisDll = Join-Path $pwshDir 'Microsoft.CodeAnalysis.dll'
$codeAnalysisCSharpDll = Join-Path $pwshDir 'Microsoft.CodeAnalysis.CSharp.dll'

if (-not (Test-Path $codeAnalysisDll) -or -not (Test-Path $codeAnalysisCSharpDll)) {
    throw "Roslyn assemblies not found in PowerShell 7 directory: $pwshDir"
}

Add-Type -Path $codeAnalysisDll
Add-Type -Path $codeAnalysisCSharpDll
Add-Type -AssemblyName System.Reflection.Metadata

$sourceFiles = @(
    (Join-Path $srcDir 'VoiceBundleIndex.cs'),
    (Join-Path $srcDir 'Fsb5BankIndex.cs'),
    (Join-Path $srcDir 'AddressablesBundleResolver.cs'),
    (Join-Path $srcDir 'CompanionFallbackManager.cs'),
    (Join-Path $srcDir 'Plugin.cs'),
    (Join-Path $srcDir 'VoiceRestorePatches.cs'),
    (Join-Path $srcDir 'VoiceSwitcherUI.cs'),
    (Join-Path $srcDir 'NativeSettingUIIntegration.cs')
)

$parseOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new(
    [Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp9
)

$syntaxTrees = [System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
foreach ($file in $sourceFiles) {
    if (-not (Test-Path $file)) {
        throw "Source file missing: $file"
    }
    $text = [System.IO.File]::ReadAllText($file, [System.Text.Encoding]::UTF8)
    $syntaxTrees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $parseOptions, $file))
}

$refPaths = @(
    (Join-Path $managedDir 'mscorlib.dll'),
    (Join-Path $managedDir 'netstandard.dll'),
    (Join-Path $managedDir 'System.dll'),
    (Join-Path $managedDir 'System.Core.dll'),
    (Join-Path $managedDir 'UnityEngine.dll'),
    (Join-Path $managedDir 'UnityEngine.CoreModule.dll'),
    (Join-Path $managedDir 'UnityEngine.IMGUIModule.dll'),
    (Join-Path $managedDir 'UnityEngine.TextRenderingModule.dll'),
    (Join-Path $managedDir 'UnityEngine.UI.dll'),
    (Join-Path $managedDir 'UnityEngine.UIModule.dll'),
    (Join-Path $managedDir 'Unity.TextMeshPro.dll'),
    (Join-Path $managedDir 'Unity.Addressables.dll'),
    (Join-Path $managedDir 'Unity.ResourceManager.dll'),
    (Join-Path $managedDir 'FMODUnity.dll'),
    (Join-Path $managedDir 'Assembly-CSharp.dll'),
    (Join-Path $bepCoreDir 'BepInEx.dll'),
    (Join-Path $bepCoreDir '0Harmony.dll')
)

$references = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach ($rp in $refPaths) {
    if (-not (Test-Path $rp)) {
        throw "Reference assembly not found: $rp"
    }
    $references.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($rp))
}

$diagOverrides = [System.Collections.Generic.Dictionary[string, Microsoft.CodeAnalysis.ReportDiagnostic]]::new()
$diagOverrides['CS1701'] = [Microsoft.CodeAnalysis.ReportDiagnostic]::Suppress
$diagOverrides['CS1702'] = [Microsoft.CodeAnalysis.ReportDiagnostic]::Suppress

$compilationOptions = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithSpecificDiagnosticOptions($diagOverrides)

$compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
    'BD2VoiceRestore',
    $syntaxTrees,
    $references,
    $compilationOptions
)

if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
}

$outDll = Join-Path $OutDir 'BD2VoiceRestore.dll'
$outFs = [System.IO.File]::Create($outDll)
try {
    $emitResult = $compilation.Emit($outFs)
}
finally {
    $outFs.Dispose()
}

$errorsAndWarnings = $emitResult.Diagnostics | Where-Object {
    $_.Severity -eq [Microsoft.CodeAnalysis.DiagnosticSeverity]::Error -or
    $_.Severity -eq [Microsoft.CodeAnalysis.DiagnosticSeverity]::Warning
}

foreach ($diag in $errorsAndWarnings) {
    Write-Host $diag.ToString()
}

if (-not $emitResult.Success -or ($errorsAndWarnings | Measure-Object).Count -gt 0) {
    throw "Compilation failed or emitted warnings."
}

# PE metadata audit: ensure Unity Mono target references only and zero System.Private.CoreLib
$fs = [System.IO.File]::OpenRead($outDll)
$pe = [System.Reflection.PortableExecutable.PEReader]::new($fs)
$md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)

$asmRefs = @()
foreach ($arh in $md.AssemblyReferences) {
    $ar = $md.GetAssemblyReference($arh)
    $asmRefs += "$($md.GetString($ar.Name)) ($($ar.Version))"
}
$pe.Dispose()
$fs.Dispose()

if ($asmRefs -match 'System\.Private\.CoreLib') {
    throw "PE metadata audit failed: BD2VoiceRestore.dll references System.Private.CoreLib!"
}

Write-Host "Build succeeded: $outDll"
Write-Host "Assembly references:"
$asmRefs | ForEach-Object { Write-Host "  - $_" }
