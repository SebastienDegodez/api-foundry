namespace Foundry.Application.Shared.Design;

/// <summary>
/// Published language: the hosts the contracts of a team space are served at, as plain text, lower-case, sorted, without
/// duplicates, and the sources that did not answer (<see cref="TeamContract.Microcks"/>, <see cref="TeamContract.Git"/>),
/// and, for each host, the query parameters the contracts served at it declare as API keys, lower-case, sorted, without
/// duplicates (E2.17).
/// </summary>
public sealed record ServedHostNames(
    IReadOnlyList<string> Hosts,
    IReadOnlyList<string> Unreached,
    IReadOnlyDictionary<string, IReadOnlyList<string>> QueryKeys);
