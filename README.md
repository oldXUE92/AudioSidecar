# Sidecar

> 让坐在你旁边的人，也能听见。

Sidecar 是一个轻量级的 Windows 音频工具。它的名字取自摩托车旁的「挎斗/边车」——那个坐在你旁边的座位。装上它，你戴耳机玩游戏、语音交流时，旁边的人（通过音箱）不再「独自无声」。

## 功能

- **设备快切**：勾选几个输出设备、设置一个全局热键（默认 `Alt+L`），按下即在所选设备间循环切换默认输出。
- **声音镜像**（已实现）：耳机保持系统默认设备、直连零延迟；软件只在旁边「旁路」复制一份，转送给一个或多个音箱/设备（如光纤 S/PDIF）。支持多目标、每路音量、延迟档位（最快/平衡/最稳）、镜像开关热键；自动暂停/源跟随在后续版本完善。
  - 镜像开关也有独立热键，并可在 UI 里选择镜像到哪个设备。
  - **自动暂停规则**：当默认输出被切到「镜像目标设备」本身时，镜像自动暂停（避免自激）；切回耳机时自动恢复。开关意图与运行状态分离，恢复无需手动重开。

## 为什么耳机零延迟

耳机始终是系统的默认输出设备，游戏/语音**直接**渲染到耳机；Sidecar 不在耳机的播放链路上。镜像只通过 WASAPI 的「loopback 旁路」读取一份副本转给音箱，所以：

- 耳机路径新增延迟 = **0ms**；
- 音箱路径约 10–30ms（对「旁边的人听」无影响）。

## 构建

无需安装任何 SDK。用 Windows 自带的 .NET Framework 4.x 编译器即可：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

产物：
- `dist\Sidecar.exe` —— 主程序（GUI，托盘常驻）
- `dist\verify.exe` —— 命令行自检工具（列出所有输出设备与当前默认设备）
- `dist\verify_mirror.exe` —— 镜像引擎自检（`verify_mirror.exe <目标设备ID>`，运行 3 秒验证 捕获→渲染 链路）

运行自检：

```powershell
.\dist\verify.exe
```

## 使用

1. 首次启动会打开设置窗口；之后常驻系统托盘。
2. 勾选你想循环切换的输出设备，设置热键（点「按键」框再按下目标键，然后「应用」）。
3. 按热键即循环切换默认输出；托盘菜单也可「立即切换」。
4. 可勾选「开机自动启动」。

## 技术说明

- 语言：C#（.NET Framework 4.8，WinForms），编译产物仅几十 KB，无第三方依赖。
- 设备枚举/切换：WASAPI `IMMDeviceEnumerator` + 未公开接口 `IPolicyConfig::SetDefaultEndpoint`（与 DefaultAudioChanger、SoundSwitch 同款技术，全部自写实现）。
- 全局热键：`RegisterHotKey`。

## 状态与路线图

- [x] M0 设备枚举 + 默认设备切换 + 全局热键 + 托盘 + 设置
- [x] M1 WASAPI loopback 捕获 + 单目标渲染（镜像到音箱）
- [x] M2 多目标 + 每路音量 + 延迟档位 + 目标热插拔重连 + 镜像热键
- [ ] M3 源设备变化跟随 + 完整自动暂停/恢复 + UI 打磨

## 许可证

[MIT](LICENSE)

灵感与参考（未复制代码）：[DefaultAudioChanger](https://github.com/sgiurgiu/DefaultAudioChanger)、[SoundSwitch](https://github.com/Belphemur/SoundSwitch)、[SoundShare](https://github.com/namnguyenit/SoundShare)。
