namespace Foundry.Application.ClientGeneration;

/// <summary>
/// An SDK repository as the Administration and the « SDK » tab show it: the API, the language as Kiota names it, the forge
/// and the repository, and its state: <c>toInitialize</c> until its owner team initialises it, <c>initializing</c> while the
/// pull request of its initialisation is open (<see cref="PullRequest"/>); once it is merged, on the version of the contract its
/// code was generated from (<see cref="Contract"/>), <c>upToDate</c> when that version is in force,
/// <c>regenerationInReview</c> while a pull request (<see cref="PullRequest"/>) proposes another one
/// (<see cref="Regeneration"/>), <c>regenerationExpected</c> before that pull request, on the version in force
/// (<see cref="Regeneration"/>), <c>autonomous</c> when no version is in force; <c>unknown</c> while its forge tells nothing of it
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

    /// <summary>The state of a repository whose initialisation is merged, of an API without a contract in force to compare its code to.</summary>
    public const string Autonomous = "autonomous";

    /// <summary>The state of a repository whose code is generated from the contract in force.</summary>
    public const string UpToDate = "upToDate";

    /// <summary>The state of a repository whose code is late, its regeneration proposed by an open pull request.</summary>
    public const string RegenerationInReview = "regenerationInReview";

    /// <summary>The state of a repository whose code is late, without a pull request open.</summary>
    public const string RegenerationExpected = "regenerationExpected";

    /// <summary>The state of a repository whose forge tells nothing of it.</summary>
    public const string Unknown = "unknown";

    /// <summary>The page of the repository on its forge, on the « SDK » tab.</summary>
    public string? Address { get; init; }

    /// <summary>The address of the pull request of its initialisation, or of its regeneration, while it is open.</summary>
    public string? PullRequest { get; init; }

    /// <summary>The version of the contract its code was generated from, once it is autonomous.</summary>
    public string? Contract { get; init; }

    /// <summary>The version of the contract its regeneration is in review for, or expected for; none when it is not late.</summary>
    public string? Regeneration { get; init; }

    /// <summary>Whether the caller may initialise it now.</summary>
    public bool Initializable { get; init; }
}
