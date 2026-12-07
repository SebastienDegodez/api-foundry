using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The person who decided on a path pattern, as the entry point knows them (the OIDC user); not blank (E2.12, §11
/// Audit).
/// </summary>
public sealed record Decider
{
    /// <summary>The reason code of a blank decider.</summary>
    public const string Blank = "decider-blank";

    public Decider(string name)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException(Blank, nameof(name)) : name;
    }

    public string Name { get; }
}
