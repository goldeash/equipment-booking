using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace EquipmentBooking.Api.Common.Hosting;

/// <summary>
/// Hosting of the API in production: forwarded headers of the platform proxy and the single page
/// application, which is served from wwwroot when the container image contains the built frontend.
/// </summary>
public static class HostingExtensions
{
    private const string IndexFile = "index.html";
    private const string HashedAssetsPath = "/assets";

    // Client routes of the SPA: every path without a file extension, except the server areas.
    private const string SpaRoutePattern = "{*path:nonfile:regex(^(?!(api|openapi|docs|health|internal)(/|$)).*$)}";

    public static IServiceCollection AddHosting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HostingOptions>(configuration.GetSection(HostingOptions.SectionName));
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
        return services;
    }

    /// <summary>Applies the forwarded headers of the platform proxy; must run before any other middleware.</summary>
    public static WebApplication UseProxyHeaders(this WebApplication app)
    {
        if (app.Services.GetRequiredService<IOptions<HostingOptions>>().Value.BehindProxy)
        {
            app.UseForwardedHeaders();
        }

        return app;
    }

    /// <summary>Serves the static files of the SPA and index.html for the root path; does nothing when wwwroot has no built frontend.</summary>
    public static WebApplication UseSpaStaticFiles(this WebApplication app)
    {
        if (HasSpa(app))
        {
            app.UseDefaultFiles();
            app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = SetCacheHeaders });
        }

        return app;
    }

    /// <summary>Answers client routes of the SPA, such as /bookings/12, with index.html.</summary>
    public static WebApplication MapSpaFallback(this WebApplication app)
    {
        if (HasSpa(app))
        {
            app.MapFallbackToFile(SpaRoutePattern, IndexFile, new StaticFileOptions { OnPrepareResponse = SetCacheHeaders })
                .AllowAnonymous();
        }

        return app;
    }

    private static bool HasSpa(WebApplication app) =>
        !string.IsNullOrEmpty(app.Environment.WebRootPath)
        && File.Exists(Path.Combine(app.Environment.WebRootPath, IndexFile));

    private static void SetCacheHeaders(StaticFileResponseContext context)
    {
        var headers = context.Context.Response.Headers;
        headers.CacheControl = context.Context.Request.Path.StartsWithSegments(HashedAssetsPath, StringComparison.Ordinal)
            ? "public, max-age=31536000, immutable"
            : CacheControlHeaderValue.NoCacheString;
    }
}
