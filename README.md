# AwayScreenOff（息屏工作）

面向 Windows 10 / 11（尤其是 `S0ix` 现代待机笔记本）的轻量级单文件息屏挂机与防误触工具——让本地 AI Agent、大文件下载或自动化脚本在黑屏（乃至合盖）离开工位时继续稳定跑完，并按预设时限自动回归深度待机。

<p align="center">
  <img src="assets/prts-demo.gif" alt="PRTS 战术终端风格触控状态卡与档位切换演示" width="680" />
</p>

- **真保活不冻结**：绕过 Windows `S0ix` 现代待机限制，黑屏 / 合盖也能让本地 AI Agent（如 Claude Code、DSH、Antigravity 等）、大文件下载与自动化脚本持续运行，到点后自动切入真待机省电。
- **纯内存防误触**：全局截断键鼠与顶部功能键（F 键），防止离开工位时宠物或桌面杂物误触打断任务。
- **极简免安装**：单文件 C# 源码透明可审计、无需管理员权限、退出或重启自动还原一切系统设置。

> [!WARNING]
> **安全与硬件使用边界（请务必阅读）**
> 1. **物理安全免责（防误触，不防人）**：本工具定位为**防休眠 + 防误触**。为绕过 `S0ix` 锁屏冻结机制，挂机维持期间系统处于**未锁屏的桌面状态**，**不具备防盗、防窥能力**。**仅建议在信任环境（个人房间、宿舍桌面、受控工位等）下使用**，切勿在图书馆、咖啡厅等开放公共场所替代系统锁屏。
> 2. **硬件散热警告（严禁放入包内运行）**：合盖维持期间系统仍处于 Active 活跃功耗状态，**请务必将笔记本平放在散热良好的桌面上，切勿在运行期间塞入密闭背包或内胆包**，以免风道堵塞导致严重过热或硬件损伤。

---

## 核心特性

- **定时黑屏维持 + 到点自动进真息屏冻结**
  - 启动后默认 **1.5 小时**维持时长（每次重新打开自动回到 `1.5h` 默认值，防止上次调长后忘改耗电）；
  - 维持期间黑屏省电、全速不断网运行；
  - 倒计时结束（或未插电且电量低于 **30%**）时，自动依次**关闭遮罩 → 恢复原始屏幕亮度与合盖策略 → 清理状态标记与互斥锁 → 锁定屏幕 → 立即触发系统待机（`S0ix` 挂起）**，交由操作系统自动冻结后台进程，回来时可用指纹正常解锁。
- **极暗静置 + 明日方舟 PRTS 触碰状态卡与右键切档**
  - 静置未操作时屏幕保持 **100% 纯黑无字**；
  - 轻触键盘或较大幅度滑动触控板/点击鼠标，会短暂点亮微弱背光并在居中弹出高分屏清晰渲染的 **PRTS 终端风格卡片**（展示**已运行时长**、**当前时间**与**当前维持档位及剩余倒计时**），5 秒无操作自动熄回纯黑；
  - 状态卡点亮后，**鼠标右键点击**即可在 **`0.5h → 1h → 1.5h → 2h → 2.5h → 3h`** 之间循环切换本轮维持时长（亦可右键托盘菜单选择或使用 `--hours` 参数指定）。
- **全局键鼠误触截断与智能启停**
  - 启动后先等待键盘与鼠标连续静默（`1.5s` 缓冲 / 最长 `6s` 等待），再关闭蓝牙（不影响 Wi-Fi 联网）、挂载全局拦截钩子并进入黑屏；
  - 拦截全部鼠标操作及键盘按键（含 `F1`–`F24`、媒体键、音量/睡眠键、`Win` 键与组合键）。
- **合盖不中断（退出自动还原）**
  - 启动时备份并临时接管电源方案的合盖行为为“不采取任何操作”，在正常退出、超时/低电量休眠或手动挂起时立即还原原始合盖设置。
