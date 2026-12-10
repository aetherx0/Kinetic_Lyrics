param([switch]$Preview, [switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
if (![Environment]::Is64BitOperatingSystem -or [Environment]::OSVersion.Version.Build -lt 17763) {
    throw 'Kinetic Lyrics requires 64-bit Windows 10 version 1809 or later.'
}
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Set-Location -LiteralPath $PSScriptRoot
$bin = Join-Path $PSScriptRoot 'build'
$page = Join-Path $bin 'wallpaper'
New-Item -ItemType Directory -Force -Path $page | Out-Null
$sdk = '1.0.3537.50'
$revision = 'f8b2f1677bffa01ba2f0d13aec0e018b7049de93'
$tempDir = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $tempDir | Out-Null
try {
    if (!(Test-Path "$bin\sdk-$sdk.ready")) {
        Write-Host 'Downloading Microsoft WebView2 libraries...'
        $package = "$tempDir\webview.zip"
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$sdk/microsoft.web.webview2.$sdk.nupkg" -UseBasicParsing -OutFile $package
        Expand-Archive -LiteralPath $package -DestinationPath "$tempDir\sdk"
        foreach ($dll in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll') {
            Copy-Item "$tempDir\sdk\lib\net462\$dll" $bin -Force
        }
        Copy-Item "$tempDir\sdk\runtimes\win-x64\native\WebView2Loader.dll" $bin -Force
        Set-Content "$bin\sdk-$sdk.ready" $sdk
    }
    if (!(Test-Path "$page\index.html") -or !(Test-Path "$page\$revision.ready")) {
        Write-Host 'Downloading the original Kinetic Lyrics renderer...'
        Invoke-WebRequest "https://raw.githubusercontent.com/Tuarisss/kinetic-lyrics-kde/$revision/workshop/index.html" -UseBasicParsing -OutFile "$tempDir\index.html"
        Copy-Item "$tempDir\index.html" "$page\index.html" -Force
        Set-Content "$page\$revision.ready" $revision
    }
} finally {
    Remove-Item -LiteralPath $tempDir -Recurse -Force
}
$exe = "$bin\KineticLyrics.exe"
$sources = @(Get-ChildItem "$PSScriptRoot\src\*.cs")
if (!(Test-Path $exe) -or ($sources | Where-Object LastWriteTimeUtc -gt (Get-Item $exe).LastWriteTimeUtc)) {
    Write-Host 'Building the Windows host...'
    $fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $ref = Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime" -Filter System.Runtime.dll -Recurse | Select-Object -First 1
    $md = "$env:windir\System32\WinMetadata"
    $refs = @('System.Windows.Forms.dll','System.Drawing.dll','System.Web.Extensions.dll',"$fx\System.Runtime.WindowsRuntime.dll",$ref.FullName,
        "$md\Windows.Foundation.winmd","$md\Windows.Media.winmd","$md\Windows.Storage.winmd",
        "$bin\Microsoft.Web.WebView2.Core.dll","$bin\Microsoft.Web.WebView2.WinForms.dll")
    $argsForCompiler = @('/nologo','/optimize+','/target:winexe','/platform:x64',"/out:$exe") + @($refs | ForEach-Object { "/reference:$_" }) + $sources.FullName
    & "$fx\csc.exe" @argsForCompiler
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed. Close any running copy and check the compiler output above.' }
}
Copy-Item "$PSScriptRoot\src\bridge.js" $bin -Force
if (!$BuildOnly) {
    if ($Preview) { Start-Process $exe -ArgumentList '--preview' }
    else { Start-Process $exe }
}
