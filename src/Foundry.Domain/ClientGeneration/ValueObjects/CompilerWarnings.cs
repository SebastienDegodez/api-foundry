namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What the compiler warns of in the consumer's code before any fix is made, first-class collection (FR-505): it is not the doing
/// of a fix, even in a project whose build refuses warnings.
/// </summary>
public sealed class CompilerWarnings(IEnumerable<CompilerFinding> findings)
{
    private readonly ILookup<string, SourceLine> lines = findings.ToLookup(finding => finding.Words.Message, finding => finding.Line);

    public static CompilerWarnings None => new([]);

    /// <summary>The lines this is said of.</summary>
    internal IEnumerable<SourceLine> Of(string message) => lines[message];
}
