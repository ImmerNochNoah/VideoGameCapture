# Contributing

Thanks for helping with **{{PROJECT_NAME}}**. Bug fixes, features, tests and docs are welcome. Open an
issue first for anything large, so we can agree on the approach before you spend time on it.

## Ground rules

- {{PRODUCT_RULE, e.g. "Single-player only: PRs that help the app attach to online or anti-cheat-protected games will be closed." or "No account, no telemetry: nothing leaves the user's PC except what they start." Delete if none.}}
- The build must pass with warnings as errors, and the full test suite must pass.
- Keep the core library free of UI code so it stays testable.
- The UI follows the existing design tokens in `{{THEMES_PATH}}`: one accent hue, glass panels, pill
  buttons, the bundled fonts. Please don't add one-off colours, fonts or radii.
- New third-party code or dependencies must have a licence compatible with {{LICENCE}} and are added to
  `THIRD-PARTY-NOTICES.md`.
- Never commit secrets, user data or build output (`bin/`, `obj/`, `publish/`).

## Running locally

```powershell
{{BUILD_COMMAND}}
{{TEST_COMMAND}}
{{RUN_COMMAND}}
```

{{How to try the app without real data, e.g. "Set {{DATA_DIR_ENV}} to an empty folder to run against a separate database." or "Run tools/TestTarget and copy samples/... to try a full attach without a real game."}}

## What a PR needs to be merged

1. **One logical change, under ~400 changed lines** (generated files, test data and vendored files
   excluded). Bigger work is split into stacked PRs (`Stacked on #N`).
2. **Tests.** A bug fix comes with a test that fails without it. New logic comes with a test of it.
   Never skip or weaken a test to make the suite pass.
3. **The real results.** Run the build and the whole test suite and paste the real counts. Never write
   results by hand.
4. **A clean history.** Commit subjects are plain imperative sentences of about 72 characters
   (`Add encrypted backup and restore of saved servers`), with no `fix:` / `feat:` prefixes. The body
   says why. Every commit builds and passes the tests; squash fixups before review.
5. **The README** is updated when the change makes something work, or stop working, for users.
6. **The description** follows the outline below.

## Pull request description

```markdown
<What the change does and why, in two or three sentences. Fixes #N.>

**What is in it**
- <the parts of the change, one line each>

**Tested**
- Machine: <OS, CPU, GPU if relevant>
- `<build command>` -> ok
- `<test command>` -> N passed, N failed, N skipped
- <screens or flows walked in the running app, on which platform>

**Not tested**
- <platforms, screens or paths you could not check, or "nothing">

**AI use**
- <none, or the tool and exact model name, and what it did (wrote the code / the tests / reviewed)>
```

Keep it short and factual: no line-by-line summary of the diff and no claims that were not measured.

## AI-written contributions

AI-assisted PRs are welcome on the same terms as any other: the same tests, the same evidence, and an
honest **AI use** section naming the tool and model. You are responsible for every line you submit, so
read it before you open the PR.

## Reporting a bug

Open an issue with: what happened, what you expected, the app version (and platform), steps to
reproduce, and the last lines of the log or diagnostics if there are any.
