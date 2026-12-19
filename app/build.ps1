param([switch]$Test, [switch]$Benchmark)
$ErrorActionPreference = 'Stop'
$beforeTemp = $env:TEMP
$beforeTmp = $env:TMP
Push-Location $PSScriptRoot
try {
    $out = New-Item -ItemType Directory -Force -Path 'release'
    $env:TMP = $env:TEMP = (New-Item -ItemType Directory -Force -Path '.build').FullName
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 (x64).' }
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /win32icon:on.ico /resource:on.ico /resource:off.ico /r:System.Web.Extensions.dll /out:release\Wiland.exe Main.cs Panel.cs Physics.cs Snow.cs Pacing.cs Startup.cs Tests.cs
    if ($LASTEXITCODE) { throw 'Build failed' }
    foreach ($mode in @('--test','--windows-test','--bench')) {
        if (($mode -ne '--bench' -and !$Test) -or ($mode -eq '--bench' -and !$Benchmark)) { continue }
        $log = if ($mode -eq '--test') { 'SnowTest\test.txt' } elseif ($mode -eq '--windows-test') { 'SnowTest\windows.txt' } else { 'SnowTest\frames.txt' }
        $start = [DateTime]::UtcNow
        $proc = Start-Process -FilePath (Join-Path $out.FullName 'Wiland.exe') -ArgumentList $mode -WindowStyle Hidden -PassThru
        if (!$proc.WaitForExit(60000)) { $proc.Kill(); throw "Timeout $mode" }
        if ($proc.ExitCode -ne 0 -or (Get-Item -LiteralPath $log).LastWriteTimeUtc -lt $start) { throw "Failed $mode" }
        $result = Get-Content -LiteralPath $log -Raw
        Write-Output $result
        if ($Test -and $mode -ne '--bench' -and $result -notmatch 'PASS\s*$') { throw 'Smoke test failed' }
        if ($mode -eq '--bench' -and ($result -notmatch 'eco=True' -or $result -notmatch 'eco=False')) { throw 'Benchmark incomplete' }
    }
} finally {
    $env:TEMP = $beforeTemp
    $env:TMP = $beforeTmp
    Pop-Location
}
