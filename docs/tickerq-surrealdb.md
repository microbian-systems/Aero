# TickerQ SurrealDB provider — implementation checkpoint

**Deferred by the 2026-10-24 user decision.** The MVP uses stock TickerQ as a
clock with Sable/Wolverine/LavinMQ durability and Orleans coordination in
ContractorAI. Preserve this inactive experiment; do not implement the proposed
accessor bridge or activate this project.

Branch: `feature/tickerq-surrealdb-persistence`, based on `origin/develop`.
Target: TickerQ 10.2.2 standard time and cron entity contracts.

**This is a storage foundation, not a complete or activated TickerQ provider.**
The `ITickerPersistenceProvider` implementation and public scheduler registration
are not present yet. Do not register this project as a working scheduler.

## Implemented and verified

* Three internal, generated Sable records: time jobs, cron definitions and
  occurrences. Request payloads are native `byte[]`, not JSON/base64 columns.
* Explicit schema, indexes and unique `(CronTickerId, ExecutionTime)`.
* FluentValidation rules for identities, UTC timestamps, enums and retries.
* Host-owned, fixed-scope Sable store; no ambient customer routing or store
  ownership transfer. Schema configuration is explicit before initialization.
* Conditional claim with expected version and unlocked runnable state. Only
  returned records authorize a claim. Release requires the acknowledged version
  and exact owner; it cannot reset an executing job to runnable state.
* No automatic retry of a dispatched claim. Timeout/cancellation/I/O failure
  after dispatch reports `SurrealTickerMutationOutcomeUnknownException`.
* Disposable Docker tests use WebSocket Sable sessions; the driver's HTTP
  sessions do not support the explicit transactions required by typed writes.

The upstream scheduler uses GUID identities, so these adapter records preserve
that canonical identity instead of introducing an additional Snowflake key.
Other application entities are unaffected. Persisted function names use
`FunctionName` / `function_name` because `function` is a SurrealQL keyword.

## Evidence

On 2026-10-23, the isolated .NET 10.0.402/source-reference build succeeded and
the native TUnit executable passed **17 tests, 0 failures, 0 skips**. This is
not a full Aero or application acceptance run.

| Requirement | Exact test evidence |
| --- | --- |
| Native bytes, UTC, restart and namespace isolation | `NativeRequestAndUtcStateSurviveNewStoreAndRemainScopeIsolated` |
| One claim winner and foreign-owner protection | `CompetingClaimsHaveOneWinnerAndForeignOwnerCannotRelease` |
| An old release cannot clear a newer claim by the same owner | `StaleReleaseCannotClearLaterClaimBySameOwner` |
| Unique recurring execution instant | `DatabaseRejectsDuplicateCronExecutionInstant` |
| Immutable scope and no ambient tenant switch | `MutatedStoreScopeIsRejectedBeforeOpeningSession`, `AmbientTenantRoutingIsRejected` |
| Cancellation and ambiguous claim outcomes | `CancelledCallDoesNotOpenSessionOrMutate`, `CancellationAfterDispatchDoesNotBecomeAnEmptyLostClaim` |
| A claim needs a returned row | `NoReturnedClaimRowMeansNoWinner` |
| Reject invalid claim state/owner | `ClaimsRejectTerminalTargetBeforeDispatch`, `ClaimsRejectEmptyOwnerBeforeDispatch` |
| Own validated arrays before awaiting a session | `InsertOwnsValidatedSnapshotBeforeOpeningSession` |
| Reject scope changes during asynchronous session opening | `ScopeChangeWhileOpeningCannotReachPersistence` |

The first boundary run had two behavioral failures for missing owner/target
validation; a separate pre-fix test proved ambiguous cancellation lacked a
distinct outcome. Real database tests then exposed the reserved field name and
the `NULL`/`NONE` mismatch in optional lock fields. Corrections are confined to
this new provider and its fixtures, not Sable or the third-party driver.
Additional review tests reproduced mutable-input writes and stale same-owner
release; snapshot ownership and acknowledged-version fencing now pass.

Reproduction in the ContractorAI development checkout, from its root:

```powershell
$source = 'D:/proj/microbians/ContractorAI/AeroCMS/AeroDB/src'
$output = 'D:/proj/microbians/ContractorAI/artifacts/tickerq-provider-20261023/build'
dotnet restore Aero/Tests/Aero.TickerQ.SurrealDB.Tests/Aero.TickerQ.SurrealDB.Tests.csproj -p:AeroTickerQSableSourceRoot=$source -p:ContractorAiLocalSourceGraph=true -p:UseArtifactsOutput=true -p:ArtifactsPath=$output -m:1
dotnet build Aero/Tests/Aero.TickerQ.SurrealDB.Tests/Aero.TickerQ.SurrealDB.Tests.csproj --no-restore -c Release -m:1 -p:AeroTickerQSableSourceRoot=$source -p:ContractorAiLocalSourceGraph=true -p:UseArtifactsOutput=true -p:ArtifactsPath=$output
dotnet exec "$output/bin/Aero.TickerQ.SurrealDB.Tests/release/Aero.TickerQ.SurrealDB.Tests.dll" --minimum-expected-tests 17 --maximum-parallel-tests 1 --timeout 4m --output Detailed
```

The optional source path is for local debugging. With that property absent the
project references the centrally versioned Sable package. The separate package
consumer restore failed with NU1102 resolving Sable 0.0.9.7-alpha. Therefore no
package-mode build or test passed; do not infer those from source-mode tests.

The host must treat its supplied store configuration as immutable. Checks
before and after opening detect configuration changes; they do not prevent
other trusted host code from concurrently mutating Sable's public options.
This is an ownership contract, not a security boundary against code that already
owns the store. A final provider constructor/lifetime contract remains part of
the next review.

## Remaining work and decision

TickerQ's 10.2.2 persistence interface has 34 methods. Its internal state setters
are available to its own EF assembly but not Aero. The proposed exact-version
static `UnsafeAccessor` bridge awaits user approval. No bridge has been added.
Public `IServiceCollection` registration can avoid internal DI hooks.

After that decision: conversion/signature tests; full CRUD and allowlisted
server-side predicate translation; normalized child graphs and transactions;
cron migration/occurrences; context/result updates; public registration and
real manager tests; independent review and package consumer verification.

10.2.2 does not carry an acquisition generation or worker heartbeat. Do not
silently implement automatic `InProgress` expiry/re-execution. Exact-owner
recovery needs explicit semantics and tests before adoption.

## Dependency gate

Restore reports NU1903 for Newtonsoft.Json 10.0.2 via the existing
`Aero.Core → WindowsAzure.Storage` dependency chain. This new code does not
reference Newtonsoft.Json directly and does not use it. The separate existing
Azure migration must be adopted/reconciled before calling this graph release
ready. No dependency repair or live activation is bundled here.
