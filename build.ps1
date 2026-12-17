$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Microsoft .NET Framework 4.x x64 compiler required' }
function Invoke-Compiler {
    & $compiler /nologo /platform:x64 /optimize+ /codepage:65001 @args
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
}
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path bin,bin\sample | Out-Null
    Invoke-Compiler /out:bin\sample\Sample.exe tools\Sample.cs
    Push-Location bin\sample
    try {
        & .\Sample.exe
        if ($LASTEXITCODE -ne 0) { throw 'Sample generation failed' }
    } finally { Pop-Location }
    $files = @('jumpframes.png','crawl.png','turn.png','clean.png','run.png','hd.png','action.png','laugh.wav','wall.png')
    $resources = foreach ($f in $files) {
        $path = "assets\$f"
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { $path = "bin\sample\$f" }
        $key = switch ($f) { 'wall.png' { 'meadow.png' } 'hd.png' { 'pet.png' } default { $f } }
        "/resource:$path,$key"
    }
    $sources = (Get-ChildItem src -Filter *.cs).FullName
    Invoke-Compiler /target:winexe /main:Desk /out:bin\NaiwaPet-Jump.exe @resources @sources
    Invoke-Compiler /target:winexe /main:RealStart /out:bin\Naiwa-Desktop.exe @resources @sources
    Get-ChildItem bin -Filter *.exe
} finally { Pop-Location }
