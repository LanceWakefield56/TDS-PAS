using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Web.Integration;

/// <summary>
/// fo-dicom keeps one process-wide service provider. In tests many web hosts start and stop in one process, so a host's provider can be
/// disposed while another test is still making DICOM files (0.46.0 fix for the intermittent demo-data test). Tests therefore share this
/// provider, which is never disposed; the real website uses its own services as before.
/// </summary>
public static class DicomRuntime
{
    private static readonly Lazy<IServiceProvider> SharedProvider = new(() =>
    {
        var sc = new ServiceCollection();
        sc.AddLogging();
        FellowOakDicom.IServiceCollectionExtension.AddFellowOakDicom(sc);
        return sc.BuildServiceProvider();
    });

    public static IServiceProvider Shared => SharedProvider.Value;

    /// <summary>True when the website runs inside a test host (several hosts in one process).</summary>
    public static bool UnderTest { get; } = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Microsoft.AspNetCore.Mvc.Testing");
}
