param([switch]$TestWithReceiver)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    & $compiler /nologo /out:IconMaker.exe IconMaker.cs
    if ($LASTEXITCODE) { throw 'Icon generator compilation failed' }
    & .\IconMaker.exe
    if ($LASTEXITCODE) { throw 'Icon generation failed' }
    if ($TestWithReceiver) {
        & $compiler /nologo /optimize+ /platform:x64 /target:exe /codepage:65001 /out:Check.exe Check.cs Shortcut.cs Receiver.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & .\Check.exe
        if ($LASTEXITCODE) { throw 'Test failed. Connect the receiver and start Typeless before testing.' }
    }
    & $compiler /nologo /optimize+ /platform:x64 /target:winexe /codepage:65001 /win32icon:MicMini.ico /out:MicMiniTypeless.exe Bridge.cs Shortcut.cs Receiver.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    Get-Item -LiteralPath .\MicMiniTypeless.exe
} finally { Pop-Location }
