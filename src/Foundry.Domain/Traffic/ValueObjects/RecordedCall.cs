namespace Foundry.Domain.Traffic;

/// <summary>
/// One entry of a recording read as an HTTP call: the host it reached and its exchange, of the same model as a span gives
/// (E2.17, E2.2).
/// </summary>
public sealed record RecordedCall(HostName Host, Exchange Exchange)
{
    internal IEnumerable<string> ExposedCredentials() => Exchange.ExposedCredentials();

    internal IEnumerable<string> ExposedQueryCredentials(ServedHosts hosts) =>
        Exchange.ExposedQueryCredentials(hosts.CredentialsAt(Host));

    internal Exchange WithoutCredentials(ServedHosts hosts) => Exchange.WithoutCredentials(hosts.CredentialsAt(Host));

    internal bool Within(ServedHosts hosts) => hosts.Serves(Host);
}
