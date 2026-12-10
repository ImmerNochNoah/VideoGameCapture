# Releasing

`.github/workflows/release.yml` builds the Windows and Linux players with Unity in GitHub Actions ([GameCI](https://game.ci)). It packages `VideoGameCapture-<version>-Setup.exe` and `videogamecapture_<version>-1_amd64.deb`, then attaches both to a GitHub Release.

## One-time setup

1. **Commit FMOD.** Import *FMOD for Unity 2.03* in the Editor (Assets → Import Package → Custom Package) and commit `Assets/Plugins/FMOD`. The cloud build can't download it for you.
2. **Get a Unity license file.** Sign in to Unity Hub on your PC with a Personal (free) license. Hub writes the license to:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
3. **Add repository secrets** in GitHub: *Settings → Secrets and variables → Actions → New repository secret*.

   | Secret | Value |
   |---|---|
   | `UNITY_EMAIL` | Unity account email |
   | `UNITY_PASSWORD` | Unity account password |
   | `UNITY_LICENSE` | The full contents of `Unity_lic.ulf` |

## Making a release

1. Set the version in *Project Settings → Player → Version* (or `bundleVersion` in `ProjectSettings/ProjectSettings.asset`) and commit.
2. Tag and push:

```powershell
git tag v0.1.0
```

```powershell
git push origin v0.1.0
```

The workflow takes about 30–60 minutes the first time and is faster after that, because the Unity `Library` folder is cached. When it finishes, the release appears under *Releases* with both installers attached and auto-generated notes. You can edit the notes on GitHub afterwards.

To test the pipeline without publishing, open the Actions tab, choose **Release** → *Run workflow* and enter a version. The installers are left as downloadable workflow artifacts instead of a release. (GitHub only shows *Run workflow* once this file is on the default branch.)

## Building installers by hand

- Windows: [packaging/windows/README.md](windows/README.md)
- Linux: [packaging/linux/README.md](linux/README.md)
