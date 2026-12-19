using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using BrightPAS.Core.Data;
using BrightPAS.Web.Database;
using BrightPAS.Web.Demo;

namespace BrightPAS.Web.Tests;

/// <summary>PostgreSQL tests run when PAS_TEST_POSTGRES holds a server connection string (Host=…;Username=…;Password=…).</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public static string? Cs => Environment.GetEnvironmentVariable("PAS_TEST_POSTGRES");
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(SqlServerFactAttribute.Cs) || string.IsNullOrWhiteSpace(Cs))
            Skip = "Set PAS_TEST_SQLSERVER and PAS_TEST_POSTGRES to run the PostgreSQL move tests.";
    }
}

/// <summary>BrightPAS started against a database made by "Move the database" (SQL Server or PostgreSQL).</summary>
public sealed class MovedDatabaseFactory(string provider, string connectionString, string keysPath) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Security:TotpReplayProtection", "false");
        builder.UseSetting("ConnectionStrings:Pas", connectionString);
        builder.UseSetting("Database:Provider", provider);
        builder.UseSetting("Database:SwitchFile", Path.Combine(Path.GetTempPath(), "brightpas-none-" + Guid.NewGuid().ToString("N") + ".json"));
        builder.UseSetting("Licensing:MachineId", "test-machine");
        builder.UseSetting("DataProtection:KeysPath", keysPath);
    }

    public HttpClient NewClient()
    {
        var c = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true, AllowAutoRedirect = false });
        c.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
        return c;
    }
}

/// <summary>
/// "Move the database" (0.38.0, ADR 0051): the full demonstration database is copied to a new SQL Server database and to
/// PostgreSQL; every row count must match, the audit chain must still verify, and BrightPAS must work on the copy.
/// </summary>
[Collection("Demo databases")]
public class DatabaseMoveTests(InstallerScriptWebFactory factory) : IClassFixture<InstallerScriptWebFactory>
{
    private static readonly SemaphoreSlim Seeded = new(1, 1);
    private static bool _seeded;

    private async Task SeedAsync()
    {
        await Seeded.WaitAsync();
        try
        {
            if (_seeded) return;
            FellowOakDicom.DicomSetupBuilder.UseServiceProvider(BrightPAS.Web.Integration.DicomRuntime.Shared); // the demo X-rays use fo-dicom's process-wide provider
            await using var scope = factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().RunAsync();
            _seeded = true;
        }
        finally { Seeded.Release(); }
    }

    private static string KeysPath(string cs) => Path.Combine(Path.GetTempPath(), new SqlConnectionStringBuilder(cs).InitialCatalog, "keys");

    private async Task<MoveState> CopyAsync(DatabaseMoveService svc, DatabaseTarget target)
    {
        var check = await svc.CheckAsync(target);
        Assert.True(check.Ok, string.Join(" ", check.Errors));
        Assert.Empty(await svc.StartAsync(target, "admin"));
        Assert.True(svc.Locked);
        var until = DateTime.UtcNow.AddMinutes(15);
        while (svc.Status().State == "Running" && DateTime.UtcNow < until) await Task.Delay(500);
        var s = svc.Status();
        Assert.True(s.State == "Copied", $"{s.State}: {s.Error}");
        Assert.NotEmpty(s.Tables);
        Assert.All(s.Tables, t => Assert.True(t.Match, t.Table));
        Assert.True(s.Tables.Sum(t => t.Target) > 1000, "demo data copied");
        return s;
    }

