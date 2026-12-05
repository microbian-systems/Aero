using FluentValidation;
using System.Linq.Expressions;

namespace Aero.TickerQ.SurrealDB;

/// <summary>Shared strict validation for persisted TickerQ provider records.</summary>
internal abstract class TickerRecordValidator<TRecord> : AbstractValidator<TRecord> where TRecord : TickerRecord
{
    protected TickerRecordValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty);
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CreatedOn).Must(BeUtc);
        RuleFor(x => x.ModifiedOn).Must(BeNullableUtc);
        RuleFor(x => x.CreatedAt).Must(BeUtc);
        RuleFor(x => x.UpdatedAt).Must(BeUtc);
    }

    protected static bool BeUtc(DateTimeOffset value) => value != DateTimeOffset.MinValue && value.Offset == TimeSpan.Zero;
    protected static bool BeNullableUtc(DateTimeOffset? value) => !value.HasValue || BeUtc(value.Value);
    protected void ValidateFunction(Expression<Func<TRecord, string>> selector) => RuleFor(selector).NotEmpty().MaximumLength(200);
    protected void ValidateRetries(Expression<Func<TRecord, int>> selector) => RuleFor(selector).GreaterThanOrEqualTo(0);
    protected void ValidateRetryIntervals(Expression<Func<TRecord, int[]>> selector) => RuleFor(selector).Must(intervals =>
        intervals is null || (intervals.Length <= 100 && intervals.All(interval => interval > 0)));
}

internal sealed class TimeTickerRecordValidator : TickerRecordValidator<TimeTickerRecord>
{
    public TimeTickerRecordValidator()
    {
        ValidateFunction(x => x.FunctionName);
        ValidateRetries(x => x.Retries);
        ValidateRetries(x => x.RetryCount);
        ValidateRetryIntervals(x => x.RetryIntervals);
        RuleFor(x => x.ExecutionTime).Must(BeNullableUtc);
        RuleFor(x => x.LockedAt).Must(BeNullableUtc);
        RuleFor(x => x.ExecutedAt).Must(BeNullableUtc);
        RuleFor(x => x.ParentId).Must(value => !value.HasValue || value.Value != Guid.Empty);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.RunCondition).IsInEnum().When(x => x.RunCondition.HasValue);
        RuleFor(x => x.ElapsedTime).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CronTickerRecordValidator : TickerRecordValidator<CronTickerRecord>
{
    public CronTickerRecordValidator()
    {
        ValidateFunction(x => x.FunctionName);
        RuleFor(x => x.Expression).NotEmpty().MaximumLength(200);
        ValidateRetries(x => x.Retries);
        ValidateRetryIntervals(x => x.RetryIntervals);
    }
}

internal sealed class CronTickerOccurrenceRecordValidator : TickerRecordValidator<CronTickerOccurrenceRecord>
{
    public CronTickerOccurrenceRecordValidator()
    {
        RuleFor(x => x.CronTickerId).NotEqual(Guid.Empty);
        RuleFor(x => x.ExecutionTime).Must(BeUtc);
        RuleFor(x => x.LockedAt).Must(BeNullableUtc);
        RuleFor(x => x.ExecutedAt).Must(BeNullableUtc);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ElapsedTime).GreaterThanOrEqualTo(0);
        RuleFor(x => x.RetryCount).GreaterThanOrEqualTo(0);
    }
}
