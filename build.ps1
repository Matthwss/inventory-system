param([string]$Output = (Join-Path $PSScriptRoot 'Almox.exe'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
if (!(Test-Path "$framework/csc.exe")) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319'
}
$sourceFiles = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName
$refs = @('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object { "/reference:$framework/WPF/$_.dll" }
& "$framework/csc.exe" /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ "/out:$Output" "/resource:$PSScriptRoot/Theme.xaml,Almox.Theme.xaml" "/win32manifest:$PSScriptRoot/app.manifest" "/win32icon:$PSScriptRoot/Almox.ico" /reference:System.Xaml.dll @refs @sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o aplicativo.' }
