# Windows installer

Turns a Unity "Windows x86_64" build of VideoGameCapture into a normal setup program (`VideoGameCapture-<version>-Setup.exe`):

- Installs per user by default with no admin prompt; the user can choose "install for all users" instead
- Adds a Start menu entry and an optional desktop shortcut
- Shows up in *Settings → Apps* with an uninstaller
- Upgrades in place: running a newer setup replaces the old version and closes VGC if it's open
- Leaves out Unity's `*_DoNotShip` debug folders
- English and German setup wizard

Settings (`%USERPROFILE%\AppData\LocalLow\ImmerNochNoah\VideoGameCapture`) and screenshots (`Pictures\VideoGameCapture`) aren't touched by install, upgrade or uninstall.

## Build

Requirements: [Inno Setup 6.3+](https://jrsoftware.org/isinfo.php).

```powershell
winget install JRSoftware.InnoSetup
```

1. In Unity: *File → Build Settings → Windows, x86_64 → Build* into an empty folder.
2. Run:

```powershell
.\packaging\windows\build-installer.ps1 -BuildDir C:\Builds\VideoGameCapture
```

The setup is written to `packaging\windows\dist\`. The version comes from `bundleVersion` in `ProjectSettings/ProjectSettings.asset` (pass `-Version 1.2.3` to override). The icon is generated from `Assets/Capture/Images/newVGC.png`.

Silent install (for scripts): `VideoGameCapture-<version>-Setup.exe /VERYSILENT /SUPPRESSMSGBOXES`.
