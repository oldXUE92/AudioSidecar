# Sidecar

> 让坐在你旁边的人，也能听见。

Sidecar 是一个轻量级的 Windows 音频工具。名字取自摩托车旁的「挎斗」——那个坐在你旁边的座位。装上它，你戴耳机玩游戏、语音交流时，旁边的人（通过音箱）不再「独自无声」。

## 功能

- **设备快切**：勾选几个输出设备、设置一个全局热键（默认 `Alt+L`），按下即在所选设备间循环切换默认输出。
- **声音镜像**：耳机保持系统默认设备、直连零延迟；Sidecar 只在旁边「旁路」复制一份，转送给一个或多个音箱/设备（如光纤 S/PDIF）。
  - 支持**多目标**同时镜像、**音量**、**延迟档位**（最快/平衡/最稳）。
  - **镜像开关热键**（默认 `Alt+M`）。
  - **自动暂停/恢复**：当默认输出被切到「镜像目标设备」本身时，镜像自动暂停（避免自激）；切回其他设备时自动恢复。切换默认设备时镜像源也会自动跟随。

## 为什么耳机零延迟

耳机始终是系统的默认输出设备，游戏/语音**直接**渲染到耳机；Sidecar 不在耳机的播放链路上。镜像只通过 WASAPI 的「loopback 旁路」读取一份副本转给音箱，所以：

- 耳机路径新增延迟 = **0ms**；
- 音箱路径约 20–120ms（对「旁边的人听」无影响，可在设置里调）。

## 下载与安装

1. 到本仓库的 [Releases](https://github.com/oldXUE92/Sidecar/releases) 页面，下载最新版的 `Sidecar.exe`（或 `.zip` 压缩包）。
2. 解压/放到任意目录，双击运行即可。**无需安装**，无需额外运行时（Windows 10/11 自带 .NET Framework 4.8）。
3. 设置会以 `settings.ini` 形式保存在 exe 同目录（便携式）。

> 首次运行时 Windows SmartScreen 可能提示「未知发布者」，点「**更多信息 → 仍要运行**」即可。这是因为当前版本尚未做代码签名（见下文「代码签名」）。

## 使用

1. 打开后，在「热键循环切换的设备」里勾选你想循环的输出设备；
2. 在「声音镜像」里勾选要镜像到的设备（比如你的光纤音箱），点「启用镜像」；
3. 按 `Alt+L` 循环切换默认输出，按 `Alt+M` 开关镜像；
4. 热键在窗口最小化时依然全局生效。

## 从源码构建

无需安装任何 SDK，用 Windows 自带的 .NET Framework 4.x 编译器即可：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

产物在 `dist\` 目录：`Sidecar.exe`（主程序）、`verify.exe` / `verify_mirror.exe`（命令行自检工具）。

## 代码签名

当前发布版**未签名**，所以 SmartScreen 会提示「未知发布者」。彻底消除该提示需要一张**代码签名证书**（受信任 CA 签发，约一两百美元/年）。仓库已内置签名流程：拿到证书后按 [.github/workflows/release.yml](.github/workflows/release.yml) 里的说明配置两个 Secret，之后每次发布都会自动签名。

## 技术说明

- 语言：C#（.NET Framework 4.8，WinForms），单 exe 约几十 KB，无第三方依赖。
- 设备枚举/切换：WASAPI `IMMDeviceEnumerator` + 未公开接口 `IPolicyConfig::SetDefaultEndpoint`（与 DefaultAudioChanger、SoundSwitch 同款技术，全部自写实现）。
- 镜像：WASAPI loopback 采集 → 浮点转换/重采样 → 环形缓冲（时钟漂移兜底）→ 渲染到目标设备。
- 全局热键：`RegisterHotKey`。

## 许可证

[MIT](LICENSE)

灵感与参考（未复制代码）：[DefaultAudioChanger](https://github.com/sgiurgiu/DefaultAudioChanger)、[SoundSwitch](https://github.com/Belphemur/SoundSwitch)。
