namespace Foundry.Domain.Traffic;

/// <summary>
/// The flow an exchange belongs to (E2.4): the service whose traffic it is, its <c>service.name</c> and its
/// <c>service.version</c>, and the host it reached, its <c>server.address</c>; each may be unknown. An exchange without a
/// service is unnamed.
/// </summary>
public sealed record Flow(ServiceRelease Release, HostName? Host)
{
    internal const int LongestHost = 253;

    /// <summary>The flow of a service of no known version.</summary>
    public Flow(ServiceName? service, HostName? host)
        : this(new ServiceRelease(service, null), host)
    {
    }

    /// <summary>The service whose traffic it is, none when its Collector names none.</summary>
    public ServiceName? Service => Release.Name;

    /// <summary>The version of that service, none when its resource tells none.</summary>
    public ServiceVersion? Version => Release.Version;

    /// <summary>The flow of an exchange no service named, on no known host.</summary>
    public static Flow Unnamed() => new(new ServiceRelease(null, null), null);

    /// <summary>The flow these observed texts name, of no known version.</summary>
    public static Flow Observed(string? service, string? host) => Observed(ServiceRelease.Observed(service, null), host);

    /// <summary>The flow of that release on that observed host: a blank or too long host reads as unknown (§11 Données).</summary>
    internal static Flow Observed(ServiceRelease release, string? host) =>
        new(release, host is null ? null : ReadHost(host.Trim()));

    private static HostName? ReadHost(string name) => name.Length > 0 && name.Length <= LongestHost ? new HostName(name) : null;
}
