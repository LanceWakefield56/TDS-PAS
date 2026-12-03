using BrightHMS.Core.Data;
using BrightHMS.Identity;
using BrightHMS.Licensing;
using BrightHMS.Modules.Patients;
using BrightHMS.Web.Licensing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;

namespace BrightHMS.Web.Tests;

/// <summary>A database made by Setup for a site that licensed only theatre bookings (0.42): core, accounts, patients and theatre tables only.</summary>
public sealed class PartialDatabaseFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private string _db = string.Empty;
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(SqlServerFactAttribute.Cs)) return;
        _db = "BrightHMSPartialWeb_" + Guid.NewGuid().ToString("N")[..8];
        ConnectionString = new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs) { InitialCatalog = _db }.ConnectionString;
        void Sql(DbContextOptionsBuilder o, string schema) => o.UseSqlServer(ConnectionString, s => s.MigrationsHistoryTable("__EFMigrationsHistory", schema));
        await using (var x = new PasDbContext(new DbContextOptionsBuilder<PasDbContext>().Also(o => Sql(o, "core")).Options)) await x.Database.MigrateAsync();
        await using (var x = new PasIdentityDbContext(new DbContextOptionsBuilder<PasIdentityDbContext>().Also(o => Sql(o, "identity")).Options)) await x.Database.MigrateAsync();
        await using (var x = new PatientsDbContext(new DbContextOptionsBuilder<PatientsDbContext>().Also(o => Sql(o, "patients")).Options)) await x.Database.MigrateAsync();
        await using (var x = new BrightHMS.Modules.Theatre.TheatreDbContext(new DbContextOptionsBuilder<BrightHMS.Modules.Theatre.TheatreDbContext>().Also(o => Sql(o, "theatre")).Options)) await x.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Pas", ConnectionString);
        builder.UseSetting("Licensing:MachineId", "test-machine");
        builder.UseSetting("Licensing:Enforce", "false"); // test build: every module "licensed" – only the tables decide
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (string.IsNullOrEmpty(_db)) return;
        SqlConnection.ClearAllPools();
        await using var conn = new SqlConnection(new SqlConnectionStringBuilder(SqlServerFactAttribute.Cs) { InitialCatalog = "master" }.ConnectionString);
        await conn.OpenAsync();
        await new SqlCommand($"ALTER DATABASE [{_db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_db}];", conn).ExecuteNonQueryAsync();
    }
}

/// <summary>Starting a second website replaces fo-dicom's process-wide service provider, so this runs on its own, not beside the demo-data tests.</summary>
[CollectionDefinition("Partial database website", DisableParallelization = true)]
public sealed class PartialDatabaseCollection;

[Collection("Partial database website")]
public class PartialLicenceWebTests(PartialDatabaseFactory factory) : IClassFixture<PartialDatabaseFactory>
{
    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        const string pw = "correct horse battery staple";
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<PasUser>>();
            var u = new PasUser { UserName = userName, DisplayName = userName };
            Assert.True((await users.CreateAsync(u, pw)).Succeeded);
            await users.AddToRoleAsync(u, role);
        }
        var c = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true, AllowAutoRedirect = false });
        c.DefaultRequestHeaders.Add("X-BrightHMS-Request", "1");
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var done = await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) });
        Assert.True(done.IsSuccessStatusCode);
        return c;
    }

    [SqlServerFact]
    public async Task Modules_without_tables_are_switched_off_until_setup_creates_them()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        Assert.True((await client.GetAsync("/health")).IsSuccessStatusCode);
        var status = factory.Services.GetRequiredService<LicenceCache>().Status;
        Assert.Equal(ModuleAccess.Full, status.AccessTo("theatre"));
        Assert.Equal(ModuleAccess.None, status.AccessTo("labs"));
        Assert.Equal(ModuleAccess.None, status.AccessTo("payments"));
        Assert.Contains(status.Messages, m => m.Contains("Run BrightHMS Setup", StringComparison.Ordinal));

        // Patient links for a module that has no tables answer cleanly instead of failing on a missing table.
        var pay = await client.GetAsync("/api/pay/tok123/open");
        Assert.True((int)pay.StatusCode is 403 or 404, $"payment link answered {(int)pay.StatusCode}");
        var q = await client.PostAsync("/api/q/tok123/open", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        Assert.NotEqual(500, (int)q.StatusCode);

        // Core screens for staff still work when most modules have no tables.
        using var nurse = await SignInAsync("nurse.partial", BrightHMS.Identity.DefaultRoles.Nurse);
        var me = await (await nurse.GetAsync("/api/me")).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal("None", me.GetProperty("modules").GetProperty("labs").GetString());
        var reg = await nurse.PostAsJsonAsync("/api/patients", new { familyName = "Partial", givenNames = "Pat", dateOfBirth = "1980-02-29", sex = "Female" });
        Assert.Equal(System.Net.HttpStatusCode.Created, reg.StatusCode);
        var id = (await reg.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetString();
        foreach (var url in new[] { $"/api/patients/{id}", $"/api/patients/{id}/documents", $"/api/journey/patients/{id}", "/api/journey/today", "/api/journey/day", "/api/patients?q=partial", "/api/organisation/locations" })
        {
            var r = await nurse.GetAsync(url);
            Assert.True((int)r.StatusCode < 500, $"{url} answered {(int)r.StatusCode}: {await r.Content.ReadAsStringAsync()}");
        }

        // Background jobs run a few cycles against the partial database without stopping the site.
        await Task.Delay(TimeSpan.FromSeconds(8));
        Assert.True((await client.GetAsync("/health")).IsSuccessStatusCode);
    }
}