- **通用挂机状态接口**
  - 严格在进入黑屏挂机状态后持有内核互斥锁 `Local\AwayScreenOff_AwayActive_Mutex` 并在程序目录原子写入无 BOM JSON 文件 `away_active.json`（含 `pid`、`startedUtc`、`mode` 等字段），退出或进入系统挂起时立即释放并清理。外部自动化脚本、Hook 或任务通知工具可直接监听该状态接口实现挂机期专属联动。

<details>
<summary>技术原理与底层实现细节（点击展开）</summary>

1. **为什么默认采用黑屏遮罩而不是直接关闭显示器（`SC_MONITORPOWER = 2`）**：
   - 在仅支持现代待机（`S0ix` Connected Standby）的 Windows 10/11 笔记本上，向桌面句柄发送 `SC_MONITORPOWER = 2` 物理关闭面板会直接触发内核进入 Modern Standby（`Kernel-Power Event 506`）与 DRIPS / DAM 进程冻结，即便持有多项后台电源请求，Go / Node / Electron 类进程仍会被系统挂起并在唤醒后出现网络流超时。
   - 本工具在维持阶段改用 `PowerCreateRequest`（`PowerRequestDisplayRequired` + `PowerRequestSystemRequired` + `PowerRequestExecutionRequired`）与 `SetThreadExecutionState`（`ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED`）每 30 秒续期，使系统稳在 Active 态；同时通过 `root\WMI`（`WmiMonitorBrightness` / `WmiMonitorBrightnessMethods.WmiSetBrightness`）快照并把面板背光调至 `0`，覆盖全屏纯黑置顶窗口 `BlackoutForm`（带 `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` 与 `Cursor.Hide()`）。
   - 维持计时器到期或触发低电量保护时，先还原原始 WMI 亮度与 `GUID_LIDACTION`（通过 `PowerWriteACValueIndex` / `PowerWriteDCValueIndex`），卸载低级钩子并释放电源请求，随后调用 `LockWorkStation()` 并调用 `powrprof.dll!SetSuspendState(false, false, false)`（失败时回退 `SC_MONITORPOWER = 2`）切换进真正的系统待机冻结态。
2. **原子状态与并发安全**：
   - 使用 UTF-8 无 BOM 编码（`UTF8Encoding(false)`）先写入临时文件再调用 `MoveFileEx(..., MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH)` 原子替换 `away_active.json`，配合 `Local\AwayScreenOff_AwayActive_Mutex` 与 `Local\AwayScreenOff_SingleInstance_Mutex` 避免跨语言工具读取竞态。
3. **高分屏与安全异步退出**：
   - 入口声明 `SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)`（回退 `SetProcessDPIAware`），按显示器的真实 DPI 做 1:1 矢量尺度绘制；
   - `WH_KEYBOARD_LL` / `WH_MOUSE_LL` 回调中识别 2.5 秒内连按 3 次 `Esc`（过滤按住连发）与触控唤醒，所有窗口清理与 WMI 亮度恢复通过 `BeginInvoke` 异步投递至消息队列，避免钩子输入同步期调用 COM 代理失败；
   - 通过 WinRT `Windows.Devices.Radios.Radio` 异步关闭蓝牙射频，支持 `--hardware-off` 保留传统硬件熄屏模式。

</details>

---

## 唤醒与退出方式

1. **轻触查看 / 右键切档 + 连按 3 次 `Esc` 退出（最常用）**：
   - 黑屏期间轻触任意键或较大幅度滑动触控板可在居中弹出 PRTS 状态卡 5 秒；
   - 状态卡亮着时**鼠标右键点击**，可循环切换 `0.5h / 1h / 1.5h / 2h / 2.5h / 3h` 维持时长；
   - 在 2.5 秒内**连续按下 3 次 `Esc` 键**，立刻退出黑屏并恢复原亮度、键鼠与系统睡眠策略。
2. **`Ctrl + Alt + Del` 应急退出**：
   - 切换至安全桌面后，工具检测到非锁屏桌面切换会自动关闭遮罩、还原亮度与设置并退出（按 `Esc` 返回桌面即可）。
3. **手动锁屏解锁退出（`Win + L`）**：
   - 按 `Win + L` 进入系统锁屏后，工具立即卸载钩子、关闭黑屏遮罩并还原亮度；解锁登录后自动收尾退出。
