# SwitchLab · 轴体试听室

用键盘、鼠标或触摸屏试听 17 款机械键盘轴体，切换轴体时可以直接比较按下和回弹的声音。

## 浏览器版

下载并解压仓库，直接用浏览器打开 [collab/switch-sound.html](collab/switch-sound.html)。点击轴体名称，再按键试听。首次播放可能需要点击页面以启用音频。

## Windows 桌面版

需要 Windows x64、.NET Framework 4.8 和 Microsoft Edge WebView2 Runtime。在仓库根目录打开 PowerShell，下载并解压 WebView2 SDK，再构建桌面版。

~~~powershell
Invoke-WebRequest https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg -OutFile desktop/sdk.zip
Expand-Archive desktop/sdk.zip -DestinationPath desktop/sdk -Force
powershell.exe -NoProfile -File .\desktop\build.ps1
.\desktop\SwitchLab\SwitchLab.exe
~~~

分享桌面版时请保留整个 desktop/SwitchLab 文件夹，包括 ui、运行库和 WebView2 的 LICENSE.txt 与 NOTICE.txt。

全局音效默认关闭。启用后，程序会监听其他应用的按键按下和松开事件来播放声音。输入密码前建议先用 **Ctrl+Alt+F8** 关闭全局音效。关闭窗口后程序仍在系统托盘运行，右键托盘图标可以切换轴体、调节音量或退出。
