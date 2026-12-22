# Aero.Scheduling

**Proposed shared library.** The host decides whether to enable scheduling.
This design introduces no new runtime dependency or deployment.

## Ownership and dependency direction

Keep tenant scheduling policy in `Aero.Scheduling` in Aero. Keep TickerQ's
SurrealDB provider in `AeroDB.TickerQ` in [AeroDB](https://github.com/microbian-systems/AeroDB),
documented in `.docs/design/tickerq-provider.md`. The application host
registers the clock, storage and delivery adapters once. A host using
AeroCMS contributes jobs to its existing clock.

Each arrow below means “references”.

```text
Application host ──► Aero.Scheduling
                 ├─► TickerQ
                 └─► AeroDB.TickerQ ──► AeroDB.Sable
                                    └─► TickerQ.Utilities
```

Keep the two packages independent. Keep provider types out of
the scheduling API. Implement the small interfaces for tenant resolution,
due work and dispatch at the host boundary. Keep application types out of
Sable and Aero.Core. Test both packages independently and restore a host
using both published packages to catch transitive dependency cycles.

Aero and the provider investigation target TickerQ 11.6.0 on .NET 11.
Use [central package management](../Directory.Packages.props). Keep the policy
library independent of those versions. Verify one compatible TickerQ
package family in each host before adding the provider.

## NuGet release checklist

Each repository owns its package and release version. The application host
combines them. Adding a project to a solution alone does not include it in
the NuGet release.

### AeroDB.TickerQ in AeroDB

- [x] Include the provider in the ten-package [AeroDB release manifest](https://github.com/microbian-systems/AeroDB/blob/main/build/release-packages.txt).
- [x] Run the [package consumer test](https://github.com/microbian-systems/AeroDB/blob/main/build/Test-TickerQPackage.ps1)
  before publishing. It checks that the test host loaded the exact packed
  `AeroDB.TickerQ` and `AeroDB.Sable` versions and hashes.
- [ ] Verify the [AeroDB release workflow](https://github.com/microbian-systems/AeroDB/blob/main/.github/workflows/publish-release.yml)
  succeeded for the approved tag and restore the provider from NuGet.org
  in a clean consumer. Record the version and workflow run.

### Aero.Scheduling in Aero

- [ ] Implement and test the tenant scheduling policy in
  `src/Aero.Scheduling`. Keep the provider and application dependencies
  at the host boundary.
- [ ] Add `Aero.Scheduling` to the [release manifest](../build/release-packages.txt).
  The [pack script](../build/nuget-pack.ps1) reads this list. Update the
  [inventory check](../build/Test-Packages.ps1) from 18 to 19 packages if
  this is the only addition. Require a matching symbol package for each ID.
- [ ] Test first publication. The online check currently expects every ID
  to exist on NuGet.org. Allow HTTP 404 only for the reviewed new ID on
  its first release. Keep failures for missing existing IDs, other lookup
  errors and reused versions. Remove the exception after publication.
- [ ] Run [platform tests](../build/test-platform.ps1), pack the release
  candidate and validate its inventory. Restore and test a consumer using
  the packed library without a project reference.

### Release and adoption

For each repository, update the changelog and validate the version before
creating an approved `v*` tag on a reviewed commit reachable from `main`.
The [Aero release workflow](../.github/workflows/nuget-release.yml) and
AeroDB's workflow use their existing NuGet trusted publishing identities.
Confirm publishing rights for each new ID. Keep credentials out of Git.

After both packages are available, restore a host from NuGet.org with
both IDs and verify one compatible TickerQ dependency graph. Run the
tenant and restart checks below before enabling scheduling in that host.

## From a reminder to a delivery

1. Authorize the user and save the reminder, owner, due time in UTC and
   revision in the tenant store. Record a durable request to update the
   scheduling index in the same transaction.
2. Maintain a shared due-work index with opaque tenant and schedule IDs,
   revision, next due time and claim state. Keep recipients, prompts,
   credentials and reminder content in the tenant store. Apply updates
   idempotently and retain cancellation revisions to reject stale events.
3. On startup and each clock tick, read an indexed, bounded page of due
   entries. Use fair per-tenant limits and bounded parallelism. Avoid a
   sequential scan of every tenant database on every tick.
4. Claim each occurrence conditionally. Persist the claim and outgoing
   work in one local transaction using the host's transactional outbox.
   Wolverine and LavinMQ can redeliver. Use a stable occurrence ID across
   retries and a new ownership token on each takeover.
5. Resolve the tenant from the trusted directory. Recheck the schedule
   revision, owner, permissions and cancellation before acting. Record
   completion only for the current owner. Reconcile stale index entries
   against tenant state after failures. Never assume an atomic transaction
   across the shared index and tenant namespaces.

Define missed-run behavior by job type. A reminder may still be due after
a restart. Public research may need only the latest snapshot. An external
send interrupted after dispatch can have an unknown outcome. Reconcile
using provider evidence or require review before retrying it.

## Acceptance checks

- [ ] Exercise schedule, edit, cancellation, revocation, restart and
  duplicate delivery with the same local record ID in two tenants.
- [ ] Simulate failures between tenant commit, index update, dispatch and
  acknowledgement. Verify recovery and rejection of stale owners.
- [ ] Measure idle work, throughput, due-to-start p95/p99, tenant fairness,
  database calls and recovery time at 1,000, 10,000 and 100,000 synthetic
  tenants. Compare sparse and bursty schedules with a full-scan baseline.
  These are proposed test sizes, not demonstrated capacity.
- [ ] Export aggregate backlog, lateness and recovery metrics without
  personal content or high-cardinality tenant identifiers.
- [ ] Qualify each host separately before switching existing schedules.
