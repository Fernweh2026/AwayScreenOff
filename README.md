# AwayScreenOff（息屏工作）

一个面向 Windows 10 / 11 的轻量级单文件 C# 托盘工具：让你在**黑屏（甚至合上笔记本盖子）离开工位**时，仍可保持后台下载、AI Agent（Antigravity / DSH 等）或脚本任务在后台持续运行，同时**截断鼠标、键盘与一排 F 键触发**，防止放在桌面或包内误触/误操作。

无需 Visual Studio、无需安装第三方运行时、**无需管理员权限**，全部状态仅在内存中生效（合盖设置除外且退出自动恢复），重启电脑即自然恢复。

---

## 核心功能

- **系统防休眠与防现代待机冻结（Active Blackout 默认模式）**
  - 在支持现代待机（`S0ix` Connected Standby）的 Windows 笔记本上，传统 `SC_MONITORPOWER = 2` 硬件熄屏会直接触发系统进入 Modern Standby（Event 506）与 DRIPS/DAM 进程冻结。
  - **默认采用“黑屏保活（Active Blackout）”模式**：通过 `PowerCreateRequest`（`PowerRequestDisplayRequired` + `PowerRequestSystemRequired` + `PowerRequestExecutionRequired`）与 `SetThreadExecutionState`（`ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED`）每 30 秒续 assertion，使 Windows 保持在 Active 状态、绝不进入 `S0ix` DRIPS/DAM。
  - 针对所有显示器（`Screen.AllScreens`，支持 `DisplaySettingsChanged` 热插拔/分辨率变更自动同步）创建无边框纯黑 `#000000` 置顶遮罩窗口 `BlackoutForm`（带 `WS_EX_TOOLWINDOW` 与 `WS_EX_NOACTIVATE`，不抢占焦点、不出现在 `Alt+Tab`）并隐藏鼠标指针（`Cursor.Hide()`，退出时成对 `Cursor.Show()`）。
  - 通过 `root\WMI`（`WmiMonitorBrightness` / `WmiMonitorBrightnessMethods.WmiSetBrightness`）快照当前笔记本屏幕亮度并将背光调至 `0`（若为无 WMI 亮度的台式机/外接屏则优雅跳过），在正常退出、超时/低电量锁屏、挂起（`PBT_APMSUSPEND`）、主动锁屏或 `Dispose` 时自动恢复原始亮度（失败时回退 `WmiRevertToPolicyBrightness()`）。
  - 保活期间保持在 `Default` 桌面运行，不主动调用 `LockWorkStation()`（仅在 3 小时超时或低电量退出时自动锁屏），避免 `Winlogon` 控制台锁屏 `30s` 超时熄屏再次触发 `S0ix`。
- **可选传统硬件熄屏模式（`--hardware-off`）**
  - 如需物理关闭显示器（不依赖黑屏遮罩），可通过 `--hardware-off` 启动旧版行为：保持 `SystemRequired` + `ExecutionRequired` 并发送 `SC_MONITORPOWER = 2`，配合 `GUID_CONSOLE_DISPLAY_STATE` 自动防反亮与锁屏适配。注意：在仅支持 `S0ix` 的笔记本上，该模式会使系统进入现代待机并冻结后台 Agent。
- **合盖防休眠保护（可自动还原）**
  - 启动后立即读取当前电源方案的 `GUID_LIDACTION`（AC 与 DC），备份到本地 `lid_backup.txt` 后临时改为 `0`（合上盖子不采取任何操作），退出或挂起时自动恢复原设置。
- **全局键鼠与 F 键截断**
  - 启动后等待至少 `1.5` 秒缓冲并检测键鼠静默（连续 `1.5` 秒无操作，上限 `6` 秒）后再依次关闭蓝牙、激活电源保活与互斥锁、挂载低级钩子并进入黑屏/熄屏状态。
  - 挂载 `WH_KEYBOARD_LL` 与 `WH_MOUSE_LL` 低级钩子，拦截全部鼠标移动、点击、滚轮以及全部键盘按键（含 `F1`–`F24`、音量/媒体/睡眠/应用启动键、`Win` 键与修饰键组合）。
- **自动关闭蓝牙**
  - 通过 WinRT `Windows.Devices.Radios.Radio` API 关闭蓝牙射频（不影响 Wi-Fi 联网），减少外设误唤醒与功耗。
- **挂机完成微信实时推送联动（Antigravity & DSH）**
  - 严格在静默等待结束、正式进入挂机保活后获取独立内核互斥锁 `Local\AwayScreenOff_AwayActive_Mutex`，并以**无 BOM UTF-8（`UTF8Encoding(false)`）**原子写入 `away_active.json`（临时文件 + `MoveFileEx` 替换）；退出、挂起（`PBT_APMSUSPEND`）或异常 `Dispose` 时立即清理标记并释放该互斥锁，避免静默期内或睡眠后误触发推送。
- **安全边界保护**
  - **单实例互斥**：`Local\AwayScreenOff_SingleInstance_Mutex` 避免重复启动。
  - **最长运行时长限制**：默认连续保活最长 **3 小时**，超时后先关闭遮罩、恢复光标与屏幕亮度、解除键鼠截断、恢复合盖设置并释放保活请求，再锁定屏幕（`LockWorkStation`）。
  - **低电量保护**：未接电源且电量低于 **30%** 时拒绝启动或在运行中（每 30 秒检查一次）自动安全退出、恢复亮度并锁屏，避免耗尽电池。

