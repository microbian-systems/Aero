using System.Linq.Expressions;
using AeroDB.Sable;
using FluentValidation;
using TickerQ.Utilities.Enums;

namespace Aero.TickerQ.SurrealDB;

/// <summary>
/// Fixed-scope scheduler storage. This object borrows its store; it never disposes,
/// reconfigures, authenticates or switches the host's connection.
/// </summary>
internal sealed class SurrealTickerDatabase
{
    private readonly IDocumentStore _store;
    private readonly string _namespace;
    private readonly string _database;
    private readonly string _endpoint;

    internal SurrealTickerDatabase(IDocumentStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
        _namespace = store.Options.Namespace ?? throw new ArgumentException("A fixed namespace is required.", nameof(store));
        _database = store.Options.Database ?? throw new ArgumentException("A fixed database is required.", nameof(store));
        _endpoint = store.Options.Endpoint;
        EnsureScope();
    }

    private void EnsureScope()
    {
        if (string.IsNullOrWhiteSpace(_namespace) || string.IsNullOrWhiteSpace(_database) ||
            _store.Options.Namespace != _namespace || _store.Options.Database != _database || _store.Options.Endpoint != _endpoint ||
            _store.Options.TenancyStyle is not (TenancyStyle.Single or TenancyStyle.None) ||
            _store.Options.EnumStorage != EnumStorage.AsString)
            throw new InvalidOperationException("TickerQ requires an immutable, fixed-scope Sable store.");
    }

    private async Task<IDocumentSession> OpenAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        EnsureScope();
        var session = await _store.LightweightSessionAsync(ct).ConfigureAwait(false);
        try
        {
            EnsureScope();
            ct.ThrowIfCancellationRequested();
            if (session.TenantId is not null)
                throw new InvalidOperationException("TickerQ cannot borrow a tenant-switched session.");
            return session;
        }
        catch
        {
            await session.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    internal async Task<T?> LoadAsync<T>(Guid id, CancellationToken ct) where T : TickerRecord
    {
        await using var session = await OpenAsync(ct).ConfigureAwait(false);
        return await session.LoadAsync<T>(id, ct).ConfigureAwait(false);
    }

    internal async Task<T[]> ReadAsync<T>(Expression<Func<T, bool>>? predicate, CancellationToken ct) where T : TickerRecord
    {
        await using var session = await OpenAsync(ct).ConfigureAwait(false);
        var query = session.Query<T>();
        if (predicate is not null) query = (ISableQueryable<T>)query.Where(predicate);
        return (await query.ToListAsync(ct).ConfigureAwait(false)).ToArray();
    }

    internal async Task InsertAsync<T>(IReadOnlyCollection<T> records, IValidator<T> validator, CancellationToken ct) where T : TickerRecord
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(validator);
        var snapshot = records.Select(RecordSnapshots.Copy).ToArray();
        foreach (var record in snapshot) validator.ValidateAndThrow(record);
        await using var session = await OpenAsync(ct).ConfigureAwait(false);
        session.Insert(snapshot);
        await session.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    // The returned rows are the claim acknowledgement. An empty result is a
    // lost race, never permission to dispatch a previously selected candidate.
    internal Task<T[]> ClaimAsync<T>(Guid id, long version, string owner, DateTimeOffset now,
        TickerStatus status, CancellationToken ct) where T : TickerRecord
    {
        ct.ThrowIfCancellationRequested();
        ValidateOwnerAndTime(owner, now);
        if (id == Guid.Empty) throw new ArgumentException("A ticker identity is required.", nameof(id));
        if (version < 0) throw new ArgumentOutOfRangeException(nameof(version));
        if (status is not (TickerStatus.Queued or TickerStatus.InProgress))
            throw new ArgumentOutOfRangeException(nameof(status));
        return MutateAsync<T>(
            "SET lock_holder = $owner, locked_at = $now, updated_at = $now, " +
            "status = $target, version += 1 WHERE id = type::record($table, $id) " +
            "AND version = $version AND status IN [$idle, $queued] " +
            "AND (lock_holder = NONE OR lock_holder = NULL)",
            new Dictionary<string, object?>
            {
                ["id"] = id, ["version"] = version, ["owner"] = owner,
                ["now"] = now, ["target"] = status.ToString(),
                ["idle"] = nameof(TickerStatus.Idle), ["queued"] = nameof(TickerStatus.Queued)
            }, ct);
    }

    internal Task<T[]> ReleaseClaimAsync<T>(Guid id, long acknowledgedVersion, string owner, DateTimeOffset now, CancellationToken ct) where T : TickerRecord
    {
        ct.ThrowIfCancellationRequested();
        ValidateOwnerAndTime(owner, now);
        if (id == Guid.Empty) throw new ArgumentException("A ticker identity is required.", nameof(id));
        if (acknowledgedVersion < 0) throw new ArgumentOutOfRangeException(nameof(acknowledgedVersion));
        return MutateAsync<T>(
            "SET lock_holder = NONE, locked_at = NONE, status = $idle, updated_at = $now, version += 1 " +
            "WHERE lock_holder = $owner AND status IN [$idle, $queued] " +
            "AND id = type::record($table, $id) AND version = $version",
            new Dictionary<string, object?>
            {
                ["owner"] = owner, ["now"] = now, ["idle"] = nameof(TickerStatus.Idle),
                ["queued"] = nameof(TickerStatus.Queued), ["id"] = id, ["version"] = acknowledgedVersion
            }, ct);
    }

    private static void ValidateOwnerAndTime(string owner, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        if (owner.Length > 200 || owner.Any(char.IsControl)) throw new ArgumentException("Invalid scheduler owner.", nameof(owner));
        if (now.Offset != TimeSpan.Zero || now == DateTimeOffset.MinValue)
            throw new ArgumentException("A UTC instant is required.", nameof(now));
    }

    private async Task<T[]> MutateAsync<T>(string clause, Dictionary<string, object?> parameters, CancellationToken ct) where T : TickerRecord
    {
        ct.ThrowIfCancellationRequested();
        await using var session = await OpenAsync(ct).ConfigureAwait(false);
        var table = Table<T>();
        parameters.Add("table", table);
        // All SQL identifiers and clauses are provider-owned constants; values
        // are bound parameters. No transport-level retry is safe for a claim.
        ct.ThrowIfCancellationRequested();
        try
        {
            return (await session.RawQueryAsync<T>($"UPDATE {table} {clause} RETURN AFTER;", parameters, ct)
                .ConfigureAwait(false)).ToArray();
        }
        catch (Exception exception) when (exception is OperationCanceledException or TimeoutException or IOException)
        {
            throw new SurrealTickerMutationOutcomeUnknownException(exception);
        }
    }

    private static string Table<T>() where T : TickerRecord =>
        typeof(T) == typeof(TimeTickerRecord) ? TickerQSurrealSchema.Times :
        typeof(T) == typeof(CronTickerRecord) ? TickerQSurrealSchema.Crons :
        typeof(T) == typeof(CronTickerOccurrenceRecord) ? TickerQSurrealSchema.Occurrences :
        throw new NotSupportedException("Only explicit scheduler record mappings are supported.");
}

/// <summary>A dispatched mutation has no confirmed outcome. Reconcile; do not blindly retry or execute selected work.</summary>
public sealed class SurrealTickerMutationOutcomeUnknownException : Exception
{
    internal SurrealTickerMutationOutcomeUnknownException(Exception cause)
        : base("The scheduler mutation outcome is unknown; reconcile before further execution.", cause) { }
}
