# Storage checkpoint status

Build: passed, .NET SDK 10.0.402, source-mode Sable.
Tests: 17 passed, 0 failed, 0 skipped; native TUnit executable, including four
disposable Docker tests. No fixture containers remain.

Evidence (ContractorAI root):
`artifacts/tickerq-provider-20261023/storage-final-build.log`
`artifacts/tickerq-provider-20261023/storage-final-tests.log`

Behavioral RED evidence:
`boundary-red-tests.log` (2 missing input validation guards),
`boundary-outcome-red-tests.log` (ambiguous post-dispatch cancellation).
Database RED evidence: `storage-tests.log` (reserved function field),
`storage-ws-tests.log` (optional lock field NULL/NONE mismatch).
Review RED evidence: `snapshot-red-tests.log` (2 failures),
`stale-release-red-tests.log` (1 failure). Corrected snapshot and release-version
tests passed in the current 17-test run.

Completed: typed shape/validation, binary restart/isolation, competing claims,
foreign-owner release and unique cron occurrences. Full scheduler adapter,
query translation, CRUD/graphs/context updates and DI remain unimplemented.
Architectural answer pending for the exact-version internal-setter adapter.

Review corrections: release now consumes the acknowledged claim version and
owner, and stale same-owner release is covered by a real database test. Normal
release intentionally refuses InProgress work; the competing-claim integration
test now asserts it remains executing. Input records/arrays are copied before
validation/await, and configuration is rechecked after session opening. Host
configuration immutability remains an explicit ownership precondition, not a
claim to protect against other trusted code holding the same store.

Known inherited gate: NU1903 Newtonsoft.Json 10.0.2 through Aero.Core's legacy
Azure dependency. No direct use or broader package repair added here.
Package-mode restore also fails NU1102 for the centrally pinned Sable package;
no package-consumer acceptance is claimed.

No commits, parent gitlinks, driver edits, live activation or paid calls.
