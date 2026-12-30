; PixelReef 安装脚本（Inno Setup 6）
; 不要直接编译本文件，运行同目录的 build.cmd 即可：
;   1) 用 .NET Framework 自带的 csc 把 ..\Tank.cs 编译到 stage\
;   2) 调用 ISCC 按本脚本打包，输出 ..\dist\PixelReef-Setup-<版本>.exe
; 本文件含中文，必须保存为带 BOM 的 UTF-8。

#define AppName "PixelReef"
#define AppVersion "1.2.0"
#define AppExe "PixelReef.exe"

[Setup]
; 固定不变的 GUID，升级安装靠它识别为同一个程序
AppId={{46F5EE2F-A39E-4080-B652-6D26F1283CFD}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
AppComments=桌面像素鱼缸
; 程序把配置（fed.txt / stock-v1.txt 等）写在自身目录，
; 装到 Program Files 会没有写权限，所以按用户安装、不需要管理员权限。
DefaultDirName={localappdata}\Programs\{#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
; 安装/卸载前若 PixelReef 正在运行（包括从别处运行的副本），提示先退出。
; 名字来自 Tank.cs 里的单实例互斥量 Local\PixelReefTom。
AppMutex=Local\PixelReefTom
CloseApplications=yes
RestartApplications=no
; 输出
OutputDir=..\dist
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
SetupIconFile=stage\fish.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; 控制面板"应用和功能"里显示的信息
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
VersionInfoVersion={#AppVersion}.0
VersionInfoProductTextVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} 安装程序

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[Tasks]
; Inno 的任务默认是勾选的：桌面快捷方式保持默认勾选（装完桌面就有图标），
; 开机自启则加 unchecked 让用户自己勾。
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "autostart"; Description: "开机自动启动 {#AppName}"; GroupDescription: "其他任务："; Flags: unchecked

[Files]
Source: "stage\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
; 运行时窗体/托盘图标从这里加载，缺少会启动失败
Source: "stage\fish.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; 与程序内"设置 → 通用 → 开机自启动"读写的是同一个键值，两边保持一致
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"""; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

; 卸载只删除安装进去的文件，运行后生成的存档（stock-v1.txt、fed.txt 等）会留在
; {app} 里，重新安装后鱼缸里的鱼还在。想彻底清空就手动删掉那个目录。