---

## 唤醒与退出方式

1. **轻触键鼠查看状态 + 连按 3 次 `Esc` 退出（最快捷）**：
   - 黑屏静置期间全屏保持纯黑无字；轻触任意键或点击/较大幅度移动鼠标会在屏幕中央临时点亮明日方舟 PRTS 战术终端风格状态卡并微幅提亮背光 5 秒（展示已运行时长、当前时间与后台运行状态，无额外按键文字提示），5 秒后自动回暗；2.5 秒内连按 3 次 `Esc` 即可立刻退出黑屏、恢复原亮度与键鼠。
2. **`Ctrl + Alt + Del` 应急退出**：
   - 未锁屏时按下 `Ctrl+Alt+Del` 切换至安全桌面，`DesktopHelper` 确认未处于系统锁屏后会自动关闭黑屏遮罩、恢复光标与亮度、解除键鼠截断并恢复电源设置（按 `Esc` 返回桌面即可看到退出提示）。
2. **手动/意外锁屏解锁退出（`Win + L`）**：
   - 若通过 `Win + L` 进入锁屏界面，程序会立即卸载用户态钩子、关闭黑屏遮罩并恢复原始亮度（确保可看清锁屏密码/指纹界面），解锁登录（`SessionUnlock`）后自动结束保活。
3. **电源键**：
   - 若电源按钮策略为“睡眠”，按电源键触发 `PBT_APMSUSPEND`，程序会立即关闭遮罩、恢复光标与亮度、卸载钩子、清理 `away_active.json` 与 `AwayActive` 互斥锁、恢复合盖设置并释放保活；唤醒后（`PBT_APMRESUMESUSPEND` / `PBT_APMRESUMEAUTOMATIC`）自动收尾退出。
4. **重启电脑**：
   - 键鼠钩子、黑屏窗口与运行期互斥锁仅存在于进程内，重启后自然失效；若先前异常中断导致 `lid_backup.txt` 残留，可执行 `--restore-lid` 恢复。
5. **托盘右键菜单**：
   - 点击右下角托盘图标右键菜单 `立即结束保活并恢复正常睡眠`。

---

## 已知边界说明

- **为什么默认改用黑屏保活而不是 `SC_MONITORPOWER=2`**：在不支持传统 S3 睡眠的 Windows 现代待机（`S0ix`）笔记本上，物理关闭内置显示器会直接导致内核进入 `Modern Standby`（DRIPS / DAM），冻结 Go / Node / Electron 后台进程并在唤醒时造成网络流超时断开。黑屏遮罩 + WMI 背光调至 `0` 在保持屏幕几乎不可见的同时让操作系统维持 Active 运行态。
- **F 键硬件层说明**：所有经过 Windows 虚拟键码体系的 `F1`–`F24`、媒体键、音量键、睡眠键等均可被 `WH_KEYBOARD_LL` 截断；少数由笔记本主板 EC 固件在系统层以下直接处理的纯硬件组合键（如部分机型的原生键盘背光/亮度键）不经过 Windows 钩子层。
- **无管理员锁屏前提**：由于 Windows 安全桌面隔离机制，系统进入 `Winlogon` 锁屏界面后用户态钩子无法拦截键鼠，且锁屏 `VIDEOCONLOCK` 超时熄屏会触发现代待机；因此黑屏保活期间保持在 `Default` 桌面运行纯内存截断，仅在超时/低电量自动退出时触发系统锁屏。

---

## 构建与使用

### 环境要求
- Windows 10 / 11（x64）
- 系统自带 .NET Framework 4.x（默认使用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）
- PowerShell

### 一键编译

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

可选指定输出目录（脚本会自动生成 `AwayScreenOff.ico` 并编译出 `AwayScreenOff.exe`）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -OutDir "$env:LOCALAPPDATA\Programs\AwayScreenOff"
```

### 命令行参数

- 直接运行 `AwayScreenOff.exe`：启动默认**黑屏保活（Active Blackout）**模式（防 `S0ix` 休眠冻结，适合桌面 AI Agent 挂机）。
- `AwayScreenOff.exe --hardware-off`：启用旧版**硬件熄屏**模式（发送 `SC_MONITORPOWER = 2` 关闭显示器；在 `S0ix` 笔记本上会进入现代待机）。
- `AwayScreenOff.exe --check`：执行非侵入式自检并输出 `selfcheck.log`（检查单实例/Active 互斥锁、蓝牙状态、`Display/System/Execution` 电源请求、WMI 亮度读取支持、屏幕数量、当前电量、合盖设置读写、输入桌面及钩子挂载能力；不改动当前屏幕亮度）。
- `AwayScreenOff.exe --restore-lid`：若存在遗留的 `lid_backup.txt`，手动恢复合盖电源设置。

---

## 目录结构

- `AwayScreenOff.cs`：完整源码（单文件 WinForms + Win32 P/Invoke + WinRT Radio API）
- `build.ps1`：自动生成图标并调用 `csc.exe` 编译的 PowerShell 脚本
- `LICENSE`：MIT License
