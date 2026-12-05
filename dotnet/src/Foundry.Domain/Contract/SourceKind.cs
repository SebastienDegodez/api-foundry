namespace Foundry.Domain.Contract;

/// <summary>Where an audited contract was read from: Microcks, a git repository, or a file of the person's machine (E1.1).</summary>
public sealed record SourceKind
{
    private SourceKind(string identifier) => Identifier = identifier;

    public static SourceKind Microcks => new("microcks");

    public static SourceKind Git => new("git");

    public static SourceKind File => new("file");

    public string Identifier { get; }

    /// <summary>The source of this identifier, whatever its case.</summary>
    public static SourceKind Named(string identifier) =>
        new[] { Microcks, Git, File }.First(source => string.Equals(source.Identifier, identifier, StringComparison.OrdinalIgnoreCase));
}
