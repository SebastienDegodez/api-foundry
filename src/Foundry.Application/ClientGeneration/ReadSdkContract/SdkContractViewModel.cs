namespace Foundry.Application.ClientGeneration;

/// <summary>
/// A contract Foundry imported for an SDK (EP-007): the API and its version, the repository and the commit its text is at, and
/// the address of the mock the client aims at.
/// </summary>
public sealed record SdkContractViewModel(string Api, string Version, string Repository, string Commit, string Mock);
