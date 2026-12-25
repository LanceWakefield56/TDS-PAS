using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BrightPAS.Core.Data;

/// <summary>Which database server BrightPAS keeps its data in (0.38.0, ADR 0051).</summary>
public enum DatabaseProvider
{
    /// <summary>Microsoft SQL Server (the usual choice; what Setup installs).</summary>
    SqlServer = 0,
    /// <summary>PostgreSQL 14 or later (preview): the database is created and filled by "Move the database".</summary>
    PostgreSql = 1,
}

/// <summary>One place that points every BrightPAS database context at the chosen server.</summary>
public static partial class PasDatabase
{
    public const string NpgsqlProviderName = "Npgsql.EntityFrameworkCore.PostgreSQL";
    public const string SqlServerProviderName = "Microsoft.EntityFrameworkCore.SqlServer";

    /// <summary>
    /// 0.90: SQL Server errors seen while an Always On availability group fails over (database not yet available on the new primary,
    /// replica changing role), retried like other short outages so work carries on once the new primary is up.
    /// </summary>
    public static readonly int[] AvailabilityGroupErrors = [976, 978, 983, 3948];

    public static DatabaseProvider Parse(string? value) =>
        string.Equals(value?.Trim(), "PostgreSql", StringComparison.OrdinalIgnoreCase) || string.Equals(value?.Trim(), "Postgres", StringComparison.OrdinalIgnoreCase) || string.Equals(value?.Trim(), "PostgreSQL", StringComparison.OrdinalIgnoreCase)
            ? DatabaseProvider.PostgreSql : DatabaseProvider.SqlServer;

    /// <summary>
    /// PostgreSQL keeps date-times the way SQL Server does: "timestamp without time zone" for DateTime (no conversion),
    /// and DateTimeOffset as UTC. Must be switched on before Npgsql is first used; safe to call many times.
    /// </summary>
    public static void UseSqlServerLikeTimestamps() => AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

    public static void Configure(DbContextOptionsBuilder o, DatabaseProvider provider, string connectionString, string migrationsSchema)
    {
        if (provider == DatabaseProvider.PostgreSql)
        {
            UseSqlServerLikeTimestamps();
            o.UseNpgsql(connectionString, n => n.MigrationsHistoryTable("__EFMigrationsHistory", migrationsSchema).EnableRetryOnFailure());
            o.ReplaceService<IModelCustomizer, PostgresModelCustomizer>();
        }
        else
        {
            o.UseSqlServer(connectionString, s => s.MigrationsHistoryTable("__EFMigrationsHistory", migrationsSchema).EnableRetryOnFailure(6, TimeSpan.FromSeconds(30), AvailabilityGroupErrors));
        }
    }

    public static bool IsPostgres(this Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db) => string.Equals(db.ProviderName, NpgsqlProviderName, StringComparison.Ordinal);

    /// <summary>SQL Server SQL in index filters and check constraints ("[Nhi] IS NOT NULL", "[IsCurrent] = 1") rewritten for PostgreSQL.</summary>
    public static string PostgresSql(string sql, IReadOnlySet<string> boolColumns)
    {
        var f = Bracketed().Replace(sql, m => "\"" + m.Groups[1].Value + "\"");
        f = BoolOne().Replace(f, m => boolColumns.Contains(m.Groups["name"].Value) ? $"{m.Groups["col"].Value} = TRUE" : m.Value);
        return BoolZero().Replace(f, m => boolColumns.Contains(m.Groups["name"].Value) ? $"{m.Groups["col"].Value} = FALSE" : m.Value);
    }

    [GeneratedRegex(@"\[([^\]]+)\]")] private static partial Regex Bracketed();
    [GeneratedRegex(@"(?<col>""(?<name>[^""]+)"")\s*=\s*1\b")] private static partial Regex BoolOne();
    [GeneratedRegex(@"(?<col>""(?<name>[^""]+)"")\s*=\s*0\b")] private static partial Regex BoolZero();
}

/// <summary>
/// Makes the PostgreSQL copy behave like SQL Server: text compares and searches ignore upper/lower case (citext, as SQL Server's
/// default collation does) and index filters use PostgreSQL syntax. Runs after each context's own model set-up.
/// </summary>
public sealed class PostgresModelCustomizer(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
{
    private static readonly Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTimeOffset, DateTimeOffset> ToUtc = new(v => v.ToUniversalTime(), v => v);

    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        modelBuilder.HasPostgresExtension("citext");
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var p in entity.GetDeclaredProperties())
            {
                if (p.ClrType == typeof(string) && p.GetValueConverter() is null) p.SetColumnType("citext");
                // PostgreSQL stores an instant, not its offset: times with a New Zealand offset are stored (and read back) as UTC – the same moment.
                else if ((Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(DateTimeOffset) && p.GetValueConverter() is null) p.SetValueConverter(ToUtc);
            }
            var bools = entity.GetProperties().Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(bool)).Select(p => p.GetColumnName()).ToHashSet(StringComparer.Ordinal);
            foreach (var index in entity.GetDeclaredIndexes())
                if (index.GetFilter() is { } filter) index.SetFilter(PasDatabase.PostgresSql(filter, bools));
            foreach (var check in entity.GetDeclaredCheckConstraints().ToList())
            {
                var (name, sql) = (check.Name, check.Sql);
                entity.RemoveCheckConstraint(check.ModelName);
                entity.AddCheckConstraint(check.ModelName, PasDatabase.PostgresSql(sql, bools)).Name = name;
            }
        }
    }
}
