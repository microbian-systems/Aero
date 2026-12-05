using Aero.TickerQ.SurrealDB;
using Shouldly;
using TUnit.Core;

namespace Aero.TickerQ.SurrealDB.Tests;

public sealed class RecordValidationTests
{
    private static readonly DateTimeOffset Utc = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

    private static TimeTickerRecord ValidTime(byte[]? request = null) => new()
    {
        Id = Guid.NewGuid(), Version = 0, CreatedOn = Utc, CreatedAt = Utc, UpdatedAt = Utc,
        FunctionName = "scheduled-cleanup", Request = request ?? [1, 2, 3], RetryIntervals = [5, 60]
    };

    [Test]
    public void TimeTickerAcceptsUtcStateAndDoesNotMutateNativeRequest()
    {
        var request = new byte[] { 7, 8, 9 };
        var record = ValidTime(request);
        var result = new TimeTickerRecordValidator().Validate(record);
        result.IsValid.ShouldBeTrue();
        ReferenceEquals(request, record.Request).ShouldBeTrue();
        record.Request.ShouldBe([7, 8, 9]);
    }

    [Test]
    public void TimeTickerRejectsLocalTimestampAndInvalidRetryState()
    {
        var record = ValidTime();
        record.ExecutionTime = new DateTimeOffset(2026, 10, 23, 7, 0, 0, TimeSpan.FromHours(-5));
        record.RetryIntervals = [0];
        record.Retries = -1;
        var result = new TimeTickerRecordValidator().Validate(record);
        result.IsValid.ShouldBeFalse();
        var properties = result.Errors.Select(error => error.PropertyName);
        properties.ShouldContain(nameof(TimeTickerRecord.ExecutionTime));
        properties.ShouldContain(nameof(TimeTickerRecord.RetryIntervals));
        properties.ShouldContain(nameof(TimeTickerRecord.Retries));
    }

    [Test]
    public void CronTickerRequiresBoundedFunctionExpressionAndPositiveIntervals()
    {
        var record = new CronTickerRecord
        {
            Id = Guid.NewGuid(), Version = 1, CreatedOn = Utc, CreatedAt = Utc, UpdatedAt = Utc,
            FunctionName = "", Expression = "", RetryIntervals = [1, 0]
        };
        var result = new CronTickerRecordValidator().Validate(record);
        result.IsValid.ShouldBeFalse();
        var properties = result.Errors.Select(error => error.PropertyName);
        properties.ShouldContain(nameof(CronTickerRecord.FunctionName));
        properties.ShouldContain(nameof(CronTickerRecord.Expression));
        properties.ShouldContain(nameof(CronTickerRecord.RetryIntervals));
    }

    [Test]
    public void CronOccurrenceRequiresIdsAndUtcExecutionSnapshot()
    {
        var record = new CronTickerOccurrenceRecord
        {
            Id = Guid.Empty, CronTickerId = Guid.Empty, Version = -1,
            CreatedOn = Utc, CreatedAt = Utc, UpdatedAt = Utc,
            ExecutionTime = new DateTimeOffset(2026, 10, 23, 7, 0, 0, TimeSpan.FromHours(-5))
        };
        var result = new CronTickerOccurrenceRecordValidator().Validate(record);
        result.IsValid.ShouldBeFalse();
        var properties = result.Errors.Select(error => error.PropertyName);
        properties.ShouldContain(nameof(CronTickerOccurrenceRecord.Id));
        properties.ShouldContain(nameof(CronTickerOccurrenceRecord.CronTickerId));
        properties.ShouldContain(nameof(CronTickerOccurrenceRecord.ExecutionTime));
    }
}
