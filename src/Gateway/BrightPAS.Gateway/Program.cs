using System.Threading.RateLimiting;
using BrightPAS.Gateway;

namespace BrightPAS.Gateway;

/// <summary>
/// BrightPAS patient gateway (0.42, ADR 0059). Runs in IIS on the DMZ server, bound to 127.0.0.1:443 only; Cloudflare Tunnel (cloudflared)
/// on the same server is the only way in from the internet. It forwards patient addresses – and nothing else – to the main server's
/// gateway port over mutual TLS. It holds no patient data and no database connection.
/// </summary>
public static class GatewayProgram
{
    /// <summary>Starts the patient gateway: reads its settings file, then listens and hands every request to the Forwarder.</summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var configFile = builder.Configuration["Gateway:ConfigFile"] ?? @"C:\ProgramData\BrightPAS\Gateway\gateway.json";
        var config = GatewayConfig.Load(configFile);

        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new FileLogProvider(config.LogFolder, config.KeepLogDays));
        if (OperatingSystem.IsWindows()) AddEventLog(builder.Logging);
        builder.WebHost.ConfigureKestrel(k => { k.AddServerHeader = false; k.Limits.MaxRequestBodySize = config.MaxRequestMb * 1024L * 1024L; });
        builder.Services.Configure<IISServerOptions>(o => o.MaxRequestBodySize = config.MaxRequestMb * 1024L * 1024L);

        var clientCert = config.FindClientCertificate();
        builder.Services.AddSingleton(config);
        builder.Services.AddSingleton(_ => new HttpMessageInvoker(Forwarder.Handler(config, clientCert)));
        builder.Services.AddSingleton<Forwarder>();
        builder.Services.AddHostedService<CertificateWatch>(sp => new CertificateWatch(clientCert, sp.GetRequiredService<ILogger<CertificateWatch>>()));
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                var client = Forwarder.ClientAddress(ctx.Connection.RemoteIpAddress, ctx.Request.Headers["CF-Connecting-IP"].FirstOrDefault(), config.TrustedLocalProxies);
                return RateLimitPartition.GetFixedWindowLimiter(client?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = config.RequestsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
            });
        });

        var app = builder.Build();
        app.UseRateLimiter();
        var forwarder = app.Services.GetRequiredService<Forwarder>();
        app.Run(forwarder.HandleAsync);
        app.Logger.LogInformation("BrightPAS gateway {Version} starting; forwarding patient addresses to {Main}", typeof(GatewayProgram).Assembly.GetName().Version?.ToString(3), config.MainServer);
        app.Run();
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void AddEventLog(ILoggingBuilder logging) => logging.AddEventLog(o => o.SourceName = "BrightPAS Gateway");
}

/// <summary>Warns in the log and the Windows event log, every day, once the client certificate is within 60 days of expiry.</summary>
public sealed class CertificateWatch(System.Security.Cryptography.X509Certificates.X509Certificate2 cert, ILogger<CertificateWatch> log) : BackgroundService
{
    public static int DaysLeft(DateTime notAfterUtc, DateTime nowUtc) => (int)Math.Floor((notAfterUtc - nowUtc).TotalDays);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var days = DaysLeft(cert.NotAfter.ToUniversalTime(), DateTime.UtcNow);
            if (days < 0) log.LogError("The gateway client certificate EXPIRED {Days} day(s) ago – patient pages are not working. Make a new gateway package on the main server and import it here with Setup.", -days);
            else if (days <= 60) log.LogWarning("The gateway client certificate expires in {Days} day(s). Make a new gateway package on the main server (Setup → Patient gateway) and import it here.", days);
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
