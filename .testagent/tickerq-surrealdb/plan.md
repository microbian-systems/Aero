# Verification plan

1. Record validators: valid UTC rows; malformed IDs, function, retries and
   non-UTC times rejected; native binary storage round-trips.
2. Persistence contracts: time/cron CRUD, expression filtering, stable
   pagination, normalized children, cascade rollback.
3. Competing providers: one claim wins, another owner cannot release it,
   terminal work is not reclaimed, pre-cancelled requests do not mutate.
4. Cron occurrence uniqueness, code-definition replay and restart recovery.
5. Public registration ordering, borrowed-store disposal and manager calls.
6. Independent review of exact assertions and failure evidence.

Pending: approval of the bounded state-setter bridge; acquisition-generation
limitations of TickerQ 10.2.2 must be explicit rather than hidden by a lease.
