using System.Net;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;

namespace BrightPas.Accounting;

/// <summary>Where the books are kept.</summary>
public enum DatabaseKind { Sqlite, SqlServer }

/// <summary>Who decides who gets in.</summary>
public enum SignInMode
{
    /// <summary>One person on this computer. Requests from anywhere else are refused.</summary>
    ThisComputer,
    /// <summary>The app's own users and passwords.</summary>
    Accounts,
    /// <summary>The application this is plugged into. It must supply the three policies.</summary>
    HostApplication
}

/// <summary>Everything a host chooses when it adds the books. The standalone app fills this from appsettings.json; BrightPAS from its module class.</summary>
public sealed class AccountingOptions
{
    public DatabaseKind Database { get; set; } = DatabaseKind.Sqlite;
    public string ConnectionString { get; set; } = "";
    public SignInMode SignIn { get; set; } = SignInMode.ThisComputer;
    /// <summary>Authorisation policy names in the host application. Needed with <see cref="SignInMode.HostApplication"/>.</summary>
    public string? ViewPolicy { get; set; }
    public string? EditPolicy { get; set; }
    public string? ManagePolicy { get; set; }
    /// <summary>For approving bills and purchase orders that someone else has sent.</summary>
    public string? ApprovePolicy { get; set; }
    /// <summary>The host's rules about passwords on downloads. Without it a password is offered but not required.</summary>
    public Func<IServiceProvider, Task<ExportRules>>? ExportRules { get; set; }
    /// <summary>True to run <see cref="DailyWork"/> on the library's own timer. False when the host runs it.</summary>
    public bool RunsItself { get; set; } = true;
    /// <summary>Replaces the database set-up, so the books use the host application's own connection, provider and retry rules.
    /// <see cref="ConnectionString"/> is then not needed. Only for <see cref="DatabaseKind.SqlServer"/>.</summary>
    public Action<IServiceProvider, DbContextOptionsBuilder>? ConfigureDatabase { get; set; }
    /// <summary>Where the API goes when it is not to sit under the screens, such as "/api/accounting", so the host's rules for its API cover it too.</summary>
    public string? ApiPrefix { get; set; }
    /// <summary>Extra conventions on every endpoint, such as a licence gate.</summary>
    public Action<RouteGroupBuilder>? ConfigureEndpoints { get; set; }
    /// <summary>Where the host application's "back" link goes. Null hides it.</summary>
    public string? HostUrl { get; set; }
    public string? HostName { get; set; }
    /// <summary>Lets the first owner be created from another computer. Without it, only from the server itself.</summary>
    public string? SetupCode { get; set; }
}

/// <summary>Who may use an address: anyone, or people who may view, edit or manage the books, or approve what others send.</summary>
public enum Access { Open, View, Edit, Manage, Approve }

/// <summary>The way in for any host: add the services, bring the tables up to date, and map the screens and API.</summary>
public static class AccountingHosting
{
    private const string ViewDefault = "BrightPasAccounting.View", EditDefault = "BrightPasAccounting.Edit", ManageDefault = "BrightPasAccounting.Manage", ApproveDefault = "BrightPasAccounting.Approve";

