
![Logo](https://img.itch.zone/aW1nLzI3MzM3MTE4LnBuZw==/original/eYw0cd.png)





# VideoGameCapture (VGC) - The Flexible Alternative

VideoGameCapture (VGC) is a powerful alternative to the Elgato Game Capture Software, designed to work seamlessly with almost any capture card.

With VGC, you can display the video feed from your capture card directly on your monitor with minimal to no delay, ensuring a smooth and responsive gaming experience. Play your favorite games directly from your capture card!

Want to share your gameplay? Stream the VGC software on Discord to showcase your skills live to friends, or integrate it as a game capture source in OBS to enhance your streams effortlessly.

*This is my first project using Unity and C#. I like programming but I'm not an expert if you see stuff that can be improved please let me know!*

[Download](https://immernochnoah.itch.io/videogamecapture)

## Installation 🛠

- Download the latest Version of VGC from [Itch.io](https://immernochnoah.itch.io/videogamecapture)
- Open the .rar file and click on the VideoGameCapture.exe
- On first start, pick your capture card and its audio input in the welcome screen
- Have fun

### Windows installer 🪟

Releases can ship as a regular `VideoGameCapture-<version>-Setup.exe`, with a Start menu entry, optional desktop shortcut, uninstaller and in-place upgrades. No admin rights are needed. To build one from a Unity build, see [packaging/windows](packaging/windows/README.md).

### Linux (.deb) 🐧

You can turn the Linux build into an installable `.deb` package. Once it's installed, VGC shows up in your app menu with its icon. See [packaging/linux](packaging/linux/README.md).

## Features ✨

- **Low-latency mode** (default): no V-Sync wait and a single queued frame, so each capture frame hits the screen as soon as it arrives. Switch to *Smooth (V-Sync)* in Settings → Display if you see tearing.
- **Audio passthrough** with continuous drift correction, a live input level meter and adjustable delay (applied instantly, no restart).
- **Plug and play**: unplugging or replugging the capture card or its audio is detected and recovered automatically. A "No signal" screen shows when the console is off.
- **Picture controls**: limited/full range fix, brightness, contrast, saturation.
- **Scaling**: fit, fill, stretch, or integer (pixel-perfect) with smooth or sharp filtering, and an aspect override (auto, 16:9, 4:3).
- **Screenshots** at the card's full resolution without menus, saved to `Pictures/VideoGameCapture` without stalling the game.
- **Performance stats** overlay (F3): render fps, capture fps, the real negotiated format and the audio buffer.
- **Interface scale**: the menus and overlays follow your display's own scaling, and *Settings → Display → Interface scale* multiplies it from 0.75x to 2x if you want them smaller or larger. It applies at once, with no restart, and never touches the picture itself.
- Settings are saved automatically while you change them.

## Keyboard shortcuts ⌨️

| Key | Action |
|---|---|
| Esc | Open or close settings |
| F11 / F5 / double-click | Toggle fullscreen |
| F9 | Save screenshot |
| M | Mute / unmute |
| ↑ / ↓ / mouse wheel | Volume |
| Ctrl + R | Resync audio |
| F3 | Performance stats |

## Troubleshooting 🚧

- **Audio crackles:** raise *Audio delay* in Settings → Audio a little (40–80 ms works for most cards).
- **Grey blacks / washed-out picture:** Settings → Picture → Range conversion → *Limited → Full*.
- **"Couldn't open the capture device":** another app (OBS, Discord, a browser) is using the card. Close it and press *Try again*.

Settings live in the per-user data folder (Settings → About → *Open settings folder*):

- Windows: `%USERPROFILE%\AppData\LocalLow\ImmerNochNoah\VideoGameCapture\settings.json`
- Linux: `~/.config/unity3d/ImmerNochNoah/VideoGameCapture/settings.json`

Settings from versions before 0.1.0 (`Settings.json` next to the executable) are migrated automatically on first start.

## Building from source 🧱

1. Install **Unity 6000.3.30f1** (any Unity 6.3 LTS patch should work).
2. **FMOD for Unity 2.03** is committed under `Assets/Plugins/FMOD`, so there is nothing to download. The banks come from `FMOD_VGC/Build/Desktop`; run *VGC → Configure FMOD Banks* if the FMOD settings ever lose them.
3. Open `Assets/Scenes/Main.unity` and press Play.

Releases (Windows setup + Linux `.deb`) are built by GitHub Actions when a `v*` tag is pushed; see [packaging/RELEASING.md](packaging/RELEASING.md).

All of the app lives in `Assets/VGC`. The scene is empty: `AppBootstrap` creates the app on load, and `VgcApp` builds the video camera, its canvas, the UI Toolkit interface (`Assets/VGC/Resources/VGC/UI`) and the capture, audio and display services in code. Nothing is wired up in the scene, so the whole interface reviews as text.

## Requirements 📑

- Capture card should support 1920p+.
- Capture card support 60fps / 30fps.

## Libraries and Resources Used 📚

- [FMOD](https://www.fmod.com/) for audio capture and passthrough
- [Inter](https://rsms.me/inter/) and [JetBrains Mono](https://www.jetbrains.com/lp/mono/) for the interface and the stats overlay
- [Lucide](https://lucide.dev/) for the icons

Every component and its licence is listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
## Screenshots

*First run: pick the capture card and its audio input.*

![The first-run dialog, asking for a capture device and an audio input](docs/screenshots/first-run.png)

*Settings, Video: the device, the format asked of it, and how the picture is fitted to the window.*

![The settings window on the Video page](docs/screenshots/settings-video.png)

*Settings, Picture: range conversion for grey blacks, then brightness, contrast and saturation.*

![The settings window on the Picture page](docs/screenshots/settings-picture.png)

*No signal, shown when the card is connected but the console is off.*

![The no-signal screen](docs/screenshots/no-signal.png)

Licensed under GPLv3. If you use this code, you must keep it open and give credit.
