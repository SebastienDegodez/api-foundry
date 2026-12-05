using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The flow an exchange belongs to (E2.4): the service whose traffic it is, its <c>service.name</c>, and the host it
/// reached, its <c>server.address</c>; either may be unknown. An exchange without a service is unnamed: it belongs to no
/// flow.
/// </summary>
public sealed record Flow(ServiceName? Service, HostName? Host)
{
    internal const int LongestHost = 253;

    /// <summary>The flow of an exchange no service named, on no known host.</summary>
    public static Flow Unnamed() => new(null, null);

    /// <summary>The flow these observed texts name: a blank or too long service name, or host, reads as unknown (§11 Données).</summary>
    public static Flow Observed(string? service, string? host) =>
        new(service is null ? null : ServiceName.Read(service), host is null ? null : ReadHost(PlainText.Strip(host)));

    private static HostName? ReadHost(string name) => name.Length > 0 && name.Length <= LongestHost ? new HostName(name) : null;
}