    [SqlServerFact]
    public async Task Copies_to_a_new_SQL_Server_database_built_like_Setup_and_BrightPAS_runs_on_it()
    {
        await SeedAsync();
        var svc = factory.Services.GetRequiredService<DatabaseMoveService>();
        var name = "BrightPASMoved_" + Guid.NewGuid().ToString("N")[..8];
        var cs = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs) { InitialCatalog = name }.ConnectionString;
        try
        {
            // Refuses the database in use and a bad name; then copies.
            Assert.False((await svc.CheckAsync(new DatabaseTarget("SqlServer", null, null, null, false, null, null, false, factory.ConnectionString))).Ok);
            Assert.False((await svc.CheckAsync(new DatabaseTarget("SqlServer", "x", null, "bad name;", true, null, null, false, null))).Ok);
            await CopyAsync(svc, new DatabaseTarget("SqlServer", null, null, null, false, null, null, false, cs));

            // While copied-but-not-switched, changes are paused; reading still works.
            using (var c = factory.NewClient())
            {
                await c.PostAsJsonAsync("/api/auth/login", new { userName = "admin", password = DemoAccounts.Password });
                Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/auth/mfa", new { code = TestAuthenticator.Code(DemoAccounts.TotpSecret) })).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/database")).StatusCode);
                Assert.Equal(HttpStatusCode.ServiceUnavailable, (await c.PutAsJsonAsync("/api/me/preferences", new { theme = "dark", textSize = "normal", tips = true })).StatusCode);
                // A second copy cannot start; cancelling lifts the pause.
                Assert.NotEmpty(await svc.StartAsync(new DatabaseTarget("SqlServer", null, null, null, false, null, null, false, cs), "admin"));
                Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/admin/database/cancel", new { })).StatusCode);
                Assert.False(svc.Locked);
                Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync("/api/me/preferences", new { theme = "dark", textSize = "large", tips = false })).StatusCode);
                var me = await (await c.GetAsync("/api/me")).Json();
                Assert.Equal("dark", me.GetProperty("ui").GetProperty("theme").GetString());
                Assert.False(me.GetProperty("ui").GetProperty("tips").GetBoolean());
            }

            // The copy is a working BrightPAS database: same patients, intact audit chain, every patient's journey reads.
            await using var moved = new MovedDatabaseFactory("SqlServer", cs, KeysPath(factory.ConnectionString));
            await using var scope = moved.Services.CreateAsyncScope();
            var patients = await scope.ServiceProvider.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.CountAsync();
            await using var oldScope = factory.Services.CreateAsyncScope();
            Assert.Equal(await oldScope.ServiceProvider.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.CountAsync(), patients);
            Assert.True((await scope.ServiceProvider.GetRequiredService<BrightPAS.Core.Audit.AuditQueryService>().VerifyAsync()).Intact, "audit chain after the move");
            // Setup's reporting views came across too.
            await using var conn = new SqlConnection(cs);
            await conn.OpenAsync();
            Assert.Equal(patients, (int)(await new SqlCommand("SELECT COUNT(*) FROM reporting.vPatient", conn).ExecuteScalarAsync())!);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var m = new SqlConnection(new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs) { InitialCatalog = "master" }.ConnectionString);
            await m.OpenAsync();
            await new SqlCommand($"IF DB_ID('{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END", m).ExecuteNonQueryAsync();
        }
    }

    [PostgresFact]
    public async Task Copies_to_PostgreSQL_and_every_screen_still_loads_there()
    {
        await SeedAsync();
        // Its own copy service, so switching here never touches the website the other tests use.
        var file = Path.Combine(Path.GetTempPath(), "brightpas-switch-" + Guid.NewGuid().ToString("N") + ".json");
        var svc = ActivatorUtilities.CreateInstance<DatabaseMoveService>(factory.Services, factory.Services.GetRequiredService<PasContextCatalogue>() with { SwitchFile = file });
        var name = "brightpas_" + Guid.NewGuid().ToString("N")[..8];
        var cs = new NpgsqlConnectionStringBuilder(PostgresFactAttribute.Cs) { Database = name }.ConnectionString;
        try
        {
            await CopyAsync(svc, new DatabaseTarget("PostgreSql", null, null, null, false, null, null, false, cs));

            await using var moved = new MovedDatabaseFactory("PostgreSql", cs, KeysPath(factory.ConnectionString));
            await using (var scope = moved.Services.CreateAsyncScope())
            {
                Assert.True((await scope.ServiceProvider.GetRequiredService<BrightPAS.Core.Audit.AuditQueryService>().VerifyAsync()).Intact, "audit chain on PostgreSQL");
                var journey = scope.ServiceProvider.GetRequiredService<BrightPAS.Web.Journey.JourneyService>();
                foreach (var id in await scope.ServiceProvider.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.Select(p => p.Id).Take(40).ToListAsync())
                    Assert.NotNull(await journey.ForPatientAsync(id));
            }

            // Sign in on PostgreSQL as each kind of user and open every list screen's data (every GET without an id): none may fail.
            var failures = new List<string>();
            HttpClient c = null!;
            foreach (var user in new[] { "admin", "privacy", "nurse", "hreid", "bkowalski", "reception" })
            {
                c = moved.NewClient();
                await c.PostAsJsonAsync("/api/auth/login", new { userName = user, password = DemoAccounts.Password });
                Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/auth/mfa", new { code = TestAuthenticator.Code(DemoAccounts.TotpSecret) })).StatusCode);
                failures.AddRange((await SweepAsync(moved, c)).Select(f => $"{user} {f}"));
            }
            Assert.True(failures.Count == 0, "Failed on PostgreSQL:\n" + string.Join("\n", failures));

            // Searching ignores upper/lower case, as on SQL Server; writing works (audit chain, identity numbers).
            var hits = await (await c.GetAsync("/api/patients?q=" + Uri.EscapeDataString("SMITH"))).Json(); // c = reception
            var lower = await (await c.GetAsync("/api/patients?q=" + Uri.EscapeDataString("smith"))).Json();
            Assert.True(hits.GetArrayLength() > 0, "demo has a Smith");
            Assert.Equal(hits.ToString(), lower.ToString());
            Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync("/api/me/preferences", new { theme = "bold", textSize = "larger", tips = true })).StatusCode);
            Assert.Equal("bold", (await (await c.GetAsync("/api/me")).Json()).GetProperty("ui").GetProperty("theme").GetString());
            await using (var scope = moved.Services.CreateAsyncScope())
                Assert.True((await scope.ServiceProvider.GetRequiredService<BrightPAS.Core.Audit.AuditQueryService>().VerifyAsync()).Intact, "audit chain after writing on PostgreSQL");

            // Switching writes the new connection for the next start (restart is off in tests); SWITCH must be typed.
            Assert.NotEmpty(await svc.SwitchAsync("admin", "switch please", restart: false));
            Assert.Empty(await svc.SwitchAsync("admin", "SWITCH", restart: false));
            var json = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(file)).RootElement;
            Assert.Equal("PostgreSql", json.GetProperty("Database").GetProperty("Provider").GetString());
            Assert.Equal(cs, json.GetProperty("ConnectionStrings").GetProperty("Pas").GetString());
            Assert.Equal("Switched", svc.Status().State);
            File.Delete(file);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var admin = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(PostgresFactAttribute.Cs) { Database = "postgres" }.ConnectionString);
            await admin.OpenAsync();
            await new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", admin).ExecuteNonQueryAsync();
        }
    }

    /// <summary>Every signed-in GET endpoint without route values; returns the ones answering 500.</summary>
    private static async Task<List<string>> SweepAsync(WebApplicationFactory<Program> app, HttpClient c)
    {
        var routes = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"]).Contains("GET"))
            .Where(e => e.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is null)
            .Select(e => "/" + (e.RoutePattern.RawText ?? "").TrimStart('/'))
            .Where(r => r.StartsWith("/api/", StringComparison.Ordinal) && !r.Contains('{', StringComparison.Ordinal))
            .Distinct().Order(StringComparer.Ordinal).ToList();
        Assert.True(routes.Count > 100, $"only {routes.Count} routes");
        var failures = new List<string>();
        foreach (var r in routes)
        {
            using var res = await c.GetAsync(r);
            if (res.StatusCode == HttpStatusCode.InternalServerError) failures.Add($"{r}: {await res.Content.ReadAsStringAsync()}");
        }
        return failures;
    }
}
