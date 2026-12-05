using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// What the contracts of a team space say of the traffic a recording may give: the hosts they are served at, the scope
/// of an imported recording, a call to any other host ignored, and, for each host, the query parameters that carry a
/// credential, those the contracts served at that host declare included (E2.17, §11 Données). A name one contract
/// declares is no credential at a host it is not served at.
/// </summary>
public sealed record ServedHosts(IReadOnlySet<HostName> Hosts, IReadOnlyDictionary<HostName, CredentialQuery> Declared)
{
    /// <summary>The hosts of these names, a blank one left out.</summary>
    public static ServedHosts Named(IEnumerable<string> names) => Named(names, new Dictionary<string, IEnumerable<string>>());

    /// <summary>
    /// The hosts of these names, a blank one left out, and the query parameters the contracts served at each host declare
    /// as API keys.
    /// </summary>
    public static ServedHosts Named(IEnumerable<string> names, IEnumerable<KeyValuePair<string, IEnumerable<string>>> queryKeys) =>
        new(names.Where(name => !PlainText.IsBlank(name)).Select(name => new HostName(name)).ToHashSet(),
            queryKeys.Where(keys => !PlainText.IsBlank(keys.Key))
                .GroupBy(keys => new HostName(keys.Key), keys => CredentialQuery.Standard().Declaring(keys.Value))
                .ToDictionary(group => group.Key, group => group.Aggregate((one, other) => one.Declaring(other.Names))));

    public bool Serves(HostName host) => Hosts.Contains(host);

    /// <summary>The query parameters that carry a credential in a call to that host.</summary>
    public CredentialQuery CredentialsAt(HostName host) => Declared.GetValueOrDefault(host) ?? CredentialQuery.Standard();

    public bool Equals(ServedHosts? other) =>
        other is not null
        && Hosts.SetEquals(other.Hosts)
        && Declared.Count == other.Declared.Count
        && Declared.All(entry => other.Declared.GetValueOrDefault(entry.Key) == entry.Value);

    public override int GetHashCode() => Hosts.Count;
}
