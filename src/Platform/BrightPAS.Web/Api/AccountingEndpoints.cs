using BrightPas.Accounting;
using BrightPAS.Core.Audit;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Accounting;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace BrightPAS.Web.Api;

/// <summary>
/// Accounting (ADR 0110): /accounting (screens) and /api/accounting. The addresses themselves are in the shared accounting library
/// (src/Modules/BrightPas.Accounting/Endpoints.cs); this puts the BrightPAS permissions, licence gate and audit trail on them.
/// </summary>
public static class AccountingEndpoints
{
    /// <summary>The module, with BrightPAS permissions: looking needs any accounting permission, changing needs edit or manage, and approving has its own.</summary>
    public static AccountingModule Module() => new(new(Permissions.AccAny, Permissions.AccWriteAny, Permissions.AccManage, Permissions.AccApprove), Rules);

    /// <summary>On every address: the licence gate, then a line in the BrightPAS audit trail for each change or file taken out.</summary>
    private static void Rules(RouteGroupBuilder group) => group.RequireModule(AccountingModule.Id).AddEndpointFilter(async (ctx, next) =>
    {
        var result = await next(ctx);
        var http = ctx.HttpContext;
        var path = http.Request.Path.Value ?? "";
        var change = !HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method);
        // Files are made by a POST, because the password goes in the request, but taking one out changes nothing.
        var file = http.Items[FileExport.DownloadItem] as string;
        if ((change || file is not null) && result is not IStatusCodeHttpResult { StatusCode: >= 400 })
            // The books keep their own fuller log (accounting.Audit). This line puts who and what beside everything else done in BrightPAS.
            await http.RequestServices.GetRequiredService<AuditWriter>().WriteAsync(http.User.Identity?.Name ?? "unknown",
                file is null ? "AccountingChanged" : "AccountingExported", "Accounting", path, reason: file is null ? http.Request.Method : $"File taken out {file}");
        return result;
    });

    /// <summary>Adds the screens and the API.</summary>
    public static void MapAccounting(this WebApplication app)
    {
        // Both use the same PDF library, which takes one font source, set before the first PDF. BrightPAS's must win, or its own PDFs would fail.
        Pdf.PdfReports.EnsureFontsReady();
        app.MapBrightPasAccounting(AccountingModule.Screens);
    }

    /// <summary>
    /// The accounting screens are pages of their own, so a refused page would show as an empty browser window. Someone who is signed out,
    /// or whose hospital hasn't licensed accounting, goes to the BrightPAS start page instead. Only page loads: API calls keep their answer.
    /// Must come before the sign-in checks.
    /// </summary>
    public static void UseAccountingPageFallback(this WebApplication app) => app.Use(async (ctx, next) =>
    {
        var pageLoad = ctx.Request.Path.StartsWithSegments(AccountingModule.Screens) && HttpMethods.IsGet(ctx.Request.Method)
            && ctx.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
        if (pageLoad && !await MayOpenAsync(ctx))
        {
            ctx.Response.Redirect("/");
            return;
        }
        await next();
    });

    private static async Task<bool> MayOpenAsync(HttpContext ctx)
    {
        if (ctx.RequestServices.GetRequiredService<LicenceCache>().Status.AccessTo(AccountingModule.Id) == ModuleAccess.None) return false;
        var user = (await ctx.AuthenticateAsync(PasAuthentication.Scheme)).Principal;
        return user is not null && (await ctx.RequestServices.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, Permissions.AccAny)).Succeeded;
    }
}
