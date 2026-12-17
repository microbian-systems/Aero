# Agent Instructions: Test Remediation

## GitHub Flow and development sync

- Follow [GitHub Flow](https://docs.github.com/en/get-started/using-github/github-flow)
  with `main` as the integration branch. Use a short-lived topic
  branch for a focused change, test it, review the PR and retire the branch
  after merge. Publish NuGet packages only from reviewed version tags on
  `main` (for example, `v1.2.3` or `v1.2.3-rc.1`). Preserve existing work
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

## Submodule ownership and third-party bug fixes

- Verify the original project's ownership before changing a submodule. A fork
  hosted under `microbian-systems` does not make its third-party upstream code
  ours. For example, `surrealdb.net`, Wolverine, and Marten are third-party
  projects even when checked out from our forks.
- Do not modify third-party submodule code for application features,
  convenience, speculative refactoring, or upgrades. Read-only inspection is
  permitted.
- The only exception is an explicitly approved, legitimate upstream bug fix:
  reproduce the defect with a failing regression test, verify we are working
  in a fork of the original repository, make the smallest correction, and
  verify the regression and relevant existing tests pass. Document the issue,
  fix, and evidence, and plan to submit a PR to the original upstream project.
- If ownership, the bug, or fork provenance is uncertain, stop and ask. Do not
  create a fork or submit a PR without the user's explicit authorization.
- Owned submodules also require explicit permission for the specific change.
  Bug-fix approval does not authorize unrelated edits, branch/remote changes,
  checked-out commit or parent submodule-pointer changes, `.gitmodules` edits,
  commits, pushes, publication, or adoption into the application.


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
