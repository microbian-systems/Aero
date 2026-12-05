namespace Aero.TickerQ.SurrealDB;

/// <summary>Explicit value ownership at the asynchronous persistence boundary.</summary>
internal static class RecordSnapshots
{
    internal static T Copy<T>(T source) where T : TickerRecord
    {
        ArgumentNullException.ThrowIfNull(source);
        TickerRecord copy = source switch
        {
            TimeTickerRecord time => new TimeTickerRecord
            {
                FunctionName = time.FunctionName, Description = time.Description, InitIdentifier = time.InitIdentifier,
                Status = time.Status, LockHolder = time.LockHolder, Request = time.Request?.ToArray()!,
                ExecutionTime = time.ExecutionTime, LockedAt = time.LockedAt, ExecutedAt = time.ExecutedAt,
                ExceptionMessage = time.ExceptionMessage, SkippedReason = time.SkippedReason,
                ElapsedTime = time.ElapsedTime, Retries = time.Retries, RetryCount = time.RetryCount,
                RetryIntervals = time.RetryIntervals?.ToArray()!, ParentId = time.ParentId, RunCondition = time.RunCondition
            },
            CronTickerRecord cron => new CronTickerRecord
            {
                FunctionName = cron.FunctionName, Description = cron.Description, InitIdentifier = cron.InitIdentifier,
                Expression = cron.Expression, Request = cron.Request?.ToArray()!, Retries = cron.Retries,
                RetryIntervals = cron.RetryIntervals?.ToArray()!, IsEnabled = cron.IsEnabled
            },
            CronTickerOccurrenceRecord occurrence => new CronTickerOccurrenceRecord
            {
                CronTickerId = occurrence.CronTickerId, ExecutionTime = occurrence.ExecutionTime,
                Status = occurrence.Status, LockHolder = occurrence.LockHolder, LockedAt = occurrence.LockedAt,
                ExecutedAt = occurrence.ExecutedAt, ExceptionMessage = occurrence.ExceptionMessage,
                SkippedReason = occurrence.SkippedReason, ElapsedTime = occurrence.ElapsedTime, RetryCount = occurrence.RetryCount
            },
            _ => throw new NotSupportedException("Only explicit scheduler records can cross this boundary.")
        };
        copy.Id = source.Id;
        copy.Version = source.Version;
        copy.CreatedOn = source.CreatedOn;
        copy.ModifiedOn = source.ModifiedOn;
        copy.CreatedBy = source.CreatedBy;
        copy.ModifiedBy = source.ModifiedBy;
        copy.CreatedAt = source.CreatedAt;
        copy.UpdatedAt = source.UpdatedAt;
        return (T)copy;
    }
}
