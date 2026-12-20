$ErrorActionPreference = 'Stop'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /platform:x64 "/out:$PSScriptRoot\YetiMicStatus.exe" "$PSScriptRoot\YetiMicStatus.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