    /// <summary>Adds the books to an application. In the standalone app this also sets up its own sign-in; inside another application that application's sign-in and permissions are used.</summary>
    public static IServiceCollection AddBrightPasAccounting(this IServiceCollection services, Action<AccountingOptions> configure)
    {
        var o = new AccountingOptions(); configure(o);
        if (o.ConfigureDatabase is null && string.IsNullOrWhiteSpace(o.ConnectionString)) throw new InvalidOperationException("BrightPas Accounting needs a connection string.");
        if (o.SignIn == SignInMode.HostApplication && (o.ViewPolicy is null || o.EditPolicy is null || o.ManagePolicy is null || o.ApprovePolicy is null)) throw new InvalidOperationException("BrightPas Accounting needs the View, Edit, Manage and Approve policy names when another application handles sign-in.");
        if (o.ConfigureDatabase is not null && o.Database != DatabaseKind.SqlServer) throw new InvalidOperationException("ConfigureDatabase is for books kept in the host application's database, so Database must be SqlServer.");
        services.AddSingleton(o); services.TryAddSingleton(TimeProvider.System); services.AddHttpContextAccessor(); services.AddDataProtection(); services.AddAuthorization();
        if (o.ConfigureDatabase is { } host)
        {
            services.AddDbContext<SqlServerBooksDb>(host);
            services.AddScoped<BooksDb>(p => p.GetRequiredService<SqlServerBooksDb>());
        }
        else if (o.Database == DatabaseKind.SqlServer)
        {
            services.AddDbContext<SqlServerBooksDb>(b => b.UseSqlServer(o.ConnectionString, s => s.MigrationsHistoryTable("__EFMigrationsHistory", SqlServerBooksDb.Schema).UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
            services.AddScoped<BooksDb>(p => p.GetRequiredService<SqlServerBooksDb>());
        }
        else
        {
            services.AddDbContext<SqliteBooksDb>(b => b.UseSqlite(o.ConnectionString, s => s.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
            services.AddScoped<BooksDb>(p => p.GetRequiredService<SqliteBooksDb>());
        }
        foreach (var t in new[] { typeof(BooksContext), typeof(Ledger), typeof(Documents), typeof(Banking), typeof(DataImport), typeof(Reports), typeof(Gst), typeof(Forecasting), typeof(Setup), typeof(Users), typeof(Mailer),
            typeof(Contacts), typeof(Repeating), typeof(Statements), typeof(PaymentRuns), typeof(Budgets), typeof(Assets), typeof(Purchasing), typeof(DailyWork) }) services.AddScoped(t);
        // Asked for by hand because the feed is there only when a host supplies one.
        services.AddScoped(p => new HostFeeds(p.GetRequiredService<BooksContext>(), p.GetRequiredService<Documents>(), p.GetService<IHostFeed>()));
        if (o.RunsItself) services.AddHostedService<BooksWorker>();

        if (o.SignIn == SignInMode.Accounts)
        {
            services.AddAuthentication(Users.Scheme).AddCookie(Users.Scheme, c =>
            {
                c.Cookie.Name = "BrightPasAccounting"; c.Cookie.HttpOnly = true; c.Cookie.SameSite = SameSiteMode.Strict; c.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                c.ExpireTimeSpan = TimeSpan.FromHours(10); c.SlidingExpiration = true;
                c.Events.OnRedirectToLogin = x => { x.Response.StatusCode = 401; return Task.CompletedTask; };
                c.Events.OnRedirectToAccessDenied = x => { x.Response.StatusCode = 403; return Task.CompletedTask; };
                c.Events.OnValidatePrincipal = async x => { if (x.Principal is null || !await x.HttpContext.RequestServices.GetRequiredService<Users>().StillValidAsync(x.Principal)) x.RejectPrincipal(); };
            });
            o.ViewPolicy = ViewDefault; o.EditPolicy = EditDefault; o.ManagePolicy = ManageDefault; o.ApprovePolicy = ApproveDefault;
            services.AddAuthorizationBuilder()
                .AddPolicy(ViewDefault, p => p.AddAuthenticationSchemes(Users.Scheme).RequireAuthenticatedUser())
                .AddPolicy(EditDefault, p => p.AddAuthenticationSchemes(Users.Scheme).RequireRole(nameof(UserRole.Editor), nameof(UserRole.Approver), nameof(UserRole.Owner)))
                .AddPolicy(ApproveDefault, p => p.AddAuthenticationSchemes(Users.Scheme).RequireRole(nameof(UserRole.Approver), nameof(UserRole.Owner)))
                .AddPolicy(ManageDefault, p => p.AddAuthenticationSchemes(Users.Scheme).RequireRole(nameof(UserRole.Owner)));
        }
        return services;
    }

    /// <summary>Creates the database if needed and brings its tables up to date.</summary>
    public static async Task MigrateBrightPasAccountingAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BooksDb>().Database;
        if (services.GetRequiredService<AccountingOptions>().Database == DatabaseKind.Sqlite && (await db.GetAppliedMigrationsAsync()).Any() && (await db.GetPendingMigrationsAsync()).FirstOrDefault() is { } next)
        {
            // Books that already hold figures get a copy put beside them before their tables change.
            var file = new SqliteConnectionStringBuilder(db.GetConnectionString()).DataSource;
            if (File.Exists(file)) { var copy = $"{file}.before-{next}"; if (!File.Exists(copy)) await db.ExecuteSqlAsync($"VACUUM INTO {copy}"); }
        }
        await db.MigrateAsync();
    }

    /// <summary>Maps the screens and the API under one address, such as "/accounting" ("" for the root of a site).</summary>
    public static void MapBrightPasAccounting(this IEndpointRouteBuilder app, string prefix = "")
    {
        var o = app.ServiceProvider.GetRequiredService<AccountingOptions>(); prefix = "/" + prefix.Trim('/'); if (prefix == "/") prefix = "";
        var group = Guarded(app.MapGroup(prefix), o);
        var apiPrefix = o.ApiPrefix is { Length: > 0 } own ? "/" + own.Trim('/') : null;
        Endpoints.Map(apiPrefix is null ? group.MapGroup("/api") : Guarded(app.MapGroup(apiPrefix), o), o);
        MapScreens(group, o, apiPrefix);
    }

    /// <summary>The host's own rules, then ours: headers, the request header check, and plain answers for errors.</summary>
    private static RouteGroupBuilder Guarded(RouteGroupBuilder group, AccountingOptions o)
    {
        o.ConfigureEndpoints?.Invoke(group);
        group.AddEndpointFilter(async (c, next) =>
        {
            var http = c.HttpContext; Headers(http.Response);
            if (o.SignIn == SignInMode.ThisComputer && !FromThisComputer(http)) return Results.Json(new { error = "These books can only be opened on the computer they are on." }, statusCode: 403);
            // Another website can make a browser send a request, but not with this header. BrightPAS's own name for it counts too.
            if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method) && !http.Request.Headers.ContainsKey("X-BrightPas") && !http.Request.Headers.ContainsKey("X-BrightPAS-Request")) return Results.Json(new { error = "Request refused." }, statusCode: 400);
            try { return await next(c); }
            catch (UserError e) { return Results.Json(new { error = e.Message }, statusCode: 400); }
            catch (DbUpdateConcurrencyException) { return Results.Json(new { error = "Someone else changed this at the same time. Refresh and try again." }, statusCode: 409); }
            catch (DbUpdateException) when (http.Request.Method != "GET") { return Results.Json(new { error = "That couldn't be saved because something else in the books depends on it or already uses it." }, statusCode: 409); }
        });
        return group;
    }

    /// <summary>Serves the screens, which are built into this library.</summary>
    private static void MapScreens(RouteGroupBuilder group, AccountingOptions o, string? apiPrefix)
    {
        var files = new ManifestEmbeddedFileProvider(typeof(AccountingHosting).Assembly, "wwwroot"); var types = new FileExtensionContentTypeProvider();
        types.Mappings[".mjs"] = "text/javascript"; types.Mappings[".wasm"] = "application/wasm"; types.Mappings[".pfb"] = "application/octet-stream"; types.Mappings[".gz"] = "application/octet-stream";
        var tag = $"\"{typeof(AccountingHosting).Assembly.ManifestModule.ModuleVersionId:N}\"";
        var pages = group.MapGet("/{**path}", (HttpContext http, string? path) =>
        {
            // Links inside the pages are relative, so the address has to end with a slash.
            if (string.IsNullOrEmpty(path) && !http.Request.Path.Value!.EndsWith('/')) return Results.Redirect(http.Request.PathBase + http.Request.Path + "/");
            var file = files.GetFileInfo(string.IsNullOrEmpty(path) ? "index.html" : path);
            if (!file.Exists || file.IsDirectory) return Results.NotFound();
            http.Response.Headers.CacheControl = "no-cache"; http.Response.Headers.ETag = tag;
            if (http.Request.Headers.IfNoneMatch == tag) return Results.StatusCode(304);
            if (apiPrefix is not null && file.Name == "index.html")
            {
                using var reader = new StreamReader(file.CreateReadStream());
                return Results.Text(reader.ReadToEnd().Replace("name=\"api\" content=\"api/\"", $"name=\"api\" content=\"{http.Request.PathBase}{apiPrefix}/\"", StringComparison.Ordinal), "text/html; charset=utf-8");
            }
            return Results.Stream(file.CreateReadStream(), types.TryGetContentType(file.Name, out var t) ? t : "application/octet-stream");
        }).ExcludeFromDescription();
        if (o.SignIn == SignInMode.HostApplication) pages.RequireAuthorization(o.ViewPolicy!);
    }

    private static void Headers(HttpResponse r)
    {
        // Only our own files run. wasm-unsafe-eval is for the text reader; there are no inline styles or scripts.
        r.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' blob: data:; style-src 'self'; script-src 'self' 'wasm-unsafe-eval'; worker-src 'self'; font-src 'self' data:; frame-ancestors 'self'; base-uri 'self'; form-action 'self'; object-src 'none'";
        r.Headers["X-Content-Type-Options"] = "nosniff"; r.Headers["Referrer-Policy"] = "same-origin"; r.Headers.CacheControl = "no-store";
    }

    /// <summary>Checks the address and the name used, so a web page can't reach the books by pointing its own name at this computer.</summary>
    private static bool FromThisComputer(HttpContext http) =>
        OnServer(http) && (http.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]");

    public static bool OnServer(HttpContext http) => http.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip);
}
