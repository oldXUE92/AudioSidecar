# AudioSidecar

> 让坐在你旁边的人，也能听见。
>
> So the person sitting next to you isn't left in silence.

AudioSidecar 是一个轻量级的 Windows 音频工具，最大的特点是**可以同时在多个音频输出设备上播放同一份音频**——选择多个输出设备（例如耳机 + 光纤音箱），让声音同时送往它们。名字取自摩托车旁的「挎斗」——那个坐在你旁边的座位。你用耳机玩游戏、语音交流时，旁边的人也能通过音箱听见。

AudioSidecar is a lightweight Windows audio tool whose key feature is that it can **play audio through multiple audio output devices at the same time** — pick several outputs (e.g. headphones + optical speakers) and the same sound goes to all of them at once. The name comes from a motorcycle's sidecar — the seat right beside the rider. While you game or chat on headphones, the person next to you hears the same sound through speakers.

## 功能 / Features

中文：

- **设备快切**：勾选几个输出设备、设置一个全局热键（默认 `Alt+L`），按下即在所选设备间循环切换默认输出。
- **声音镜像**：耳机保持系统默认设备、直连零延迟；AudioSidecar 只在旁边「旁路」复制一份，转送给一个或多个音箱/设备（如光纤 S/PDIF）。
  - 支持**多目标**同时镜像、**音量**、**延迟档位**（最快/平衡/最稳）。
  - **镜像开关热键**（默认 `Alt+M`）。
  - **默认设备跳过**：默认输出设备永远不会接收镜像音频（即使它也被勾选为镜像目标）；镜像会继续发往其他目标，切换默认设备时镜像源也会自动跟随。
- **双语界面**：可在应用内随时切换中文 / English。
- **浅/深主题 + 新界面**：可跟随 Windows 自动切换主题，也可手动选择浅色或深色（选择会被记住）。

English:

- **Quick device switching**: check several output devices, set one global hotkey (default `Alt+L`), and press it to cycle the default output among the selected devices.
- **Sound mirroring**: your headphones stay the system default device with zero added latency; AudioSidecar simply "taps" a copy and forwards it to one or more speakers/devices (e.g. optical S/PDIF).
  - Supports **multiple targets** at once, **volume**, and **latency presets** (fastest / balanced / stable).
  - **Mirror toggle hotkey** (default `Alt+M`).
  - **The default device is skipped**: the default output never receives mirrored audio (even if it is also checked as a mirror target); mirroring keeps playing to the other targets, and the mirror source follows the default device automatically.
- **Bilingual UI**: switch between 中文 and English right inside the app.
- **Light/dark theme + new UI**: follows the Windows theme automatically, or pick light/dark manually (the choice is remembered).

## 为什么耳机零延迟 / Why zero latency for headphones

耳机始终是系统的默认输出设备，游戏/语音**直接**渲染到耳机；AudioSidecar 不在耳机的播放链路上。镜像只通过 WASAPI 的「loopback 旁路」读取一份副本转给音箱，所以：

Your headphones are always the system default output device — games/voice render **directly** to them; AudioSidecar is not in the headphone path. Mirroring only reads a copy through WASAPI loopback and forwards it to the speakers, so:

- 耳机路径新增延迟 = **0ms**；音箱路径约 20–120ms（对「旁边的人听」无影响，可在设置里调）。
- Headphone path added latency = **0ms**; speaker path ≈ 20–120ms (irrelevant for a person listening next to you; adjustable in settings).

## 下载与安装 / Download & install

中文：

1. 到本仓库的 [Releases](https://github.com/oldXUE92/AudioSidecar/releases) 页面，下载最新版的 `AudioSidecar.exe`（或 `.zip` 压缩包）。
2. 解压/放到任意目录，双击运行即可。**无需安装**，无需额外运行时（Windows 10/11 自带 .NET Framework 4.8）。
3. 设置会以 `settings.ini` 形式保存在 exe 同目录（便携式）。

English:

1. Go to the [Releases](https://github.com/oldXUE92/AudioSidecar/releases) page and download the latest `AudioSidecar.exe` (or the `.zip`).
2. Put it anywhere and double-click to run. **No installation** and no extra runtime needed (Windows 10/11 ships with .NET Framework 4.8).
3. Settings are saved as `settings.ini` next to the exe (portable).

> 首次运行时 Windows SmartScreen 可能提示「未知发布者」，点「**更多信息 → 仍要运行**」即可。（代码签名计划见 [docs/SIGNING.md](docs/SIGNING.md)）
>
> On first run, Windows SmartScreen may show an "unknown publisher" warning — click **More info → Run anyway**. (Code-signing plan: [docs/SIGNING.md](docs/SIGNING.md))

## 使用 / Usage

中文：

1. 打开后，在「热键循环切换的设备」里勾选你想循环的输出设备；
2. 在「声音镜像」里勾选要镜像到的设备（比如你的光纤音箱），点「启用镜像」；
3. 按 `Alt+L` 循环切换默认输出，按 `Alt+M` 开关镜像；
4. 热键在窗口最小化时依然全局生效。

English:

1. Open the app and check the output devices you want to cycle through under "Devices to cycle through".
2. Under "Sound mirror", check the device(s) to mirror to (e.g. your optical speakers) and click "Enable mirror".
3. Press `Alt+L` to cycle the default output, and `Alt+M` to toggle mirroring.
4. Hotkeys keep working globally while the window is minimized.

## 技术说明 / Technical notes

- 语言：C#（.NET Framework 4.8，WinForms），单 exe 约几十 KB，无第三方依赖。
- 设备枚举/切换：WASAPI `IMMDeviceEnumerator` + 未公开接口 `IPolicyConfig::SetDefaultEndpoint`（与 DefaultAudioChanger、SoundSwitch 同款技术，全部自写实现）。
- 镜像：WASAPI loopback 采集 → 浮点转换/重采样 → 环形缓冲（时钟漂移兜底）→ 渲染到目标设备。
- 全局热键：`RegisterHotKey`。

- Language: C# (.NET Framework 4.8, WinForms), a single ~tens-of-KB exe, no third-party dependencies.
- Device enumeration/switching: WASAPI `IMMDeviceEnumerator` + the undocumented `IPolicyConfig::SetDefaultEndpoint` (same technique as DefaultAudioChanger and SoundSwitch, written from scratch).
- Mirroring: WASAPI loopback capture → float conversion/resampling → ring buffer (clock-drift safety) → render to target devices.
- Global hotkeys: `RegisterHotKey`.

## 许可证 / License

[MIT](LICENSE)

灵感与参考（未复制代码）/ Inspiration (no code copied): [DefaultAudioChanger](https://github.com/sgiurgiu/DefaultAudioChanger)、[SoundSwitch](https://github.com/Belphemur/SoundSwitch)。
