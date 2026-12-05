# AwayScreenOff（息屏工作）

一个面向 Windows 10 / 11 的轻量级单文件 C# 托盘工具：让你在**关闭屏幕、甚至合上笔记本盖子**时，仍可保持后台下载、AI Agent 或脚本任务持续运行，同时**截断鼠标、键盘与一排 F 键触发**，防止放在桌面或包内误触亮屏/误操作。

无需 Visual Studio、无需安装第三方运行时、**无需管理员权限**，全部状态仅在内存中生效，重启电脑即自然恢复。

---

## 核心功能

- **系统保活（不休眠）**
  - 通过 `PowerCreateRequest`（`PowerRequestSystemRequired` + `PowerRequestExecutionRequired`）与 `SetThreadExecutionState`（`ES_CONTINUOUS | ES_SYSTEM_REQUIRED`）维持系统与后台任务唤醒（每 30 秒续 assertion）。
- **合盖防休眠保护（可自动还原）**
  - 启动后立即读取当前电源方案的 `GUID_LIDACTION`（AC 与 DC），备份到本地 `lid_backup.txt` 后临时改为 `0`（合上盖子不采取任何操作），退出时自动恢复原设置。
- **息屏与防反亮机制**
  - 等待 `1.5` 秒启动缓冲期后发送 `SC_MONITORPOWER = 2` 关闭显示器。
  - 注册 `GUID_CONSOLE_DISPLAY_STATE` 电源状态通知：如果在工作期间屏幕因硬件或残留信号意外变为点亮/变暗（非 `0`），在 `250ms` 防抖（冷却 `1200ms`）后自动再次压灭屏幕。
- **全局键鼠与 F 键截断（无遮罩、纯内存钩子）**
  - 挂载 `WH_KEYBOARD_LL` 与 `WH_MOUSE_LL` 低级钩子，拦截全部鼠标移动、点击、滚轮以及全部键盘按键（含 `F1`–`F24`、音量/媒体/睡眠/应用启动键、`Win` 键与修饰键组合）。
  - 不创建全黑遮罩窗口，也不修改设备管理器或驱动配置。
- **自动关闭蓝牙**
  - 通过 WinRT `Windows.Devices.Radios.Radio` API 关闭蓝牙射频（不影响 Wi-Fi 联网），减少外设误唤醒与功耗。
- **安全边界保护**
  - **单实例互斥**：避免重复启动。
  - **最长运行时长限制**：默认连续保活最长 **3 小时**，超时后自动解除键鼠截断、恢复合盖设置、释放保活请求并锁定屏幕（`LockWorkStation`）。
  - **低电量保护**：未接电源且电量低于 **30%** 时拒绝启动或在运行中（每 30 秒检查一次）自动安全退出并锁屏，避免耗尽电池。

---

## 唤醒与退出方式

1. **电源键**（当电源按钮策略为“睡眠”时）：
   - 按一次电源键触发系统进入睡眠（`PBT_APMSUSPEND`），程序会立即卸载键鼠钩子、恢复合盖设置并释放保活请求；
   - 再按一次电源键唤醒系统（`PBT_APMRESUMESUSPEND` / `PBT_APMRESUMEAUTOMATIC`）即可弹出结束提示并正常使用。
2. **`Ctrl + Alt + Del` 应急退出**：
   - Windows 内核不允许用户态程序拦截 `Ctrl+Alt+Del`。`DesktopHelper` 与 `SessionSwitch` 检测到桌面从 `Default` 切换至安全桌面/锁屏界面后，会自动解除键鼠截断并恢复电源设置，即使电源键异常也无需强行关机。
3. **重启电脑**：
   - 所有键鼠截断钩子仅存在于进程内存中，重启后自然失效；若先前异常中断导致 `lid_backup.txt` 残留，可执行 `--restore-lid` 恢复。
4. **托盘右键菜单**：
   - 在特殊可操作状态下右键托盘图标，点击 `立即结束保活并恢复正常睡眠`。

---

## 已知边界说明

- **F 键硬件层说明**：所有经过 Windows 虚拟键码体系的 `F1`–`F24`、媒体键、音量键、睡眠键等均可被 `WH_KEYBOARD_LL` 截断；少数由笔记本主板 EC 固件在系统层以下直接处理的纯硬件组合键（如部分机型的原生亮度调节或键盘背光开关）不经过 Windows 钩子层，但若其导致屏幕亮起，屏幕状态监听仍会自动重新熄屏。
- **无管理员锁屏前提**：由于 Windows 安全桌面隔离机制，系统进入 `Winlogon` 锁屏界面后用户态钩子无法再拦截键鼠，因此息屏工作期间保持在 `Default` 桌面运行纯内存截断，仅在超时/低电量自动退出时触发系统锁屏。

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

- 直接运行 `AwayScreenOff.exe`：启动“息屏工作”模式（建议固定到桌面快捷方式或任务栏）。
- `AwayScreenOff.exe --check`：执行非侵入式自检并输出 `selfcheck.log`（检查互斥锁、蓝牙状态、电源请求、当前电量、合盖设置读写、输入桌面及钩子挂载能力）。
- `AwayScreenOff.exe --restore-lid`：若存在遗留的 `lid_backup.txt`，手动恢复合盖电源设置。

---

## 目录结构

- `AwayScreenOff.cs`：完整源码（单文件 WinForms + Win32 P/Invoke + WinRT Radio API）
- `build.ps1`：自动生成图标并调用 `csc.exe` 编译的 PowerShell 脚本
- `LICENSE`：MIT License
