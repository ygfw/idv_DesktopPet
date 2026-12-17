$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path build | Out-Null
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:build\WorkspaceTests.exe src\Behavior.cs src\Memory.cs WorkspaceTests.cs
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & .\build\WorkspaceTests.exe
    if ($LASTEXITCODE) { throw 'Workspace tests failed' }
} finally { Pop-Location }
