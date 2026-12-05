using AeroDB.Sable;
using NSubstitute;
using Shouldly;
using TickerQ.Utilities.Enums;
using TUnit.Core;

namespace Aero.TickerQ.SurrealDB.Tests;

public sealed class StorageBoundaryTests
{
    private static (IDocumentStore Store, StoreOptions Options, IDocumentSession Session) Fixture()
    {
        var options = new StoreOptions { Namespace = "scheduler_app", Database = "jobs" };
        var store = Substitute.For<IDocumentStore>();
        var session = Substitute.For<IDocumentSession>();
        store.Options.Returns(options);
        session.TenantId.Returns((string?)null);
        store.LightweightSessionAsync(Arg.Any<CancellationToken>()).Returns(session);
        session.RawQueryAsync<TimeTickerRecord>(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object?>>(), Arg.Any<CancellationToken>())
            .Returns(new List<TimeTickerRecord>());
        return (store, options, session);
    }

    [Test]
    public async Task CancelledCallDoesNotOpenSessionOrMutate()
    {
        var (store, _, _) = Fixture();
        var database = new SurrealTickerDatabase(store);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Should.ThrowAsync<OperationCanceledException>(() => database.ClaimAsync<TimeTickerRecord>(
            Guid.NewGuid(), 1, "worker-a", DateTimeOffset.UtcNow, TickerStatus.Queued, cancellation.Token));
        await store.DidNotReceive().LightweightSessionAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task MutatedStoreScopeIsRejectedBeforeOpeningSession()
    {
        var (store, options, _) = Fixture();
        var database = new SurrealTickerDatabase(store);
        options.Database = "another_customer";
        await Should.ThrowAsync<InvalidOperationException>(() => database.LoadAsync<TimeTickerRecord>(Guid.NewGuid(), default));
        await store.DidNotReceive().LightweightSessionAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void AmbientTenantRoutingIsRejected()
    {
        var (store, options, _) = Fixture();
        options.TenancyStyle = TenancyStyle.DatabasePerTenant;
        Should.Throw<InvalidOperationException>(() => new SurrealTickerDatabase(store));
    }

    [Test]
    public async Task NoReturnedClaimRowMeansNoWinner()
    {
        var (store, _, session) = Fixture();
        var database = new SurrealTickerDatabase(store);
        var rows = await database.ClaimAsync<TimeTickerRecord>(Guid.NewGuid(), 1, "worker-a",
            DateTimeOffset.UtcNow, TickerStatus.Queued, default);
        rows.ShouldBeEmpty();
        await session.Received(1).RawQueryAsync<TimeTickerRecord>(
            Arg.Is<string>(sql => sql.Contains("version = $version") && sql.EndsWith("RETURN AFTER;")),
            Arg.Is<IReadOnlyDictionary<string, object?>>(p => (string)p["owner"]! == "worker-a" && (long)p["version"]! == 1),
            Arg.Any<CancellationToken>());
        await store.DidNotReceive().DisposeAsync();
    }

    [Test]
    public async Task ClaimsRejectTerminalTargetBeforeDispatch()
    {
        var (store, _, _) = Fixture();
        var database = new SurrealTickerDatabase(store);
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => database.ClaimAsync<TimeTickerRecord>(
            Guid.NewGuid(), 1, "worker-a", DateTimeOffset.UtcNow, TickerStatus.Done, default));
        await store.DidNotReceive().LightweightSessionAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ClaimsRejectEmptyOwnerBeforeDispatch()
    {
        var (store, _, _) = Fixture();
        var database = new SurrealTickerDatabase(store);
        await Should.ThrowAsync<ArgumentException>(() => database.ClaimAsync<TimeTickerRecord>(
            Guid.NewGuid(), 1, " ", DateTimeOffset.UtcNow, TickerStatus.Queued, default));
        await store.DidNotReceive().LightweightSessionAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CancellationAfterDispatchDoesNotBecomeAnEmptyLostClaim()
    {
        var (store, _, session) = Fixture();
        session.RawQueryAsync<TimeTickerRecord>(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object?>>(), Arg.Any<CancellationToken>())
            .Returns<Task<List<TimeTickerRecord>>>(_ => throw new OperationCanceledException("Synthetic transport interruption."));
        var database = new SurrealTickerDatabase(store);
        var failure = await Should.ThrowAsync<Exception>(() => database.ClaimAsync<TimeTickerRecord>(
            Guid.NewGuid(), 1, "worker-a", DateTimeOffset.UtcNow, TickerStatus.Queued, default));
        failure.GetType().Name.ShouldBe("SurrealTickerMutationOutcomeUnknownException");
        await session.Received(1).RawQueryAsync<TimeTickerRecord>(Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, object?>>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task InsertOwnsValidatedSnapshotBeforeOpeningSession()
    {
        var (store, _, session) = Fixture();
        var opening = new TaskCompletionSource<IDocumentSession>(TaskCreationOptions.RunContinuationsAsynchronously);
        store.LightweightSessionAsync(Arg.Any<CancellationToken>()).Returns(opening.Task);
        TimeTickerRecord[]? captured = null;
        session.When(s => s.Insert(Arg.Any<TimeTickerRecord[]>())).Do(call => captured = call.Arg<TimeTickerRecord[]>());
        session.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);
        var original = new TimeTickerRecord { FunctionName = "original", Request = [1, 2], RetryIntervals = [10] };
        var pending = new SurrealTickerDatabase(store).InsertAsync([original], new TimeTickerRecordValidator(), default);
        original.FunctionName = "";
        original.Request[0] = 255;
        original.RetryIntervals[0] = 0;
        opening.SetResult(session);
        await pending;
        captured.ShouldNotBeNull();
        captured[0].ShouldNotBeSameAs(original);
        captured[0].FunctionName.ShouldBe("original");
        captured[0].Request.ShouldBe(new byte[] { 1, 2 });
        captured[0].RetryIntervals.ShouldBe(new[] { 10 });
    }

    [Test]
    public async Task ScopeChangeWhileOpeningCannotReachPersistence()
    {
        var (store, options, session) = Fixture();
        var opening = new TaskCompletionSource<IDocumentSession>(TaskCreationOptions.RunContinuationsAsynchronously);
        store.LightweightSessionAsync(Arg.Any<CancellationToken>()).Returns(opening.Task);
        var pending = new SurrealTickerDatabase(store).LoadAsync<TimeTickerRecord>(Guid.NewGuid(), default);
        options.Namespace = "changed_while_opening";
        opening.SetResult(session);
        await Should.ThrowAsync<InvalidOperationException>(() => pending);
        await session.DidNotReceive().LoadAsync<TimeTickerRecord>(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await session.Received(1).DisposeAsync();
    }
}
