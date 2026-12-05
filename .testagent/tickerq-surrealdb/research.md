# Bounded target inventory

Requested: a reusable SurrealDB TickerQ persistence provider in Aero, based on
develop, using EF Core and MongoDB providers as references. The exact 10.2.2
published contract, not upstream main, is authoritative.

Targets: `src/Aero.TickerQ.SurrealDB` and
`Tests/Aero.TickerQ.SurrealDB.Tests`. Existing Aero tests use native TUnit
executables, Shouldly and NSubstitute. Database tests must create disposable
Docker resources and never use the running application's database.

Acceptance checklist:

- Typed record persistence with native request bytes and UTC timestamps.
- Standard time/cron entities and occurrences; no speculative custom models.
- Atomic competing claims; foreign owners cannot release/complete work.
- Unique recurring occurrences and correct retry/status updates.
- Durable restart and scope isolation.
- Transactional graph/delete operations, cancellation and uncertain writes.
- Public registration without replacing the application's store or using a
  second service provider; explicit lifetime ownership.
- No upstream edits, commits, parent pins, live startup or paid calls.

The internal state-setter compatibility bridge awaits an architectural answer.
No test may claim complete scheduler integration while that remains pending.
