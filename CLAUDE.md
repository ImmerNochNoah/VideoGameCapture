# Claude Code

The instructions for agents in this repository are in `AGENTS.md`, the PR testing playbook is in
`TESTING.md`, and the rules for every contributor are in `CONTRIBUTING.md`. All three apply to you:

@AGENTS.md
@TESTING.md
@CONTRIBUTING.md

Specific to Claude Code:

- Plan a task that spans more than one area or more than ~400 changed lines (plan mode), and propose
  how to split it into PRs before you write code.
- Run the tests and report the real output and counts; do not stop at "the tests should pass".
- For anything visible, check it running (the app, or the dev server in the built-in browser) at the
  sizes that apply, with no console errors. If you cannot run it, say the visual check was not done.
- Fill in the **AI use** section of the PR description with Claude Code and your exact model name.
- Commit, push, tag or open a PR only when asked in this session.
