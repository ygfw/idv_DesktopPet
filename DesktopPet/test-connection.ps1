$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path build | Out-Null
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /r:System.Security.dll /r:System.Net.Http.dll /out:build\ConnectionTests.exe src\DeepSeek.cs ConnectionTests.cs
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & .\build\ConnectionTests.exe
    if ($LASTEXITCODE) { throw 'Connection tests failed' }
} finally { Pop-Location }
