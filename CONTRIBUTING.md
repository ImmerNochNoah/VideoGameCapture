# Contributing

Thanks for helping with **VideoGameCapture (VGC)**. Bug fixes, features, capture-card compatibility reports and docs are welcome. Open an issue first for anything large, so we can agree on the approach before you spend time on it.

## Ground rules

- **A viewer, not a recorder.** VGC shows and plays back what the capture card sends, with as little delay as possible. It never changes the game, the console or the signal. There's no account and no telemetry: the only network request is the optional GitHub update check.
- **Latency first.** Don't add work to the per-frame path (`Update`, the video shader, the audio drift loop) unless it's needed. No allocations per frame, no blocking I/O on the main thread, and expensive work only when a value changes. Say in the PR what a change costs.
- **The project must open and compile in Unity 6000.3.30f1 with an empty Console.** That means no errors and no new warnings.
- **All code goes in `Assets/VGC`**, one service per concern (`Video/`, `Audio/`, `Display/`, ...), wired together in `Core/VgcApp.cs`. The scene is empty by design and the app is built in code, so don't add GameObjects to it: add a service and wire it in `VgcApp`.
- **The UI follows the design tokens in `Assets/VGC/Resources/VGC/UI/Theme.uss`.** That means one accent colour, dark glass panels, rounded pill buttons and the existing icon set in `Assets/Capture/Images`. Please don't add one-off colours, fonts or radii.
- **New third-party code or assets must have a licence compatible with GPLv3.** Add a row to `THIRD-PARTY-NOTICES.md` and list it under *Libraries and Resources Used* in the README. FMOD is the one exception already in the tree: it is proprietary, committed under `Assets/Plugins/FMOD` so the cloud build can reach it, and covered by its own notice.
- **Never commit** secrets, your `settings.json`, Unity's generated folders (`Library/`, `Temp/`, `Logs/`, `UserSettings/`) or build output (`Build/`, `packaging/*/dist/`). Do commit the `.meta` file of every asset you add.

## Running locally

1. Install **Unity 6000.3.30f1**. Add *Linux Build Support (Mono)* if you want to build for Linux.
2. **FMOD for Unity 2.03** is already committed under `Assets/Plugins/FMOD`; there is nothing to install.
3. Open `Assets/Scenes/Main.unity` and press **Play**.

Your settings in the Editor live in the same per-user folder as the built app. Use *Settings → About → Open settings folder* to find it. Delete `settings.json` there to see the first-run welcome screen again.

**No capture card?** Any webcam, or *OBS Virtual Camera*, shows up as a capture device. Any microphone, or *Stereo Mix*, works as the audio input. That's enough to test the UI, scaling, picture controls, screenshots and audio passthrough. Unplugging a USB webcam while VGC runs tests the reconnect handling.

Build the installers from a Unity player build:

```powershell
.\packaging\windows\build-installer.ps1 -BuildDir C:\Builds\VideoGameCapture
```

```bash
packaging/linux/build-deb.sh ~/Builds/VideoGameCapture-Linux
```

Releases are built by GitHub Actions from a `v*` tag; see [packaging/RELEASING.md](packaging/RELEASING.md).

## What a PR needs to be merged

1. **One logical change, under ~400 changed lines.** Unity-generated files (`.meta`, scenes, `ProjectSettings/`), vendored code and FMOD don't count. Split bigger work into stacked PRs (`Stacked on #N`).
2. **Proof it works.** There's no automated test suite yet, so describe exactly what you tried in the running app: which capture device, resolution and frame rate, on which OS. A bug fix says how to reproduce the bug and shows it's gone. If you add logic that doesn't need Unity's runtime (parsing, settings migration, layout maths), keep it in a plain C# class so it can be tested.
3. **The real results.** Report what you actually saw: the Console output, numbers from the F3 stats overlay, the Profiler. Never write results by hand or guess them.
4. **A clean history.** Commit subjects are plain imperative sentences of about 72 characters, with no `fix:` / `feat:` prefixes, e.g. `Detect capture signal loss and show a No signal screen`. The body says why. Every commit opens and compiles in Unity. Squash fixups before review.
5. **The README is updated** when the change makes something work, or stop working, for users: features, shortcuts, settings, troubleshooting.
6. **The description** follows the outline below.

## Pull request description

```markdown
<What the change does and why, in two or three sentences. Fixes #N.>

**What is in it**
- <the parts of the change, one line each>

**Tested**
- Machine: <OS, CPU, GPU>
- Unity 6000.3.30f1: project opens, Console clean -> yes/no
- Capture device: <card or webcam, resolution @ fps>; audio input: <device>
- <flows walked in Play mode or a player build: e.g. first run, device unplug/replug, screenshots, fullscreen>
- Performance: <F3 stats or Profiler numbers before/after, if the change touches the frame or audio path>

**Not tested**
- <platforms (Windows / Linux), devices or paths you could not check, or "nothing">

**AI use**
- <none, or the tool and exact model name, and what it did (wrote the code / reviewed)>
```

Keep it short and factual: no line-by-line summary of the diff, and no claims that weren't measured.

## AI-written contributions

AI-assisted PRs are welcome on the same terms as any other: the same evidence from a real run, and an honest **AI use** section naming the tool and model. You're responsible for every line you submit, so read it and run it in Unity before you open the PR.

## Reporting a bug

Open an issue with:
- what happened, and what you expected;
- the VGC version (*Settings → About*) and your OS;
- the capture card, its resolution and frame rate, and the audio input you selected;
- the steps to reproduce;
- the last lines of the log, if there are any. The log is `Player.log` in the settings folder: `%USERPROFILE%\AppData\LocalLow\ImmerNochNoah\VideoGameCapture` on Windows, `~/.config/unity3d/ImmerNochNoah/VideoGameCapture` on Linux.

Press **F3** and include a screenshot of the stats overlay for lag, stutter or audio-sync problems.
