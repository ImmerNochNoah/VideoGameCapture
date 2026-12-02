# Linux .deb packaging

Turns a Unity "Linux x86_64" build of VideoGameCapture into a `.deb` that installs like a normal app:

- Shows up in the app menu / app grid with the VGC icon, so you don't need a terminal to start it
- The dock / taskbar shows the VGC icon instead of a generic gear (the window class is set to `videogamecapture`)
- The game files go in `/opt/videogamecapture`, and `videogamecapture` is added to your `PATH`
- Settings are saved per user in `~/.config/unity3d/ImmerNochNoah/VideoGameCapture/settings.json`. Settings from versions before 0.1.0 (`~/.local/share/videogamecapture/Settings.json`) are migrated automatically
- Screenshots are saved to `~/Pictures/VideoGameCapture`. Right-click the app icon and choose **Open Screenshots Folder** to open it
- Leaves out Unity's `*_DoNotShip` debug folder and compresses with xz (about 25 MB instead of 107 MB)

## Build

Requirements: `dpkg-deb` and Python 3 with Pillow (`sudo apt install python3-pil`).

```bash
packaging/linux/build-deb.sh ~/Downloads/VideoGameCapture0.0.14LinuxTestBuild
```

The `.deb` is written to `packaging/linux/dist/`. The script reads the version from the build's
`*_Data/app.info` file. Run `build-deb.sh --help` to see the other options: version, icon and output folder.

## Install / uninstall

```bash
sudo apt install ./packaging/linux/dist/videogamecapture_0.0.14-1_amd64.deb
```

```bash
sudo apt remove videogamecapture
```

Removing the package keeps your settings in `~/.config/unity3d/ImmerNochNoah/VideoGameCapture`.

If you used the portable build before, copy your old settings over and VGC migrates them on the next start:

```bash
mkdir -p ~/.local/share/videogamecapture && cp /path/to/old/VGC/Settings.json ~/.local/share/videogamecapture/
```
