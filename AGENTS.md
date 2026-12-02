# Instructions for AI agents

This file is for coding agents (Claude Code, Codex, Copilot, Cursor and others) working in
**{{PROJECT_NAME}}**. The rules for every contributor are in [`CONTRIBUTING.md`](CONTRIBUTING.md), and
how to test or merge-check a pull request is in [`TESTING.md`](TESTING.md). This file is the short
version of both, plus what an agent needs to know to work here.

**Order of authority:** platform and tool safety, then the user's current request, then a nested
`AGENTS.md` (it applies only to files under its own folder), then the repository's contracts (tests,
schemas, configuration), then this file, then local convention.

## The project

{{ONE_PARAGRAPH: what the product is, who it is for, and what it refuses to do. Example: "LuciRift SSH
is an open-source SSH client for Windows and Linux. Saved servers, tabs, SFTP. No account, no
telemetry."}}

| Item | Detail |
| --- | --- |
| Repository | `{{GITHUB_OWNER}}/{{REPO_NAME}}` |
| Stack | {{e.g. .NET 10, WinUI 3 (Windows) + Avalonia (Linux), xUnit / Node 22, Express, node --test / Unity, C#}} |
| Solution / entry point | `{{SOLUTION}}` {{e.g. Ricochet.slnx, package.json, the Unity project root}} |
| Platforms | {{e.g. Windows 10 1809+ x64 and ARM64; Zorin OS 18 / Ubuntu 24.04 (.deb)}} |
| User data | `{{e.g. %LOCALAPPDATA%\LuciRift\App}}` (`{{e.g. ~/.local/share/LuciRift/App}}` on Linux). `{{DATA_DIR_ENV}}` points the app at another folder for testing. |
| Version source | {{e.g. `<Version>` in Directory.Build.props (CI passes it from the tag) / `version` in package.json}} |
| Release notes | {{e.g. GitHub release notes / `CHANGELOG.md`}} |
| How releases are cut | {{e.g. `docs/RELEASING.md`}} |
| Licence | {{LICENCE}}. Third-party components are listed in `THIRD-PARTY-NOTICES.md`. |

### Layout

| Path | What is there |
| --- | --- |
| `src/{{CORE_PROJECT}}` | {{The engine / services, with no UI code, so it stays testable.}} |
| `src/{{APP_PROJECT}}` | {{The Windows app (WinUI 3): Views, ViewModels, Themes.}} |
| `src/{{APP_PROJECT}}.Linux` | {{The Linux app (Avalonia). It compiles the shared models, services and view models from the Windows project's own files; only the UI and platform services are Linux-specific.}} |
| `tests/{{TEST_PROJECT}}` | {{xUnit tests.}} |
| `branding/` | {{The logo as SVG, the rendered PNGs, and the script that renders them.}} |
| `docs/` | {{Format specs, releasing, design notes.}} |
| `.github/workflows/` | `ci.yml` (build and test on push and PR), `release.yml` (builds and publishes on a `v*` tag). |

Further reading:
- What works and how to use it: `README.md`
- {{Design / format spec: `docs/...`}}
- {{Current priorities: issue or project board link}}

## Build and test

```powershell
{{BUILD_COMMAND}}       # e.g. dotnet build {{SOLUTION}} -c Debug -p:Platform=x64
{{TEST_COMMAND}}        # e.g. dotnet test {{SOLUTION}} -p:Platform=x64
{{RUN_COMMAND}}         # e.g. dotnet run --project src/{{APP_PROJECT}} -p:Platform=x64
{{FOCUSED_TEST}}        # e.g. dotnet test tests/{{TEST_PROJECT}} --filter "FullyQualifiedName~Area"
```

- Report skipped tests as skipped. A skip is not coverage.
- If something does not build or run on the machine you are on (for example the WinUI app on Linux,
  or the Linux build on Windows), do not claim it does: say "not built / not tested" for that platform.
- Editing files through PowerShell `Get-Content` / `Set-Content` can corrupt UTF-8 and line endings: use
  your file tools.
- Long steps (installer builds, packaging, whole-suite runs on slow machines) run in the background, or
  on a small sample first.

<!-- ============ Stack notes: keep the blocks that apply, delete the rest ============ -->

<!-- stack:dotnet -->
### .NET / WinUI 3 / Avalonia notes

- `Directory.Build.props` sets `Nullable`, `ImplicitUsings`, `LangVersion latest` and
  **`TreatWarningsAsErrors`**. A new warning fails the build: fix it, do not suppress it.
- WinUI projects need a platform: always pass `-p:Platform=x64` (or `ARM64`).
- CsWinRT rejects some newer C# features in types it projects (CsWinRT1032 and similar). Collection
  expressions in view models are the usual cause: use `new List<T> { ... }` there.
- The core library has no UI references. Logic goes in the core and gets a test; the app only binds it.
- The Linux app links the shared files from the Windows project (`<Compile Include="..." Link="..." />`).
  When you add a shared model, service or view model, add it to the Linux project too, or say why not.
- Platform-specific services sit behind one interface with one implementation per OS (for example
  secrets: DPAPI on Windows, libsecret / the login keyring on Linux).
- The UI uses the design tokens in `Themes/` (one accent hue, glass panels, pill buttons, Archivo /
  Geist / Geist Mono). Do not add one-off colours, brushes, radii or fonts.
- Installers are built with Velopack (`build-installer.ps1`, `vpk` at the version pinned in
  `release.yml`) and on Linux with `build-linux.sh` into a `.deb`. The builds are not code-signed.
- Never commit `bin/` or `obj/`.
<!-- /stack:dotnet -->

<!-- stack:node -->
### Node notes

- ES modules with explicit `.js` extensions. Scripts named `*.cjs` are CommonJS.
- JavaScript with JSDoc, type-checked by TypeScript. `{{LINT_COMMAND}}` fails on new type findings.
- Compiled output (CSS, client bundles) is generated: edit the source and run the build script, never
  edit the output by hand.
- `config.yml` / `.env` hold secrets and are gitignored. Never commit, print or log them.
- Version in `package.json`; every release adds an entry to the top of `CHANGELOG.md` (see Releases).
<!-- /stack:node -->

<!-- stack:unity -->
### Unity notes

- Confirm the Unity version in `ProjectSettings/ProjectVersion.txt` before changing anything.
- Preserve scene and prefab wiring: do not rename serialized fields or move assets outside the editor
  without updating every reference. `.meta` files carry the GUIDs; never delete or regenerate them.
- Do not commit `Library/`, `Temp/`, `Logs/` or `UserSettings/`.
- You usually cannot open the editor: say which scenes and play-mode checks you could not run.
<!-- /stack:unity -->

## Rules

### Scope
- **Do what was asked, nothing more.** No refactors, renames, reformatting, comment rewrites or
  dependency changes the task does not need. Mention other problems you notice instead of fixing them.
- **Read the verb.** "Fix / adjust / polish" is a focused change. "Restyle" is better presentation in
  the same structure. "Redesign / rework" changes layout, hierarchy and interaction, not just colours.
  "Rebuild / from scratch" is a new implementation inside the existing contracts. "All / every" covers
  every page, state, platform and entry point in scope.
- Follow the code around you: reuse existing helpers, tokens and patterns instead of adding layers.
- Never invent APIs, paths, settings keys, environment variables, versions or function signatures.
  Confirm them in the code.
- Do not reformat whole files. Format only the lines you change.
- Before starting, check whether an open PR or issue already covers the work
  (`gh pr list -R {{GITHUB_OWNER}}/{{REPO_NAME}} --search "<keywords>"`) and tell the user if one does.
- When your change makes something work (or stop working) for users, update `README.md`.

### Splitting the work
- **One logical change per PR, under ~400 changed lines** (generated files, test data and vendored
  files excluded).
- When a task is bigger, propose the split to the user **before** writing code: preparation with no
  behaviour change, then new code with its tests, then turning it on, then polish. Each part is its own
  branch and PR; dependent ones are stacked (`Stacked on #N` in the description).

### Commits
- Commit only when the user asks.
- Subject: a plain imperative sentence of about 72 characters, in the style of `git log`, e.g.
  `Add encrypted backup and restore of saved servers` or
  `Fix CI build: avoid collection expressions CsWinRT rejects`. No `fix:` / `feat(x):` prefixes.
- Body: why, the root cause, and what was measured. One logical change per commit; every commit builds
  and passes the tests.
- Disclose AI use in the PR's **AI use** section. A trailer (`Co-Authored-By:` or
  `Assisted-by: <tool> (<model>)`) is welcome.

### Tests
- A bug fix comes with a test that fails without the fix. New logic comes with a test of it. Docs,
  logging and renames need none.
- Tests that need hardware, a display, a network service or real user data skip themselves with a
  reason when it is missing, and the skip is reported.
- Never skip (`[Fact(Skip = ...)]`, `.skip`) or delete a test to make the suite pass, and never weaken
  an assertion.
- Byte-exact fixtures keep their line endings (`.gitattributes`: `tests/**/Fixtures/** text eol=lf`).
- **Run the tests before saying they pass.** Report the exact command and the counts (passed / failed /
  skipped). If you could not run them, say so plainly.

### Security and data
Apply this whenever a change touches credentials, saved secrets, the network, file paths, user input,
downloads, plugins or the filesystem.
- Secrets are sealed with the OS store (DPAPI / Credential Manager on Windows, libsecret on Linux) and
  never written in clear, logged or included in exports.
- Pin host keys and certificates on first use; a changed key stops the connection with a warning.
- Validate input and paths (no traversal), bound sizes, timeouts and retries, and handle partial failure.
- Never weaken a security check, a safety gate or validation to make something work.
- No telemetry and no network calls the user did not start, unless the README says otherwise.

### Writing (UI text, docs, commit messages, release notes)
- Plain, short, factual sentences in the product's own words. Sentence case.
- No em dashes. No filler, no marketing tone, no claims that were not measured.
- No placeholders in shipped code or UI: no `TODO`, lorem ipsum, fake data, stub handlers or simulated
  success. Test fixtures are the only exception.

### Never
- Commit secrets, keys, tokens, `config.yml` / `.env`, user data, `bin/` / `obj/` or other build output.
- Copy code from a project whose licence is not compatible with {{LICENCE}}, or add such a dependency.
  Every new third-party component is added to `THIRD-PARTY-NOTICES.md`.
- Edit generated files by hand: change the generator or source and rerun it.
- Run destructive commands (`git reset --hard`, `git clean`, forced checkouts, recursive deletes) or
  remove files you did not create.
- Push, tag, publish a release, open PRs, or post issues, reviews or comments on GitHub unless the user
  asks in this session.
- Report results you did not produce.
- {{PROJECT_SPECIFIC_NEVER, e.g. "Help the app attach to online or anti-cheat-protected games." Delete if none.}}

## Releases

{{Keep one of these and delete the other.}}

- **Tag-driven (.NET apps):** CI must be green on `main`. A release is cut by pushing a `vX.Y.Z` tag
  (three numbers; `-beta.N` for prereleases) and publishing the GitHub release; `release.yml` builds,
  tests and uploads the installers. Do not tag or publish unless the user asks. Details in
  `docs/RELEASING.md`.
- **Changelog-driven (Node):** after a successful build, bump `version` (patch for fixes, minor for
  compatible features, major for breaking changes) and add `## <version> - <YYYY-MM-DD>` to the top of
  `CHANGELOG.md`, matching exactly. Flat prose bullets; the last bullet summarises the verification.

## Pull request description

Write it to the outline in `CONTRIBUTING.md`: what and why, **What is in it**, **Tested** (machine,
commands, counts), **Not tested**, **AI use**. Keep it short and factual: no line-by-line summary of
the diff, no claims that were not measured. Link the issue (`Fixes #N`).

**Always name your model** (and the tool you run in) in **AI use** and in test reports, e.g.
`Claude Code, Claude Opus 5.5`. Use the exact model name you were given; if you do not know it, say so
rather than guessing.

## Reporting back to the user

End every task with:
- **Changes:** files and screens affected.
- **Verification:** each check that applies, marked passed, failed or blocked (with the reason).
- **Failure case:** the error path you tried and what happened.
- **Not done / not tested:** platforms, screens or checks you could not cover, and open risks.

Never describe planned work as done, and never claim a check that did not run.

## Testing or reviewing someone else's PR

When the user asks you to test, verify or merge-check a PR (for example `"test #12"`):

1. Read [`TESTING.md`](TESTING.md) and pick the **tier (0 to 3)** from the changed files, so a docs
   change does not cost an installer build.
2. Test-merge the PR onto the current `origin/<base>` in a temporary detached worktree. Never test on a
   stale base or a dirty tree.
3. Run what the tier requires, report exact counts, and read the **entire diff**.
4. Give the result in the `merge-check` block from `TESTING.md`, ending in
   `verdict: safe to merge` or `verdict: not yet: <reason>`.
5. Do not post it to GitHub unless the user asks you to in this session.
