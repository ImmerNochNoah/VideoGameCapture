# Releasing

{{PROJECT_NAME}} ships as a per-user Velopack installer on Windows{{, and as a `.deb` for Zorin OS 18 /
Ubuntu 24.04 on Linux}}. The installer needs no administrator rights and nothing installed first,
because it carries its own .NET runtime and Windows App SDK.

<!-- Keep ONE of these two sentences. -->
The app does **not** update itself: a new version arrives only when someone runs a newer `Setup.exe`.
<!-- or -->
The installed app updates itself from GitHub Releases. A portable copy cannot update itself.

## Cutting a release

1. Make sure `main` is green in CI.
2. Create and push a tag `vX.Y.Z` (semantic version; `vX.Y.Z-beta.1` and similar count as
   prereleases):

   ```powershell
   git tag v1.2.0
   git push origin v1.2.0
   ```

<!-- Keep the step 3 / 4 that matches the trigger in .github/workflows/release.yml. -->

3. **(`on: release: published`)** On GitHub, draft a release from that tag, write the notes, and
   **publish** it. Tick "Set as a pre-release" for a prerelease. The **Release** workflow
   (`.github/workflows/release.yml`) starts on publish.

3. **(`on: push: tags: v*`)** Pushing the tag starts the **Release** workflow
   (`.github/workflows/release.yml`), which creates and publishes the release itself. Edit the notes
   on GitHub afterwards.

4. The workflow:
   - takes the version from the tag (the leading `v` is stripped) and refuses anything that is not
     `vX.Y.Z`,
   - runs the tests,
   - for `win-x64` and then `win-arm64`: downloads the previous release of that channel so it can
     build a delta package, runs `build-installer.ps1`, and uploads the result into the same release
     with `vpk upload github --merge`,
   - {{on Linux: runs `./build-linux.sh <version> linux-x64` and `linux-arm64` and attaches the `.deb`
     files to the same release.}}
5. When it finishes, the release has these assets:

   | Asset | What it is |
   | --- | --- |
   | `{{PACKAGE_ID}}-win-Setup.exe` | Installer for x64 PCs. Link this one. |
   | `{{PACKAGE_ID}}-win-arm64-Setup.exe` | Installer for ARM64 PCs. |
   | `{{PACKAGE_ID}}-win-Portable.zip`, `{{PACKAGE_ID}}-win-arm64-Portable.zip` | Portable builds. |
   | `{{linux-package}}_<version>_amd64.deb`, `_arm64.deb` | Linux packages. |
   | `*.nupkg`, `releases.*.json`, `assets.*.json`, `RELEASES*` | Velopack feed files. Leave them in place: the next release's delta (and the app's updates) are built from them. |

You can also run the workflow by hand (Actions, then Release, then Run workflow) with a version such as
`1.2.0`. It builds the branch you start it from. If release `v1.2.0` doesn't exist, the upload creates
it as a **draft** with the tag on that commit, and you publish it yourself. A run that finds the
installers already attached stops without doing anything.

## If the Release workflow fails

Open the failed run and choose **Re-run failed jobs**. It is safe to repeat:

- Tags must be `vX.Y.Z` (three numbers). A tag like `0.1.1.0` is refused before anything is built, so
  publish a new release with a proper tag instead.
- Each channel (`win` and `win-arm64`) is checked separately. A channel whose
  `releases.<channel>.json` is already on the release is skipped.
- Before uploading, the workflow removes any of that channel's files left by an earlier attempt, then
  uploads with up to three tries. This covers GitHub reporting an upload as failed after the file had
  arrived, which otherwise ends in "already_exists".
- Files of the other channel are never touched.
- {{The Linux job uploads with `--clobber`, so a re-run replaces its `.deb` files.}}

Never delete a published release or its feed files to "start again": installed copies and the next
delta depend on them. Publish a new patch version instead.

## Upgrading an existing install

Running a newer `{{PACKAGE_ID}}-win-Setup.exe` on a machine that already has {{PROJECT_NAME}} upgrades it
in place. Both installers use the same package id (`{{PACKAGE_ID}}`), so Velopack replaces the app files
and keeps the Start menu and desktop shortcuts. User data in `{{APP_DATA_DIR}}` is outside the install
folder, so upgrades leave it alone. Uninstalling also leaves it in place.

Install the installer that matches the machine's architecture. x64 and ARM64 are separate Velopack
channels, so an upgrade has to use the same one as the original install.

On Linux, `sudo apt install ./{{linux-package}}_<version>_amd64.deb` over an older version upgrades it;
user data in `{{LINUX_DATA_DIR}}` is kept.

## Building an installer locally

```powershell
pwsh ./build-installer.ps1 -Version 1.2.0                     # x64
pwsh ./build-installer.ps1 -Version 1.2.0 -Runtime win-arm64  # ARM64
```

You need the .NET 10 SDK and the Velopack CLI at the version the workflow uses (`VPK_VERSION` in
`release.yml`):

```powershell
dotnet tool install --global vpk --version {{VPK_VERSION}}
```

The output goes to `publish\installer`. The script checks that the publish contains the `.pri` file,
the fonts and the exe, and starts the app for ten seconds to make sure it doesn't exit straight away.
It skips that check when the machine can't run the target architecture. The installer isn't code
signed, so SmartScreen warns on first run.

On Linux (or WSL) with the .NET 10 SDK:

```bash
./build-linux.sh 1.2.0               # publish/linux/{{linux-package}}_1.2.0_amd64.deb
./build-linux.sh 1.2.0 linux-arm64
```

## Release checklist

- [ ] CI green on `main`, and the commit you are tagging is the one you tested.
- [ ] `README.md` describes what this version does, and `THIRD-PARTY-NOTICES.md` lists every new
      component.
- [ ] Release notes written in plain sentences: what changed for users, then what was verified.
- [ ] After the workflow: both Windows installers and the Linux packages are attached, and a newer
      `Setup.exe` upgrades an older install with its data intact.
