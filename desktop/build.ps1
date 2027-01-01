$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force SwitchLab/ui | Out-Null
Copy-Item sdk/lib/net462/Microsoft.Web.WebView2.Core.dll,sdk/lib/net462/Microsoft.Web.WebView2.WinForms.dll,sdk/runtimes/win-x64/native/WebView2Loader.dll,sdk/LICENSE.txt,sdk/NOTICE.txt SwitchLab -Force
$html=Get-Content ../collab/switch-sound.html -Raw -Encoding utf8
$bridge=Get-Content bridge.js -Raw -Encoding utf8
$html.Replace('</script>',"$bridge</script>") | Set-Content SwitchLab/ui/index.html -Encoding utf8
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32manifest:app.manifest /win32icon:SwitchLab.ico /platform:x64 /codepage:65001 /out:SwitchLab/SwitchLab.exe /r:SwitchLab/Microsoft.Web.WebView2.Core.dll /r:SwitchLab/Microsoft.Web.WebView2.WinForms.dll Lab.cs TrayStyle.cs
if($LASTEXITCODE){throw '编译失败'}



