PixelReef for macOS — 安装说明
================================

两个压缩包，按你的 Mac 选一个：
  PixelReef-macOS-AppleSilicon.zip   —— M1 / M2 / M3 / M4 等 Apple 芯片的 Mac
  PixelReef-macOS-Intel.zip          —— Intel 芯片的 Mac
（左上角  → 关于本机，"芯片"一栏写着 Apple M* 就是 Apple Silicon。）

安装
----
1. 双击 zip 解压，得到 PixelReef.app。
2. 把 PixelReef.app 拖进「应用程序」文件夹（不拖也能用，只是以后不好找）。
3. 第一次打开会被系统拦住（"无法验证开发者" / "已损坏"），因为这个包没有 Apple 签名。
   任选一种放行方式：
   a) 打开「终端」(Terminal)，粘贴这一行回车（需要输入一次开机密码）：
        sudo xattr -cr /Applications/PixelReef.app
      以后再双击就能正常打开。
   b) 或者：先双击 PixelReef.app 一次（会提示被拦住），然后打开
      「系统设置 → 隐私与安全性」，往下翻到 "已阻止使用 PixelReef"，点「仍要打开」。
      （macOS 15 Sequoia 之前也可以直接在 app 上右键 → 打开。）

启动后会发生什么
----------------
- 屏幕右下角出现小鱼缸（和 Windows 版一样，默认 10 条鱼），同时菜单栏右上角出现一个小鱼图标。
- 小鱼图标点开是菜单：显示/隐藏、大小(25/50/75/100%)、切换穿透模式、重置鱼缸位置、设置、退出。
- 小窗的上下边框可以拖动，点水面投喂；退出请走菜单栏图标 → 退出 PixelReef。
- 开机自启动：设置 → 权限 → 勾选「开机自启动」（会在 ~/Library/LaunchAgents 下写一个文件）。
- 存档和设置在 ~/Library/Application Support/PixelReef/，文件名和格式与 Windows 版完全一样，
  可以把 Windows 那边的 stock-v1.txt / grave-v1.txt / fed.txt / reef-*.txt / glass-options.txt 拷过去直接接着养。

和 Windows 版的差异
------------------
- 全屏壁纸：Mac 版暂时没有这个功能，只有右下角的小鱼缸（设置页和菜单栏菜单里也没有这一项）。
- 托盘菜单里的"大小"是 4 个固定档位（25/50/75/100%），不是滑块。
- 其余功能（鱼冢、捞出动画、按品种耐饿、群游、设置页、鱼图鉴、造景、缸框、玻璃透明度、穿透模式）均已移植。

如果打不开 / 闪退 / 哪里不对
---------------------------
1. 先看日志：在「终端」里运行
       cat ~/Library/Application Support/PixelReef/crash.log
   把内容发给我（文件不存在就是没有记录到错误）。
2. 需要更详细的输出时，在「终端」里直接运行
       /Applications/PixelReef.app/Contents/MacOS/PixelReef
   复现问题后把终端里打印的全部内容发给我。
