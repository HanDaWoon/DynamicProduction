param([string]$GamePath = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Cities Skylines II")
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GamePath 'Cities2_Data\Managed'
$output = Join-Path $PSScriptRoot 'dist\DynamicProduction'
$assemblies = 'mscorlib','System','System.Core','netstandard','Game','Unity.Entities','Unity.Collections',
    'Unity.Mathematics','UnityEngine.CoreModule','Colossal.Core','Colossal.Collections','Colossal.Mathematics',
    'Colossal.UI.Binding','Colossal.IO.AssetDatabase'
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.CSharp.dll"
$references = [Microsoft.CodeAnalysis.MetadataReference[]] @(foreach ($name in $assemblies) {
    [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile((Join-Path $managed "$name.dll"))
})
$sources = [Microsoft.CodeAnalysis.SyntaxTree[]] @(foreach ($file in (Get-ChildItem "$PSScriptRoot/src/*.cs" | Sort-Object Name)) {
    [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName), $null, $file.Name)
})
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$build = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('DynamicProduction', $sources, $references,
    $options.WithDeterministic($true).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release))
$stream = [IO.MemoryStream]::new()
try {
    $result = $build.Emit($stream)
    if (!$result.Success) { throw ($result.Diagnostics -join [Environment]::NewLine) }
    $null = New-Item -ItemType Directory -Path $output -Force
    [IO.File]::WriteAllBytes((Join-Path $output 'DynamicProduction.dll'), $stream.ToArray())
    Copy-Item -LiteralPath "$PSScriptRoot/DynamicProduction.mjs","$PSScriptRoot/DynamicProduction.css" -Destination $output -Force
    Write-Output $output
} finally { $stream.Dispose() }
