$w = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$f = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = 'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe'

Write-Host "Compiling SensiOX Desktop Application (SensiOX.exe)..." -ForegroundColor Green

& $csc /target:winexe /out:SensiOX.exe /nullable+ `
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
    SensiOX.Plugins\SamplePlugins\*.cs `
    SensiOX.UI\App.xaml.cs `
    SensiOX.UI\MainWindow.xaml.cs `
    SensiOX.UI\ViewModels\*.cs `
    SensiOX.UI\Views\*.cs

if ($LASTEXITCODE -eq 0) {
    Write-Host "🎉 SUCCESS: SensiOX.exe created successfully!" -ForegroundColor Green
} else {
    Write-Host "Application build failed with exit code $LASTEXITCODE" -ForegroundColor Red
}
