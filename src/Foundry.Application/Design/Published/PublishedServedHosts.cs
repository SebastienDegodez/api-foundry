namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: the hosts the contracts of a team space are served at, as plain text, lower-case, sorted, without
/// duplicates, the sources that did not answer, and, for each host, the query parameters the contracts served at it declare
/// as API keys (E2.17).
/// </summary>
public sealed record PublishedServedHosts(
    IReadOnlyList<string> Hosts,
    IReadOnlyList<string> Unreached,
    IReadOnlyDictionary<string, IReadOnlyList<string>> QueryKeys);
