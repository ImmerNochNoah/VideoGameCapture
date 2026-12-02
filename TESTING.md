# Testing and merge-checking pull requests

This guide is for anyone, person or AI agent, asked to test or review a pull request in
**{{PROJECT_NAME}}** (for example `"test #12"` or `"test <PR URL>"`). Its goal is to turn every test
run into a clear verdict, so nobody has to guess from raw test counts whether a PR is ready.

## 1. Before you start

Check that the PR:
- is not a draft and has no merge conflicts,
- has a green **CI** workflow (`.github/workflows/ci.yml`: the Windows build and tests, plus the Linux
  build where the project has one),
- has the description outline from `CONTRIBUTING.md` (including **Tested** and **AI use**),
- is not already covered by another open PR (`gh pr list -R {{GITHUB_OWNER}}/{{REPO_NAME}}`).

If any of these fail, say so and stop: that is already a `not yet`.

## 2. Choose the test tier

Match the depth of testing to what the PR touches. Do not build installers for a README change.

| Tier | What the PR changes | Required verification |
|---|---|---|
| **Tier 0** | Docs, comments, branding images, CI workflow text, test-only changes | Diff review. Run the touched tests, or the scripts the change affects. No app run needed. |
| **Tier 1** | Core logic with no UI: {{e.g. services, parsers, storage, protocol code, the engine}} | Clean merge onto the current base + full build (warnings are errors) + full test suite with exact counts + full diff review. |
| **Tier 2** | UI, view models, themes, platform services (secrets, file dialogs, keyring), anything a user sees or touches | Everything in **Tier 1** + run the app and walk every changed screen and its states (empty, loading, error, success), at the window sizes that apply, on each platform the change touches. If you cannot run one platform, say so. |
| **Tier 3** | Security and data paths ({{e.g. saved passwords, host keys, backup / restore, migrations, payments, sign-in}}), installers and packaging, release workflows, anything that can lose user data | Everything in **Tier 2** + a targeted test of the risky path, including at least one failure case (wrong password, changed host key, corrupt file, interrupted upload). Installer changes: build it locally and install over the previous version; user data must survive. |

## 3. Run the merge-check locally

Never test on `main` or on a stale base:

```powershell
git fetch origin
git worktree add ..\wt-check-<PR> --detach origin/<base>
cd ..\wt-check-<PR>
git fetch origin pull/<PR>/head:pr-<PR>
git merge --no-edit pr-<PR>              # must merge cleanly onto the live base
git diff --check origin/<base>..HEAD     # whitespace errors and conflict markers
{{BUILD_COMMAND}}                        # e.g. dotnet build {{SOLUTION}} -c Release -p:Platform=x64
{{TEST_COMMAND}}                         # e.g. dotnet test {{SOLUTION}} -c Release -p:Platform=x64
```

Linux build, when the PR touches shared or Linux code (on Linux or WSL):

```bash
{{LINUX_BUILD_COMMAND}}                  # e.g. dotnet build src/{{APP_PROJECT}}.Linux -c Release
{{LINUX_PACKAGE_COMMAND}}                # e.g. ./build-linux.sh 0.0.0-check linux-x64
```

- Count and report every skipped test and its reason. A skipped test is not coverage.
- Read the **entire diff** (`git diff origin/<base>..pr-<PR>`) before calling a PR safe. Check scope
  (under ~400 lines unless justified), hidden behaviour changes, threading and disposal bugs, secrets
  written in clear or logged, new dependencies missing from `THIRD-PARTY-NOTICES.md`, one-off UI colours
  or fonts, a shared file missing from the Linux project, and whether the tests really cover the fix.
- Remove the worktree when done: `git worktree remove ..\wt-check-<PR>`.

## 4. Report in the `merge-check` format

Always end with a clear human verdict and why. Never give test counts on their own.

```text
merge-check
base: <full base commit SHA you merged into>
head: <full PR head commit SHA>
tier: 0 | 1 | 2 | 3
merge: clean | conflicts
build: <command> -> ok | failed (warnings: none | <list>)
tests: <command> -> N passed, N failed, N skipped; skipped: <reasons>; failing: <none, or names and whether they fail on base too>
linux: built and packaged | not touched | not built: <reason>
app run: <screens and states walked, platform, window sizes> | not needed (tier 0/1) | not run: <reason>
review: <concrete findings, most serious first; "none" only after reading the whole diff>
risk: <can it lose data, leak a secret, slow startup or break an upgrade? measured or reasoned>
verdict: safe to merge | not yet: <specific blocker or missing evidence>
machine / tool and model: <OS, CPU, GPU if relevant> / <manual, or tool and exact model name>
```

### Verdict discipline
- `verdict: safe to merge` **only** when the merge is clean, the build and suite pass with no new
  failures or warnings, you read the full diff with no open serious findings, and the evidence matches
  the PR's tier.
- `verdict: not yet: <reason>` whenever anything blocks: a failing test, a bug in the diff, a platform
  the change touches that nobody ran, an unmeasured data or security risk, scope creep, or a duplicate.
- One open serious finding blocks the merge, however many other checks passed.
- **Never** invent numbers, test counts or results. Report only what you ran, on your machine.
- **Agents:** do not post on GitHub unless the user asked you to in this session. Print the completed
  block for the user to review and post.
