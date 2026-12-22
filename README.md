# Sidecar

> So the person sitting next to you isn't left in silence.

Sidecar is a lightweight Windows audio tool. The name comes from the sidecar attached to a motorcycle — the seat next to the rider. With it, while you wear headphones to game or chat, the person next to you can hear everything through the speakers.

## Features

- **Quick device switching**: check several output devices, set one global hotkey (default `Alt+L`), and press it to cycle the default output among the selected devices.
- **Sound mirroring**: your headphones stay the system default device with zero added latency; Sidecar simply "taps" a copy and forwards it to one or more speakers/devices (e.g. optical S/PDIF).
  - Supports **multiple targets** at once, **volume**, and **latency presets** (fastest / balanced / stable).
  - **Mirror toggle hotkey** (default `Alt+M`).
  - **Auto pause/resume**: when the default output is switched to the mirror target device itself, mirroring pauses automatically (to avoid feedback); switch back and it resumes. The mirror source also follows the default device automatically.
- **Bilingual UI**: switch between 中文 and English right inside the app.

## Why zero latency for headphones

Your headphones are always the system default output device — games/voice render **directly** to them; Sidecar is not in the headphone path. Mirroring only reads a copy through WASAPI loopback and forwards it to the speakers, so:

- Headphone path added latency = **0ms**;
- Speaker path ≈ 20–120ms (irrelevant for a person listening next to you; adjustable in settings).

## Download & install

1. Go to the [Releases](https://github.com/oldXUE92/Sidecar/releases) page and download the latest `Sidecar.exe` (or the `.zip`).
2. Put it anywhere and double-click to run. **No installation** and no extra runtime needed (Windows 10/11 ships with .NET Framework 4.8).
3. Settings are saved as `settings.ini` next to the exe (portable).

> On first run, Windows SmartScreen may show an "unknown publisher" warning — click **More info → Run anyway**.

## Usage

1. Open the app and check the output devices you want to cycle through under "Devices to cycle through".
2. Under "Sound mirror", check the device(s) to mirror to (e.g. your optical speakers) and click "Enable mirror".
3. Press `Alt+L` to cycle the default output, and `Alt+M` to toggle mirroring.
4. Hotkeys keep working globally while the window is minimized.

## Technical notes

- Language: C# (.NET Framework 4.8, WinForms), a single ~tens-of-KB exe, no third-party dependencies.
- Device enumeration/switching: WASAPI `IMMDeviceEnumerator` + the undocumented `IPolicyConfig::SetDefaultEndpoint` (same technique as DefaultAudioChanger and SoundSwitch, written from scratch).
- Mirroring: WASAPI loopback capture → float conversion/resampling → ring buffer (clock-drift safety) → render to target devices.
- Global hotkeys: `RegisterHotKey`.

## License

[MIT](LICENSE)

Inspiration (no code copied): [DefaultAudioChanger](https://github.com/sgiurgiu/DefaultAudioChanger), [SoundSwitch](https://github.com/Belphemur/SoundSwitch).
