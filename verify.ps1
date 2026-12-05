# Runs the full local verification chain and writes a report that can be shared back for analysis.
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File .\verify.ps1
$ErrorActionPreference = 'Continue'
$root = [System.IO.Path]::GetFullPath($PSScriptRoot)
$report = Join-Path $root 'verify-report.txt'
$lines = New-Object System.Collections.ArrayList

function Add-Line([string]$text) {
    [void]$lines.Add($text)
    Write-Host $text
}

Add-Line '=== LargeFolder verify report ==='
Add-Line ('time       : ' + (Get-Date).ToString('yyyy-MM-dd HH:mm:ss zzz'))
Add-Line ('os         : ' + [System.Environment]::OSVersion.VersionString)
Add-Line ('ps         : ' + $PSVersionTable.PSVersion.ToString())
Add-Line ('64bit      : ' + [System.Environment]::Is64BitProcess)
Add-Line ('csc        : ' + (Test-Path -LiteralPath (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe')))
Add-Line ''

$steps = @(
    @{ Name = 'build.ps1';                  Path = (Join-Path $root 'build.ps1') },
    @{ Name = 'tests\run-tests.ps1';        Path = (Join-Path $root 'tests\run-tests.ps1') },
    @{ Name = 'tests\run-geometry-tests.ps1'; Path = (Join-Path $root 'tests\run-geometry-tests.ps1') },
    @{ Name = 'tests\run-ordering-tests.ps1'; Path = (Join-Path $root 'tests\run-ordering-tests.ps1') },
    @{ Name = 'tests\run-scale-tests.ps1';  Path = (Join-Path $root 'tests\run-scale-tests.ps1') }
)

$passed = 0
$failed = 0
$index = 0
foreach ($step in $steps) {
    $index++
    $label = '[' + $index + '/' + $steps.Count + '] ' + $step.Name
    Add-Line ('--- ' + $label)
    if (-not (Test-Path -LiteralPath $step.Path)) {
        Add-Line 'MISSING SCRIPT'
        $failed++
        Add-Line ''
        continue
    }
    $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $step.Path 2>&1 | ForEach-Object { [string]$_ }
    $code = $LASTEXITCODE
    $tail = $output
    if ($tail.Count -gt 300) { $tail = $tail[($tail.Count - 300)..($tail.Count - 1)] }
    foreach ($row in $tail) { Add-Line ('    ' + $row) }
    $verdict = if ($code -eq 0) { 'PASS' } else { 'FAIL' }
    if ($code -eq 0) { $passed++ } else { $failed++ }
    $failedCount = ($output | Select-String -SimpleMatch 'FAILED:' | Measure-Object).Count
    Add-Line ('RESULT ' + $verdict + ' (exit ' + $code + ', failed assertions: ' + $failedCount + ')')
    Add-Line ''
}

Add-Line ('=== SUMMARY: ' + $passed + ' passed / ' + $failed + ' failed ===')
if ($failed -eq 0) {
    Add-Line ('Exe : ' + (Join-Path $root 'LargeFolder.exe'))
    if (Test-Path -LiteralPath (Join-Path $root 'LargeFolder.exe')) {
        $item = Get-Item -LiteralPath (Join-Path $root 'LargeFolder.exe')
        Add-Line ('Size: ' + $item.Length + ' bytes, built ' + $item.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss'))
    }
}

[System.IO.File]::WriteAllLines($report, $lines.ToArray(), (New-Object System.Text.UTF8Encoding($false)))
Write-Host ''
Write-Host ('Report written to ' + $report)
exit $(if ($failed -eq 0) { 0 } else { 1 })
