# Agent Instructions: Test Remediation

## GitHub Flow and development sync

- Follow [GitHub Flow](https://docs.github.com/en/get-started/using-github/github-flow)
  with `develop` as the current integration branch. Use a short-lived topic
  branch for a focused change, test it, review the PR and retire the branch
  after merge. Avoid long-lived checkpoint branches. Preserve existing work
  and follow the repository's authorization requirements for each Git action.
- At the start of work and before integration testing or handoff, check the
  current branch against its same-named upstream on `origin`. Report any
  unpublished commits. Integrating a different branch is a separate operation.
- When consumed from ContractorAI, use its root `scripts/Sync-Submodules.ps1`
  with `-Module` and `-RequireCurrent` to verify active paths. With sync
  approval, add `-Apply` to update and rerun affected tests. Fast-forward
  clean branches only. Report local work, diverged history, detached HEAD
  or missing tracking without stashing, resetting or switching branches.
- Leave third-party repositories and forks alone. Do not change parent
  gitlinks, create commits or push without separate authorization. CI and
  releases use the recorded revisions. Respect `Directory.Packages.props`
  wherever central NuGet package management is enabled.

## Objective
Fix all failed tests identified in `test-results.txt`.

## Focus
- Only modify unit tests that require updates due to the recent RavenDB modeling/entity refactor (NoSQL style - normalized -> denormalized).
- Ensure test changes align with the "no relationships" architecture only.
- Do not modify core test logic unless it is strictly necessary to fix a regression caused by the refactor that manifests in these tests.
- modify the non-test code as you see fit to get it working in the new denormazlied refactor + Marten idioms

## Diagnostics
- Use `test-results.txt` as the source of truth for failing tests.
- Use `dotnet test --list-tests` to explore available test cases.
- Refer to `test_results.log` for detailed stack traces of past failures if needed.

## Constraints
- Stay within the scope of the unit test failures.
- Modernize test data and assertions to match the flattened NoSQL entity structures.
