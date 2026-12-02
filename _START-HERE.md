# Base agent files: how to use them

Reusable agent and contributor docs for LuciRift / Ricochet projects. They are built from the
conventions already in LuciRift-SSH, Ricochet-FTP-Client, Ricochet-MP3TAG, Ricochet-Trainer,
LuciRift-Store-2027, LuciRift-Studio and VideoGameCapture.

**Do not copy this file into a project.**

| File | What it is |
| --- | --- |
| `AGENTS.md` | The main instructions for every AI agent: project facts, build and test, rules, releases, reporting. |
| `CLAUDE.md` | Claude Code's entry point. Imports the other three with `@`, plus a few Claude-only rules. Usually needs no edits. |
| `TESTING.md` | Test tiers 0 to 3 and the `merge-check` report format for reviewing a PR. |
| `CONTRIBUTING.md` | Rules for every contributor, what a PR needs, and the PR description outline. |
| `THIRD-PARTY-NOTICES.md` | The licence table, with the components your .NET apps share as example rows. |
| `docs/RELEASING.md` | How a Velopack (Windows) and `.deb` (Linux) release is cut, recovered and installed. For the .NET desktop apps. |

## Setting up a new repo

1. Copy `AGENTS.md`, `CLAUDE.md`, `TESTING.md`, `CONTRIBUTING.md` and `THIRD-PARTY-NOTICES.md` into
   the repo root. For a .NET desktop app, copy `docs/RELEASING.md` into the repo's `docs/` too.
2. In `AGENTS.md`, keep the stack block that fits (`stack:dotnet`, `stack:node` or `stack:unity`,
   between the `<!-- stack:... -->` comments) and delete the others. Keep one of the two Releases styles.
   In `docs/RELEASING.md`, keep the update sentence and the step 3 that match the app's `release.yml`
   (`on: release: published` like LuciRift-SSH, or `on: push: tags` like Ricochet-FTP-Client), and drop
   the Linux parts if there is no Linux build. In `THIRD-PARTY-NOTICES.md`, delete the example rows
   the project does not use.
3. Find every `{{` and fill it in, or delete the line if it does not apply. Common ones:

   | Placeholder | Example |
   | --- | --- |
   | `{{PROJECT_NAME}}` | `LuciRift SSH` |
   | `{{GITHUB_OWNER}}` / `{{REPO_NAME}}` | `LuciRift` / `LuciRift-SSH` |
   | `{{SOLUTION}}` | `LuciRift.SSH.slnx` |
   | `{{CORE_PROJECT}}`, `{{APP_PROJECT}}`, `{{TEST_PROJECT}}` | `Ricochet.Core`, `Ricochet.App`, `Ricochet.Tests` |
   | `{{BUILD_COMMAND}}` | `dotnet build LuciRift.SSH.slnx -c Debug -p:Platform=x64` |
   | `{{TEST_COMMAND}}` | `dotnet test LuciRift.SSH.slnx -p:Platform=x64` or `npm test` |
   | `{{RUN_COMMAND}}` | `dotnet run --project src/LuciRift.SSH -p:Platform=x64` or `npm run dev` |
   | `{{LINUX_BUILD_COMMAND}}` | `dotnet build src/LuciRift.SSH.Linux -c Release` |
   | `{{DATA_DIR_ENV}}` | `LUCIRIFT_SSH_DATA` |
   | `{{LICENCE}}` | `MIT` (VideoGameCapture is `GPL-3.0`) |
   | `{{THEMES_PATH}}` | `src/LuciRift.SSH/Themes` |
   | `{{FONTS_PATH}}` | `src/LuciRift.SSH/Assets/Fonts` |
   | `{{PACKAGE_ID}}` | `LuciRiftSSH` (the Velopack package id, also the installer name prefix) |
   | `{{linux-package}}` | `lucirift-ssh` |
   | `{{APP_DATA_DIR}}` / `{{LINUX_DATA_DIR}}` | `%LOCALAPPDATA%\LuciRift\SSH` / `~/.local/share/LuciRift/SSH` |
   | `{{VPK_VERSION}}` | `1.2.161` |

4. Check nothing is left:

   ```powershell
   Get-ChildItem *.md, docs\*.md | Select-String -Pattern '\{\{'
   ```

5. For a repo that is not a code project (like LuciRift-Studio), `CLAUDE.md` can be just `@AGENTS.md`,
   and `AGENTS.md` holds the domain rules instead of build and test rules.

## Where the originals went

The XCL versions that were in this folder before are in `Downloads\base-original-backup`.
