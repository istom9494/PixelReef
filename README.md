# PixelReef 桌面像素鱼缸

<img src="docs/screenshots/icon.png" width="96" align="right" />

PixelReef 是一个常驻 Windows 桌面的像素风小鱼缸：它待在屏幕右下角，16 种小鱼在里面游动、抢食、群游，饿了会死，死了会进鱼冢。全部画面都是代码逐像素画出来的，没有任何图片资源。

![鱼缸](docs/screenshots/tank.png)

## 下载安装

到 [Releases](https://github.com/istom9494/PixelReef/releases) 页面下载 `PixelReef-Setup-x.x.x.exe`，双击安装。

- 不需要管理员权限，安装到当前用户目录（`%LOCALAPPDATA%\Programs\PixelReef`）
- 系统要求：Windows 10 / 11（.NET Framework 4 是系统自带的，不用另装）
- 安装时可以勾选「开机自启动」

## 怎么玩

- 小鱼缸默认在屏幕右下角，按住上、下边框可以拖动；托盘里的小鱼图标有菜单：显示/隐藏、大小、穿透模式（鼠标点穿过去）、重置位置、全屏壁纸、设置、退出
- **点水面投喂**。每个品种耐饿时间不同（3～8 天），到期不喂真的会饿死；每条鱼的剩余时间在「设置 → 缸中鱼」里看
- 放鱼、批量捞出、改备注名都在设置里；鱼缸容量 10 格，小龙鱼占 1 格，灯鱼这类只占半格
- 新鱼会从缸口跳进水里，溅起水花；捞出时有鱼钩、渔网、扫网三种动画
- 16 种鱼各有自己的游速、体型、耐饿天数，其中龙鱼是单独画的大鱼，会追着食物跑
- 10 种造景、10 种缸框、玻璃透明度、气泡 / 水草 / 造景开关
- 全屏壁纸模式：把鱼缸画在桌面壁纸之上、图标之下
- 存档是 exe 旁边的几个纯文本文件（`stock-v1.txt`、`fed.txt`、`grave-v1.txt` 等），想备份直接复制走就行

## 设置

Windows 11 风格的设置页：分组卡片、开关、滑条，按 DPI 自动缩放。

| 通用 | 鱼图鉴 | 造景 |
| --- | --- | --- |
| ![](docs/screenshots/settings-general.png) | ![](docs/screenshots/settings-species.png) | ![](docs/screenshots/settings-scenery.png) |

## 从源码构建

Windows 版的全部代码就是一个文件：`Windows\Tank.cs`（WinForms，C#）。

- 安装 [Inno Setup 6](https://jrsoftware.org/isinfo.php)
- 运行 `Windows\installer\build.cmd`，它用系统自带的 C# 编译器编译，然后打包成 `Windows\dist\PixelReef-Setup-<版本>.exe`
- 版本号在 `Windows\installer\PixelReef.iss` 里的 `AppVersion`

`Mac\` 目录下是一个 Avalonia 的 macOS 移植版（`build-mac.ps1` 在 Windows 上交叉编译），还在测试中，暂时没有发布安装包。

## 许可证

[GPL-3.0](LICENSE)

---

## English

PixelReef is a pixel-art desktop aquarium for Windows 10/11 that lives in the corner of your screen. Every sprite is drawn in code — no image assets. 16 fish species with their own speed, size and hunger (they really starve after 3–8 days without food), feeding by clicking the water, naming, a fish grave, netting animations, 10 landscapes, 10 frames, glass transparency, a fullscreen wallpaper mode, and a Windows 11 style settings window.

**Download:** grab `PixelReef-Setup-x.x.x.exe` from [Releases](https://github.com/istom9494/PixelReef/releases) — no admin rights needed.

**Build:** the whole Windows app is one file, `Windows\Tank.cs` (WinForms). Install Inno Setup 6 and run `Windows\installer\build.cmd`; the version lives in `PixelReef.iss`. `Mac\` holds an in-progress Avalonia port for macOS.

**License:** GPL-3.0.
