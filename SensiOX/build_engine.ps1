$w = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$f = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = 'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe'

Write-Host "Compiling SensiOX core assemblies with Roslyn CSC..." -ForegroundColor Green

& $csc /target:library /out:SensiOXEngine.dll /nullable+ `
    /r:$w\PresentationFramework.dll `
    /r:$w\PresentationCore.dll `
    /r:$w\WindowsBase.dll `
    /r:$f\System.dll `
    /r:$f\System.Core.dll `
    /r:$f\System.Xaml.dll `
    /r:$f\System.Management.dll `
    /r:$f\System.Web.Extensions.dll `
    SensiOX.Core\Models\*.cs `
    SensiOX.Core\Native\*.cs `
    SensiOX.Core\Interfaces\*.cs `
    SensiOX.Devices\Services\*.cs `
    SensiOX.Devices\SDK\*.cs `
    SensiOX.Profiles\Data\*.cs `
    SensiOX.Profiles\Services\*.cs `
    SensiOX.Services\Process\*.cs `
    SensiOX.Services\Hotkeys\*.cs `
    SensiOX.Services\OSD\*.cs `
    SensiOX.Overlay\*.cs `
    SensiOX.Plugins\*.cs `
    SensiOX.Plugins\SamplePlugins\*.cs

if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS: SensiOXEngine.dll built cleanly with ZERO errors!" -ForegroundColor Green
} else {
    Write-Host "Compilation failed with exit code $LASTEXITCODE" -ForegroundColor Red
}
