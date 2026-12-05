using Aero.Core.Entities;
using AeroDB.Sable;
using System.Text.Json.Serialization;
using TickerQ.Utilities.Enums;

namespace Aero.TickerQ.SurrealDB;

/// <summary>Common persisted state for the TickerQ 10.2.2 public contract.</summary>
internal abstract class TickerRecord : SableDocumentGuid, IEntity<Guid>, IVersioned
{
    public long Version { get; set; }
    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ModifiedOn { get; set; }
    public string CreatedBy { get; set; } = "";
    public string ModifiedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Normalized persisted shape of TickerQ's time ticker; child links are records, not nested documents.</summary>
internal sealed class TimeTickerRecord : TickerRecord
{
    public string FunctionName { get; set; } = "";
    public string Description { get; set; } = "";
    public string InitIdentifier { get; set; } = "";
    public TickerStatus Status { get; set; }
    public string? LockHolder { get; set; }
    public byte[] Request { get; set; } = [];
    public DateTimeOffset? ExecutionTime { get; set; }
    public DateTimeOffset? LockedAt { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public string? ExceptionMessage { get; set; }
    public string? SkippedReason { get; set; }
    public long ElapsedTime { get; set; }
    public int Retries { get; set; }
    public int RetryCount { get; set; }
    public int[] RetryIntervals { get; set; } = [];
    public Guid? ParentId { get; set; }
    public RunCondition? RunCondition { get; set; }
}

/// <summary>Normalized persisted shape of TickerQ's cron definition.</summary>
internal sealed class CronTickerRecord : TickerRecord
{
    public string FunctionName { get; set; } = "";
    public string Description { get; set; } = "";
    public string InitIdentifier { get; set; } = "";
    public string Expression { get; set; } = "";
    public byte[] Request { get; set; } = [];
    public int Retries { get; set; }
    public int[] RetryIntervals { get; set; } = [];
    public bool IsEnabled { get; set; } = true;
}

/// <summary>One normalized cron occurrence. The schema owns uniqueness of CronTickerId plus ExecutionTime.</summary>
internal sealed class CronTickerOccurrenceRecord : TickerRecord
{
    public TickerStatus Status { get; set; }
    public string? LockHolder { get; set; }
    public DateTimeOffset ExecutionTime { get; set; }
    public Guid CronTickerId { get; set; }
    public DateTimeOffset? LockedAt { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public string? ExceptionMessage { get; set; }
    public string? SkippedReason { get; set; }
    public long ElapsedTime { get; set; }
    public int RetryCount { get; set; }
}

[JsonSerializable(typeof(TimeTickerRecord))]
[JsonSerializable(typeof(CronTickerRecord))]
[JsonSerializable(typeof(CronTickerOccurrenceRecord))]
internal partial class TickerQSurrealJsonContext : JsonSerializerContext;
