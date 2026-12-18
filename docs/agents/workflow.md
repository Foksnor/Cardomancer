# Workflow: branch, PR, review, playtest, greenlight

Every change goes through a pull request to `main`. Never push to `main` directly.

## 1. Build

1. Make a branch named `agent/<short-topic>`, for example `agent/tooltip-heal-note`.
2. Commit the change on the branch.
3. Push the branch to GitHub.
4. Open a pull request to `main` with the GitHub API and the `GITHUB_TOKEN` secret. Never put the token in a file or in chat output.

```sh
BRANCH=agent/<short-topic>
git switch -c "$BRANCH"
# edit, build, test
git add -A
git commit -m "<short summary>"
GIT_TERMINAL_PROMPT=0 git -c credential.helper='!f() { echo username=x-access-token; echo "password=$GITHUB_TOKEN"; }; f' push -u origin "$BRANCH"

curl -s -X POST \
  -H "Authorization: Bearer $GITHUB_TOKEN" \
  -H "Accept: application/vnd.github+json" \
  https://api.github.com/repos/Foksnor/Cardomancer/pulls \
  -d "$(jq -n --arg head "$BRANCH" --arg title "<title>" --arg body "<body>" \
    '{title: $title, head: $head, base: "main", body: $body}')"
```

The PR body must have:

- What changed.
- The issue link, if there is one (`Closes #<n>` or `Part of #<n>`).
- What was checked (build, headless tests, screenshots or playtest).

The build must have 0 warnings and 0 errors, and the headless tests must pass before opening the PR.

## 2. Code review

A separate chat named **Cardomancer PR reviewer** (in the Cardomancer project) reviews every PR and never edits code.

It checks:

- **Spec:** the change matches the issue or request, no more and no less.
- **Standards:** the code follows `CODING_STANDARDS.md`.
- It asks critically:
  - Is this code excessive?
  - Could it call existing methods from other scripts?
  - Is there duplicated logic?
  - Would a small refactor make this feature easier to read and reach from other places?

The reviewer posts findings on the PR. The builder fixes findings on the same branch and pushes. The reviewer looks again until clean.

Post a review comment on the PR:

```sh
curl -s -X POST \
  -H "Authorization: Bearer $GITHUB_TOKEN" \
  -H "Accept: application/vnd.github+json" \
  https://api.github.com/repos/Foksnor/Cardomancer/issues/<pr-number>/comments \
  -d "$(jq -n --arg body "<review findings>" '{body: $body}')"
```

A formal review can also be posted with `POST /repos/Foksnor/Cardomancer/pulls/<pr-number>/reviews` and `{"event":"COMMENT","body":"..."}`, if the token allows it.

## 3. Playtest

A separate chat named **Cardomancer PR playtester** (in the Cardomancer project) playtests every PR branch and never edits code.

For each PR it:

1. Pulls the PR branch.
2. Builds with `dotnet build Cardomancer.csproj` and checks 0 warnings, 0 errors.
3. Runs the headless tests with `dotnet run --project tests/Cardomancer.Tests.csproj`.
4. Launches the running game in the cloud and drives the interactions the change touches plus the core loop:
   - new run,
   - hover tooltips,
   - drag hand to slot,
   - drag back,
   - swap slots,
   - end turn,
   - preview turn,
   - enemy turn,
   - reward if relevant.
5. Captures screenshots and checks the Godot log for errors.
6. Posts a PR comment that starts with `Playtest: PASS` or `Playtest: FAIL`, with notes.

The tools live in `tools/playtest/`. Run `bash tools/playtest/run_playtest.sh`; see `tools/playtest/README.md` for requirements, the core-loop script, coordinates and how to drive extra steps.

If the playtester cannot run the game automatically, it says so plainly in the PR comment and falls back to headless tests and screenshots.

## 4. Greenlit

When the code review and the playtest both pass:

1. Add the `greenlit` label to the PR. Create the label if it is missing:
   ```sh
   curl -s -X POST \
     -H "Authorization: Bearer $GITHUB_TOKEN" \
     -H "Accept: application/vnd.github+json" \
     https://api.github.com/repos/Foksnor/Cardomancer/labels \
     -d '{"name":"greenlit","color":"0e8a16","description":"Code review and playtest both passed"}'
   curl -s -X POST \
     -H "Authorization: Bearer $GITHUB_TOKEN" \
     -H "Accept: application/vnd.github+json" \
     https://api.github.com/repos/Foksnor/Cardomancer/issues/<pr-number>/labels \
     -d '{"labels":["greenlit"]}'
   ```
2. Post a PR comment that the PR is ready.

Do not merge automatically unless Laurens says so.

If either the review or the playtest fails, or a decision is needed, report to Laurens. Buffy passes the question on.

## Token limits and API notes

- Creating PRs, PR comments, PR reviews and labels each need the right token permissions. If a call returns 403, record the exact error text in the PR/report and ask Laurens to update the token permissions.
- Checked on 2026-12-18 with the current `GITHUB_TOKEN`:
  - **PR creation fails:** `POST /repos/Foksnor/Cardomancer/pulls` returns HTTP 403 `{"message":"Resource not accessible by personal access token","documentation_url":"https://docs.github.com/rest/pulls/pulls#create-a-pull-request"}`. The token needs pull-request write access before the PR workflow can run.
  - **PR reviews are unverified:** no PR can be opened, and `POST /pulls/7/reviews` returned HTTP 404 Not Found because #7 is an issue, not a PR. The token likely needs the same pull-request write access as PR creation.
  - **Labels work:** creating a label returns HTTP 201 (`greenlit` label created), and adding/removing a label on an issue returns HTTP 200 (`POST/DELETE /issues/7/labels`). PR labels use the same issue labels endpoint.
  - **Issue/PR conversation comments work:** `POST /issues/7/comments` returned HTTP 201 and the test comment was deleted with HTTP 204. PR conversation comments use the same endpoint; an actual PR comment could not be tested because no PR can be created.
- Earlier note: the token could not edit existing issues or change labels and returned 403 `Resource not accessible by personal access token` (see `docs/agents/issue-tracker.md`). Re-check before relying on issue edits.
