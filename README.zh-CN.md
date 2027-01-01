# Mouse Jiggler

[English](README.md) · **简体中文** · [下载最新版](https://github.com/haokanjiang/mousejiggler-osx/releases/latest)

在长时间安装、演示或监看任务时保持显示器唤醒。可以让鼠标在空闲时小幅移动，也可以选择「静默」让指针留在原处。支持 Windows 和 macOS，提供简体中文和英文界面。

<p>
  <img src="docs/screenshots/macos-panel.png" width="264" alt="macOS 菜单栏面板，显示最近移动时间、本轮间隔和各项设置">
  <img src="docs/screenshots/macos-access.png" width="416" alt="macOS 首次启动的辅助功能授权窗口">
</p>

## 选择安装包

从[这个仓库的发布页](https://github.com/haokanjiang/mousejiggler-osx/releases)下载。上游项目的包管理器版本可能不包含这里的界面和 macOS 功能。

| 电脑 | 下载文件 | 运行环境 |
| --- | --- | --- |
| Mac，Apple 芯片或 Intel | `MouseJiggler-macOS-universal.dmg` | macOS 13 及以上 |
| Windows，Intel 或 AMD | `MouseJiggler-standalone-x64.zip` | 自带运行时 |
| Windows，ARM64 | `MouseJiggler-standalone-arm64.zip` | 自带运行时 |
| Windows，Intel 或 AMD | `MouseJiggler-mainline-x64.zip` | 需安装 .NET 10 桌面运行时 |
| Windows，ARM64 | `MouseJiggler-mainline-arm64.zip` | 需安装 .NET 10 桌面运行时 |

Windows 用户不确定是否安装了 .NET 时，选 **standalone**。在「设置 → 系统 → 系统信息」查看系统类型。下载后可以用 PowerShell 的 `Get-FileHash <文件路径> -Algorithm SHA256` 或 macOS 的 `shasum -a 256 <文件路径>` 对照发布页的 `SHA256SUMS.txt`。

## 首次运行

### Windows

1. 解压整个 ZIP，运行 `MouseJiggler.exe`。默认打开独立配置窗口，打开「摇动鼠标」即可开始。
2. 单击托盘图标打开快捷面板。点「打开配置」、双击托盘图标或再次运行程序可回到独立窗口。两处共享设置和当前会话。
3. 关闭或最小化窗口会保留托盘进程。要结束程序，请选「退出 Mouse Jiggler」。

### macOS

1. 打开 DMG，将 **Mouse Jiggler.app** 拖入「应用程序」，从该目录启动。发布包使用临时签名，未经 Apple 公证。若系统阻止打开，请先核对来源和校验值，仅在确认可信且系统提供选项时，到「系统设置 → 隐私与安全性」选择「仍要打开」。
2. 在引导窗口点「授权」，按系统提示在「隐私与安全性 → 辅助功能」允许已安装的 Mouse Jiggler。应用不需要屏幕录制权限。
3. 授权后点「打开 Mouse Jiggler」，或单击菜单栏指针图标。右键菜单可以开始、停止或退出。

**已经授权仍提示未授权？** 先退出其他副本，确认打开的是「应用程序」里的版本。重新构建或更换签名可能使旧授权失效。保持应用运行，执行以下命令查询图形应用的实际状态。

```sh
"/Applications/Mouse Jiggler.app/Contents/MacOS/MouseJiggler" --permission-status
```

`Accessibility` 控制面板能否解锁，`Mouse events` 表示系统是否允许发送鼠标事件。若只有后者为否，使用面板中的「申请鼠标事件权限」。

## 使用与排查

按 **Ctrl + Shift + J**（Mac 上为 **⌃⇧J**）随时切换摇动。设置保存在本机，常规启动时摇动默认关闭。开启「启动时最小化」后，使用托盘或菜单栏打开面板。

| 模式 | 指针行为 |
| --- | --- |
| 普通 Normal | 沿对角线往返 |
| 静默 Zen | 保持唤醒，指针不移动 |
| 画圈 Circle | 沿八个方向循环 |
| 水平 Linear | 水平往返 |

- **间隔**为 1 到 10,800 秒。启用随机间隔后，初始等待使用设定值，每次摇动后从 1 到设定值之间等概率抽取整数秒。状态卡显示本次间隔和范围，输入框保留上限。
- **距离**为 1 到 120 倍。普通模式下，倍率 1 每次横纵各移动 4 个坐标单位。倍率过高会影响操作。
- **看不到移动时**，确认未选静默模式，将指针移出面板并松开鼠标，等待一个完整的空闲间隔。检测到手动移动或指针停在面板内时会跳过本轮。状态卡上的时间表示最近检测到的指针移动。
- **锁屏时暂停**会在锁屏时暂停摇动和保活，解锁后恢复之前开启的会话。

## 命令行

指定启动参数前先退出旧实例。以下示例在启动时以普通模式摇动，随机间隔上限为 10 秒，距离倍率为 2，锁屏时暂停。

```powershell
.\MouseJiggler.exe -j -o normal -r -s 10 -d 2 -l
```

```sh
open "/Applications/Mouse Jiggler.app" --args -j -o normal -r -s 10 -d 2 -l
```

| 参数 | 用途 |
| --- | --- |
| `-j`, `--jiggle` | 启动时开始摇动 |
| `-m`, `--minimized` | 启动时最小化 |
| `-g`, `--settings` | 启动时直接显示配置，优先于最小化 |
| `-o`, `--mode` | `normal`、`zen`、`circle`、`linear` |
| `-r`, `--random` | 启用随机间隔 |
| `-s`, `--seconds` | 间隔秒数，默认 60 |
| `-d`, `--distance` | 距离倍率，默认 1 |
| `-l`, `--respect-locked-state` | 锁屏时暂停 |
| `--stop-jiggling` | 让运行中的实例停止摇动，保留应用 |
| `--permission-status` | 仅 macOS，查询正在运行的应用权限 |
| `-h`, `-?`, `--help` 或 `--version` | 查看帮助或版本 |

需要定时停止时，可以让 Windows 任务计划程序调用 `MouseJiggler.exe --stop-jiggling`，或在 Mac 上直接运行 `"/Applications/Mouse Jiggler.app/Contents/MacOS/MouseJiggler" --stop-jiggling`。没有正在运行的实例时命令返回非零状态。

## 从源码构建

**Windows** 需要 .NET 10 SDK。在仓库根目录执行下列命令。将配置名换成上表中 ZIP 文件名对应的 `mainline-x64`、`mainline-arm64`、`standalone-x64` 或 `standalone-arm64`。

```powershell
dotnet publish MouseJiggler/MouseJiggler.csproj -c Release -p:PublishProfile=standalone-x64
```

产物位于 `MouseJiggler/bin/Release/publish/<配置名>/`。

**macOS** 使用 Xcode 26 或更新版本的 Swift 编译器和 macOS SDK。首次构建用已有的代码签名身份替换下面的占位符。后续构建会尝试复用已安装应用或上次构建的身份。只做临时测试时可以显式指定 `-`。

```sh
swiftc macOS/Interval.swift macOS/tests/main.swift -o /tmp/mj-interval-tests
/tmp/mj-interval-tests
MOUSEJIGGLER_SIGNING_IDENTITY="<本机签名身份>" ./macOS/build-dmg.sh
```

产物位于 `macOS/build/`。仅构建应用可使用 `./macOS/build.sh`。正式公证分发还需要 Developer ID 签名和 Apple 公证。

## 一次发布两个平台

1. 在 **Actions → Desktop Release → Run workflow** 选择要构建的分支。若默认的 Mac 运行器长时间排队，可以取消该次运行，在 `macos_runner` 中改选 `macos-26-intel` 重试。两者均生成通用 DMG。首次试跑可留空 `tag`，在工作流产物中下载 `desktop-release`。
2. 发布前同步项目文件、应用信息和安装说明中的版本号。输入新的标签（如 `v3.2.0`）后运行，全部构建和校验通过才会创建 Release，附上四个 Windows ZIP、一个通用 DMG 和 `SHA256SUMS.txt`。
3. 也可从 GitHub 发布已有草稿，工作流会构建对应标签并上传同名附件。两种方式任选其一。

## 来源与许可

基于 [Arkane Systems Mouse Jiggler](https://github.com/arkane-systems/mousejiggler)。请遵守设备使用政策。本软件按原样提供，不附带担保。使用及分发受[修改版 Microsoft Public License](LICENSE) 约束，尤其请阅读第 4 节关于美国政府相关用途的限制。