4. **短按电源键**：
   - 若系统电源按钮策略为睡眠，按下进入 `PBT_APMSUSPEND` 时程序立即清理遮罩、还原亮度/合盖策略并释放保活请求，唤醒后自动退出。
5. **重启电脑**：
   - 钩子、纯黑遮罩与互斥锁仅驻留内存，重启即清零；若意外断电遗留了 `lid_backup.txt`，可执行 `AwayScreenOff.exe --restore-lid` 手动恢复合盖设置。
6. **托盘右键菜单**：
   - 在未进入拦截或缓冲期时，可右键右下角托盘图标切换“维持时长”子菜单，或点击`立即结束维持并恢复正常`。

---

## 已知边界说明

- **UIPI 权限隔离限制**：由于程序以普通用户权限运行，受 Windows 用户界面特权隔离（UIPI）限制，面对以**管理员身份运行的窗口**或弹出的 UAC 提权对话框时，低级键鼠钩子与置顶黑屏遮罩可能会失效。
- **F 键硬件层限制**：所有经过 Windows 虚拟键码体系的 `F1`–`F24`、媒体键、音量键、睡眠键等均可被拦截；少数由笔记本主板 EC 固件在系统层以下直接处理的纯硬件组合键（如部分机型的原生键盘背光调节键）不经过系统钩子层。
- **无显示器亮度接口机型**：无 WMI 亮度调节支持的台式机或外接显示器会自动跳过背光调节，仅通过全黑遮罩与防休眠保活运行。

---

## 下载与构建使用

### 方式一：直接下载预编译版本（GitHub Releases）

非开发用户可直接前往 [GitHub Releases](https://github.com/Fernweh2026/AwayScreenOff/releases) 下载最新打包的 `AwayScreenOff.exe`，并核对页面附带的 `SHA256` 校验值，双击即可运行（建议为桌面快捷方式单独放置）。

> [!NOTE]
> **关于杀毒软件误报说明**
> 由于本程序包含全局底层键鼠钩子（`WH_KEYBOARD_LL` / `WH_MOUSE_LL`）与全屏置顶遮罩，且开源工具未购买商业代码签名证书，直接下载 `.exe` **极易触发 Windows Defender 或第三方杀软误报拦截**。若介意此提示，强烈建议采用下方「方式二」自行审计源码后本地编译。

### 方式二：本地源码编译（推荐给极客 / 避免杀软拦截）

**环境要求**：Windows 10 / 11（x64）、系统内置 .NET Framework 4.x（默认调用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）、PowerShell。

```powershell
# 直接在当前目录生成图标并编译 AwayScreenOff.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1

# 或直接编译部署到指定本地程序目录
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -OutDir "$env:LOCALAPPDATA\Programs\AwayScreenOff"
```

### 命令行参数

- `AwayScreenOff.exe`：启动默认黑屏维持模式（默认 `1.5` 小时，结束后自动锁屏并进入真待机）。
- `AwayScreenOff.exe --hours 2.5`：以指定初始维持小时数启动（例如 `0.5`、`2`、`2.5`、`3`）。
- `AwayScreenOff.exe --hardware-off`：使用旧版硬件熄屏模式（发送 `SC_MONITORPOWER = 2` 关闭显示器；在 `S0ix` 笔记本上会直接进入现代待机）。
- `AwayScreenOff.exe --check`：执行非侵入式环境自检并写入 `selfcheck.log`（检查互斥锁、蓝牙/Wi-Fi 状态、电源请求、WMI 亮度、屏幕数、电量、合盖策略读写及钩子挂载能力，不修改当前屏幕亮度）。
- `AwayScreenOff.exe --restore-lid`：手动根据残留的 `lid_backup.txt` 还原合盖电源策略。

---

## 目录结构

- `AwayScreenOff.cs`：完整源码（单文件 WinForms + GDI+ + Win32 P/Invoke + WinRT Radio API）
- `build.ps1`：自动生成图标并调用 `csc.exe` 编译的 PowerShell 脚本
- `assets/`：README 演示图片与动图资源
- `LICENSE`：MIT License
