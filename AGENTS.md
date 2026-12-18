# AGENTS.md

Cardomancer is a single-player, turn-based card game made in Godot 4.8 .NET C#. You see the game from the side: Knevelaar starts on the left and walks toward a church while enemies come in from the right. Game rules live in `core/src/`, data in `data/`, the view and visuals in `src/`, text in `translations/en.json`, and headless tests in `tests/Program.cs`.

Read `docs/vision-and-tasks.md` and the GitHub issue you are working on before you start.

## Build and test

Run these commands from the repo root:

```sh
dotnet build Cardomancer.csproj
dotnet run --project tests/Cardomancer.Tests.csproj
```

The build must have 0 warnings and 0 errors. Keep `core/src/` free of Godot types so the headless tests can run.

## Ground rules

- Stay in the scope of the issue. Do not change rules, text, data or visuals the issue does not ask about.
- Keep the tooltip style, number badges, the `{0:singular|plural}` formatter, the animations and the drag behaviour unless the issue asks to change them.
- Add headless tests for rule changes.
- Follow `CODING_STANDARDS.md`.
- Every change goes through a pull request to `main`. Never push to `main` directly. Make a branch `agent/<short-topic>`, open a PR with the GitHub API and `GITHUB_TOKEN`, and report the PR. A separate reviewer and playtester must pass before greenlight. See `docs/agents/workflow.md`.
- Ask Laurens for taste, art, balance or story decisions. Do not guess.

## Agent skills

### Issue tracker

GitHub Issues for this repo (`Foksnor/Cardomancer`). See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context: `GLOSSARY.md` at the repo root plus `docs/adr/`. See `docs/agents/domain.md`.

### Installed skills

These skills come from https://github.com/mattpocock/skills (MIT). `.agents/skills/` holds the copies. See `.agents/skills/SOURCE.md` and `.agents/skills/LICENSE`.

| Skill | Use when |
| --- | --- |
| `grill-with-docs` | Design talks and glossary updates. |
| `grilling` | The interview behind `grill-with-docs`. |
| `domain-modeling` | Glossary and ADRs. |
| `tdd` | Red-green tests. |
| `diagnosing-bugs` | Hard bugs. |
| `prototype` | Quick UI or logic tries. |
| `research` | Godot and C# facts. |
| `writing-for-agents` | Docs and issues for agents. |
| `code-review` | Check a change against its issue. |
| `ask-matt` | Choose a skill. |
| `setup-matt-pocock-skills` | Repo setup. |
