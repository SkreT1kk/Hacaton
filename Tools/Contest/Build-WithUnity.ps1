param([Parameter(Mandatory = $true)][string]$UnityEditorPath)
$ErrorActionPreference = 'Stop'
$unityData = Join-Path (Split-Path -Parent $UnityEditorPath) 'Data'
$dotnetRuntime = Join-Path $unityData 'NetCoreRuntime/dotnet.exe'
$compiler = Join-Path $unityData 'DotNetSdkRoslyn/csc.dll'
$referencePath = Join-Path $unityData 'UnityReferenceAssemblies/unity-4.8-api'
foreach ($required in @($dotnetRuntime, $compiler, $referencePath)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "Required Unity compiler dependency is missing: $required" }
}
$submission = & (Join-Path $PSScriptRoot 'Export-Submission.ps1')
$outputExe = Join-Path $PSScriptRoot 'generated/Hacaton.Contest.exe'
$compilerArgs = @($compiler, '/nologo', '/noconfig', '/nostdlib+', '/langversion:9', '/target:exe', '/optimize+', "/out:$outputExe")
foreach ($assembly in @('mscorlib.dll', 'System.dll', 'System.Core.dll')) {
    $compilerArgs += '/reference:' + (Join-Path $referencePath $assembly)
}
$compilerArgs += $submission
& $dotnetRuntime @compilerArgs
if ($LASTEXITCODE -ne 0) { throw 'Contest compilation failed.' }
Write-Output $outputExe
