using AeroDB.Sable;

namespace Aero.TickerQ.SurrealDB;

/// <summary>Explicit mappings for scheduler tables in a fixed host-selected scope.</summary>
public static class TickerQSurrealSchema
{
    internal const string Times = "tickerq_time";
    internal const string Crons = "tickerq_cron";
    internal const string Occurrences = "tickerq_occurrence";

    /// <summary>Call when constructing the host-owned Sable store, before initialization.</summary>
    public static void Configure(StoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Configure<TimeTickerRecord>(options, Times)
            .Index(x => x.ExecutionTime).Index(x => x.ParentId).Index(x => x.LockHolder);
        Configure<CronTickerRecord>(options, Crons).Index(x => x.FunctionName);
        Configure<CronTickerOccurrenceRecord>(options, Occurrences)
            .UniqueIndex(x => new { x.CronTickerId, x.ExecutionTime })
            .Index(x => x.ExecutionTime).Index(x => x.LockHolder);
    }

    private static DocumentMapping<T> Configure<T>(StoreOptions options, string table) where T : TickerRecord
    {
        var mapping = options.Schema.For<T>().TableName(table);
        mapping.UseOptimisticConcurrency = true;
        // Inherited fields are explicit so generated mappings and strict schema agree.
        mapping.Field("version", field => field.FieldType = "int");
        mapping.Field("created_at", field => field.FieldType = "datetime");
        mapping.Field("updated_at", field => field.FieldType = "datetime");
        mapping.Field("created_on", field => field.FieldType = "datetime");
        mapping.Field("modified_on", field => field.FieldType = "none | null | datetime");
        mapping.Field("created_by", field => field.FieldType = "string");
        mapping.Field("modified_by", field => field.FieldType = "string");
        return mapping;
    }
}
