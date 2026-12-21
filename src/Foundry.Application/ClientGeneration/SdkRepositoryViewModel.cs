namespace Foundry.Application.ClientGeneration;

/// <summary>
/// An SDK repository as the Administration and the « SDK » tab show it: the API, the language as Kiota names it, the forge
/// and the repository, and its state: <c>toInitialize</c> until its owner team initialises it, <c>initializing</c> while the
/// pull request of its initialisation is open (<see cref="PullRequest"/>), <c>autonomous</c> once it is merged, on the version
/// of the contract its code was generated from (<see cref="Contract"/>), <c>unknown</c> while its forge tells nothing of it
/// (EP-007). <see cref="Initializable"/> tells the « SDK » tab to offer its initialisation: to a member of the owner team,
/// while it is to initialise. <see cref="Address"/> is the page of the repository on its forge, which the tab links whatever
/// its state.
/// </summary>
public sealed record SdkRepositoryViewModel(string Api, string Language, string Forge, string Repository, string State)
{
    /// <summary>The state of a repository given and not initialised yet.</summary>
    public const string ToInitialize = "toInitialize";

    /// <summary>The state of a repository whose initialisation pull request is open.</summary>
    public const string Initializing = "initializing";

    /// <summary>The state of a repository whose initialisation is merged.</summary>
    public const string Autonomous = "autonomous";

    /// <summary>The state of a repository whose forge tells nothing of it.</summary>
    public const string Unknown = "unknown";

    /// <summary>The page of the repository on its forge, on the « SDK » tab.</summary>
    public string? Address { get; init; }

    /// <summary>The address of the pull request of its initialisation, while it is open.</summary>
    public string? PullRequest { get; init; }

    /// <summary>The version of the contract its code was generated from, once it is autonomous.</summary>
    public string? Contract { get; init; }

    /// <summary>Whether the caller may initialise it now.</summary>
    public bool Initializable { get; init; }
}
