using Shouldly;
using TickerQ.Utilities.Enums;
using TUnit.Core;

namespace Aero.TickerQ.SurrealDB.Tests;

public sealed class SurrealStorageTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 24, 3, 0, 0, TimeSpan.Zero);

    private static TimeTickerRecord Time(Guid id) => new()
    {
        Id = id, FunctionName = "test-function", Request = [0, 128, 255, 13],
        CreatedAt = Now, UpdatedAt = Now, CreatedOn = Now, ExecutionTime = Now
    };

    [Test]
    public async Task NativeRequestAndUtcStateSurviveNewStoreAndRemainScopeIsolated()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = timeout.Token;
        await using var server = await DisposableSurrealServer.StartAsync(ct);
        var id = Guid.NewGuid();
        await using (var first = await server.OpenAsync("restart_scope", ct))
        {
            await new SurrealTickerDatabase(first).InsertAsync([Time(id)], new TimeTickerRecordValidator(), ct);
            await using var session = await first.LightweightSessionAsync(ct);
            var results = await session.RawQueryAsync<bool>("SELECT VALUE type::is_bytes(request) FROM tickerq_time;", null, ct);
            results.ShouldBe([true]);
        }
        await using var restarted = await server.OpenAsync("restart_scope", ct);
        var loaded = await new SurrealTickerDatabase(restarted).LoadAsync<TimeTickerRecord>(id, ct);
        loaded.ShouldNotBeNull();
        loaded.Request.ShouldBe(new byte[] { 0, 128, 255, 13 });
        loaded.ExecutionTime.ShouldBe(Now);
        loaded.Status.ShouldBe(TickerStatus.Idle);
        await using var otherScope = await server.OpenAsync("other_scope", ct);
        (await new SurrealTickerDatabase(otherScope).LoadAsync<TimeTickerRecord>(id, ct)).ShouldBeNull();
    }

    [Test]
    public async Task CompetingClaimsHaveOneWinnerAndForeignOwnerCannotRelease()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = timeout.Token;
        await using var server = await DisposableSurrealServer.StartAsync(ct);
        await using var store = await server.OpenAsync("claim_scope", ct);
        var database = new SurrealTickerDatabase(store);
        var id = Guid.NewGuid();
        await database.InsertAsync([Time(id)], new TimeTickerRecordValidator(), ct);
        var before = (await database.LoadAsync<TimeTickerRecord>(id, ct))!;
        var competing = await Task.WhenAll(
            database.ClaimAsync<TimeTickerRecord>(id, before.Version, "node-a", Now.AddSeconds(1), TickerStatus.Queued, ct),
            database.ClaimAsync<TimeTickerRecord>(id, before.Version, "node-b", Now.AddSeconds(1), TickerStatus.Queued, ct));
        competing.Sum(rows => rows.Length).ShouldBe(1);
        var winner = competing.SelectMany(rows => rows).Single();
        winner.Version.ShouldBe(before.Version + 1);
        var foreign = winner.LockHolder == "node-a" ? "node-b" : "node-a";
        (await database.ReleaseClaimAsync<TimeTickerRecord>(id, winner.Version, foreign, Now.AddSeconds(2), ct)).ShouldBeEmpty();
        var stillOwned = (await database.LoadAsync<TimeTickerRecord>(id, ct))!;
        stillOwned.LockHolder.ShouldBe(winner.LockHolder);
        stillOwned.Status.ShouldBe(TickerStatus.Queued);
        (await database.ReleaseClaimAsync<TimeTickerRecord>(id, winner.Version, winner.LockHolder!, Now.AddSeconds(3), ct)).Length.ShouldBe(1);
        var released = (await database.LoadAsync<TimeTickerRecord>(id, ct))!;
        released.Status.ShouldBe(TickerStatus.Idle);
        released.LockHolder.ShouldBeNull();
        // An executing call is not an abandoned queued claim. Ordinary release
        // must not make it runnable again while user code may still be running.
        var executing = (await database.ClaimAsync<TimeTickerRecord>(id, released.Version,
            winner.LockHolder!, Now.AddSeconds(4), TickerStatus.InProgress, ct)).Single();
        (await database.ReleaseClaimAsync<TimeTickerRecord>(id, executing.Version,
            winner.LockHolder!, Now.AddSeconds(5), ct)).ShouldBeEmpty();
        (await database.LoadAsync<TimeTickerRecord>(id, ct))!.Status.ShouldBe(TickerStatus.InProgress);
    }

    [Test]
    public async Task DatabaseRejectsDuplicateCronExecutionInstant()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = timeout.Token;
        await using var server = await DisposableSurrealServer.StartAsync(ct);
        await using var store = await server.OpenAsync("occurrence_scope", ct);
        var database = new SurrealTickerDatabase(store);
        var definition = Guid.NewGuid();
        CronTickerOccurrenceRecord Occurrence() => new()
        {
            Id = Guid.NewGuid(), CronTickerId = definition, ExecutionTime = Now,
            CreatedAt = Now, UpdatedAt = Now, CreatedOn = Now
        };
        var first = Occurrence();
        await database.InsertAsync([first], new CronTickerOccurrenceRecordValidator(), ct);
        await Should.ThrowAsync<Exception>(() => database.InsertAsync([Occurrence()], new CronTickerOccurrenceRecordValidator(), ct));
        var persisted = await database.ReadAsync<CronTickerOccurrenceRecord>(null, ct);
        persisted.Length.ShouldBe(1);
        persisted[0].Id.ShouldBe(first.Id);
    }

    [Test]
    public async Task StaleReleaseCannotClearLaterClaimBySameOwner()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = timeout.Token;
        await using var server = await DisposableSurrealServer.StartAsync(ct);
        await using var store = await server.OpenAsync("stale_release_scope", ct);
        var database = new SurrealTickerDatabase(store);
        var id = Guid.NewGuid();
        await database.InsertAsync([Time(id)], new TimeTickerRecordValidator(), ct);
        var initial = (await database.LoadAsync<TimeTickerRecord>(id, ct))!;
        var first = (await database.ClaimAsync<TimeTickerRecord>(id, initial.Version, "same-owner", Now.AddSeconds(1), TickerStatus.Queued, ct)).Single();
        var released = (await database.ReleaseClaimAsync<TimeTickerRecord>(id, first.Version, "same-owner", Now.AddSeconds(2), ct)).Single();
        var second = (await database.ClaimAsync<TimeTickerRecord>(id, released.Version, "same-owner", Now.AddSeconds(3), TickerStatus.Queued, ct)).Single();
        (await database.ReleaseClaimAsync<TimeTickerRecord>(id, first.Version, "same-owner", Now.AddSeconds(4), ct)).ShouldBeEmpty();
        var retained = (await database.LoadAsync<TimeTickerRecord>(id, ct))!;
        retained.Version.ShouldBe(second.Version);
        retained.LockHolder.ShouldBe("same-owner");
        retained.Status.ShouldBe(TickerStatus.Queued);
    }
}
