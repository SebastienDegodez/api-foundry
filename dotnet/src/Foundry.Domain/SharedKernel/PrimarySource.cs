namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The source a team space designates primary for the contracts both Microcks and its repository hold (E2.4, PRD §10
/// <c>sources.primary</c>): the only one Foundry ever proposes to change; the other, secondary, is compared with it and
/// never changed. Shared kernel of Team context and Contract governance. The repository unless the team designates
/// Microcks.
/// </summary>
public sealed class PrimarySource
{
    private PrimarySource(string identifier)
    {
        Identifier = identifier;
    }

    public static PrimarySource Microcks { get; } = new("microcks");

    public static PrimarySource Git { get; } = new("git");

    /// <summary><c>microcks</c> or <c>git</c>, as <c>config.yaml</c> writes it.</summary>
    public string Identifier { get; }

    /// <summary>The source that text designates: Microcks for <c>microcks</c>, whatever its case, the repository otherwise.</summary>
    public static PrimarySource Designated(string text) => Named(text) ?? Git;

    /// <summary>The source that text names, <c>microcks</c> or <c>git</c> whatever its case; none for any other text.</summary>
    public static PrimarySource? Named(string text) =>
        new[] { Microcks, Git }.FirstOrDefault(source =>
            string.Equals(source.Identifier, text.Trim(), StringComparison.OrdinalIgnoreCase));
}
