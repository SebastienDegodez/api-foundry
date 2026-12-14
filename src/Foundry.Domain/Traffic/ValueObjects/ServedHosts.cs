namespace Foundry.Domain.Traffic;

/// <summary>
/// What the contracts of a team space say of the traffic a recording may give: the hosts they are served at, the scope
/// of an imported recording, a call to any other host ignored, and, for each host, the query parameters that carry a
/// credential, those the contracts served at that host declare included (E2.17, §11 Données). A name one contract
/// declares is no credential at a host it is not served at.
/// </summary>
public sealed class ServedHosts(IReadOnlySet<HostName> hosts, IReadOnlyDictionary<HostName, CredentialQuery> declared)
{
    public IReadOnlySet<HostName> Hosts { get; } = hosts;

    public IReadOnlyDictionary<HostName, CredentialQuery> Declared { get; } = declared;

    /// <summary>The hosts of these names, a blank one left out.</summary>
    public static ServedHosts Named(IEnumerable<string> names) => Named(names, new Dictionary<string, IEnumerable<string>>());

    /// <summary>
    /// The hosts of these names, a blank one left out, and the query parameters the contracts served at each host declare
    /// as API keys.
    /// </summary>
    public static ServedHosts Named(IEnumerable<string> names, IEnumerable<KeyValuePair<string, IEnumerable<string>>> queryKeys) =>
        new(names.Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => new HostName(name)).ToHashSet(),
            queryKeys.Where(keys => !string.IsNullOrWhiteSpace(keys.Key))
                .GroupBy(keys => new HostName(keys.Key), keys => CredentialQuery.Standard().Declaring(keys.Value))
                .ToDictionary(group => group.Key, group => group.Aggregate((one, other) => one.Declaring(other.Names))));

    /// <summary>
    /// The scope of a HAR import (E2.17): the hosts of the contracts and the query parameters they declare as API keys, or a
    /// refusal (<see cref="ContractSourcesUnreachableException"/>) when a contract source did not answer, since a recording
    /// could then be imported out of scope.
    /// </summary>
    public static ServedHosts Open(IReadOnlyList<string> hosts, IReadOnlyList<string> unreached, IEnumerable<KeyValuePair<string, IEnumerable<string>>> queryKeys) =>
        unreached.Count > 0
            ? throw new ContractSourcesUnreachableException(unreached)
            : Named(hosts, queryKeys);

    public bool Serves(HostName host) => Hosts.Contains(host);

    /// <summary>The query parameters that carry a credential in a call to that host.</summary>
    public CredentialQuery CredentialsAt(HostName host) => Declared.GetValueOrDefault(host) ?? CredentialQuery.Standard();
}
