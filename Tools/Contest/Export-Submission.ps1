param([string]$OutputPath)
$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
if (-not $OutputPath) { $OutputPath = Join-Path $PSScriptRoot 'generated/Submission.cs' }
$corePath = Join-Path $projectRoot 'Assets/Scripts/Core'
$sources = @(Get-ChildItem -LiteralPath $corePath -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
$sources += Join-Path $PSScriptRoot 'Program.cs'
$imports = [System.Collections.Generic.SortedSet[string]]::new()
$bodies = [System.Collections.Generic.List[string]]::new()
foreach ($source in $sources) {
    $sourceText = [System.IO.File]::ReadAllText($source)
    foreach ($match in [regex]::Matches($sourceText, '(?m)^using [^;]+;\r?$')) {
        [void]$imports.Add($match.Value.Trim())
    }
    $bodies.Add([regex]::Replace($sourceText, '(?m)^using [^;]+;\r?\n?', '').Trim())
}
$fullOutput = [System.IO.Path]::GetFullPath($OutputPath)
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($fullOutput)) | Out-Null
$submission = '// Generated from the same C# core used by Unity. Run Export-Submission.ps1 to update.' + "`n" + ($imports -join "`n") + "`n`n" + ($bodies -join "`n`n") + "`n"
[System.IO.File]::WriteAllText($fullOutput, $submission, [System.Text.UTF8Encoding]::new($false))
Write-Output $fullOutput
