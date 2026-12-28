param([string]$TestModule)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$flags=@('/nologo','/codepage:65001','/platform:x64','/optimize+','/win32icon:Icon.ico','/win32manifest:launcher.manifest','/r:System.IO.Compression.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/res:logo.png,logo','/res:embedded.json,registry','/res:dirt-town.png,art-dirt-town','src\*.cs')
if(Test-Path 'private/Console.cs'){$flags+=@('/r:System.Security.dll','private\*.cs')}
& $compiler /target:winexe /out:Starkins_Launcher_v2.2.0.exe @flags
if($LASTEXITCODE){throw 'Build failed'}
if ($TestModule) {
 & $compiler /target:exe /main:StarkinsLauncher.Smoke /out:Smoke.exe @flags Smoke.cs
 if($LASTEXITCODE){throw 'Test build failed'}
 ./Smoke.exe $TestModule
 if($LASTEXITCODE){throw 'Tests failed'}
}