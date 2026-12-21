namespace Foundry.Application.ClientGeneration;

/// <summary>
/// An SDK repository as the Administration and the « SDK » tab show it: the API, the language as Kiota names it, the forge
/// and the repository, and its state, <c>toInitialize</c> until its owner team initialises it (EP-007).
/// </summary>
public sealed record SdkRepositoryViewModel(string Api, string Language, string Forge, string Repository, string State)
{
    /// <summary>The state of a repository given and not initialised yet.</summary>
    public const string ToInitialize = "toInitialize";
}
