$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /out:tests\output\Wide.exe tools\Wide.cs
if($LASTEXITCODE -ne 0){throw 'compile'}
& .\tests\output\Wide.exe
if($LASTEXITCODE -ne 0){throw 'bake'}
