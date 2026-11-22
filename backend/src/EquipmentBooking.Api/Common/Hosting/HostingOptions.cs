namespace EquipmentBooking.Api.Common.Hosting;

/// <summary>Settings of the environment that runs the API (configuration section "Hosting").</summary>
public sealed class HostingOptions
{
    public const string SectionName = "Hosting";

    /// <summary>
    /// True when the API runs behind a reverse proxy that terminates HTTPS, such as the load balancer
    /// of the hosting platform. The client address and scheme are then taken from the X-Forwarded-For
    /// and X-Forwarded-Proto headers set by that proxy.
    /// </summary>
    public bool BehindProxy { get; init; }

    /// <summary>Version of the running build, for example the Git commit of the container image.</summary>
    public string Version { get; init; } = "local";
}
