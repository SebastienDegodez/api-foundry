namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The git forge a repository lives on (E1.1, E1.5), named as a team names it in its settings (<c>github</c>,
/// <c>azure-devops</c>), with the number of segments its repositories are named by (<c>owner/name</c> on GitHub,
/// <c>organization/project/repository</c> on Azure DevOps). A repository always carries its forge, so each gateway
/// reaches only the repositories of its own forge. Shared kernel.
/// </summary>
public sealed class Forge
{
    private readonly string displayName;
    private readonly int segments;

    private Forge(string displayName, int segments)
    // Stryker disable once Block : the constructor of the two forges, run by their static initializers before Stryker activates a mutant
    {
        this.displayName = displayName;
        this.segments = segments;
    }

    public static Forge GitHub { get; } = new("GitHub", 2);

    public static Forge AzureDevOps { get; } = new("Azure DevOps", 3);

    /// <summary>Its name in settings and requests: <c>github</c>, <c>azure-devops</c>.</summary>
    public string Identifier => displayName.ToLowerInvariant().Replace(' ', '-');

    /// <summary>Its name for a person: <c>GitHub</c>, <c>Azure DevOps</c>.</summary>
    public string DisplayName => displayName;

    internal int Segments => segments;

    /// <summary>
    /// The forge of this name (<c>github</c>, <c>azure-devops</c>); refused with <see cref="RepositoryLocationInvalidException"/>
    /// otherwise.
    /// </summary>
    public static Forge Named(string? text) =>
        new[] { GitHub, AzureDevOps }.FirstOrDefault(forge => forge.Identifier == text)
        ?? throw new RepositoryLocationInvalidException(text ?? "null");

    /// <summary>
    /// A repository name as this forge keeps it: GitHub names owners and repositories regardless of case, so
    /// <c>Payments/Order-API</c> is <c>payments/order-api</c>; Azure DevOps names stay as written, as a person reads
    /// them, and its bindings still cover them whatever their case.
    /// </summary>
    public string Normalized(string? name) => this == GitHub ? (name ?? "null").ToLowerInvariant() : name ?? "null";

    /// <summary>
    /// Refuses, with <see cref="RepositoryLocationInvalidException"/>, a text that is not the start of this forge's repository
    /// names: at least one segment, fewer than a repository has (<c>owner</c> on GitHub; <c>organization</c> or
    /// <c>organization/project</c> on Azure DevOps).
    /// </summary>
    public void RequirePrefix(string? text) => GitNames.Between(text, 1, segments - 1);
}
