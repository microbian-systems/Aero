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

Neither proposed package references the other. Keep provider types out of
the scheduling API. Implement the small interfaces for tenant resolution,
due work and dispatch at the host boundary. Keep application types out of
Sable and Aero.Core. Test both packages independently and restore a host
using both published packages to catch transitive dependency cycles.

Aero currently lists TickerQ 10.4.0 in [central package management](../Directory.Packages.props).
The provider investigation targets 11.6.0 on .NET 11. Keep the policy
library independent of those versions. Verify one compatible TickerQ
package family in each host before adding the provider.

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
