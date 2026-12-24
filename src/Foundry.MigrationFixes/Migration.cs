using Microsoft.CodeAnalysis;

namespace Foundry.MigrationFixes;

/// <summary>
/// What <c>foundry migrate</c> asks of a compilation, in the file it gives it: the changes whose guide describes a
/// transformation, a line of five fields each (its rank, the type and the member it changes, the calls of the guide in Base64),
/// and the members the version aimed at adds to the client, a line of two (their type, their name), its fields between tabs.
/// </summary>
internal sealed class Migration
{
    /// <summary>The name of the file it is asked in.</summary>
    public const string File = "foundry-migration.asked";

    private readonly IReadOnlyList<ClientMember> added;

    private Migration(IReadOnlyList<Asked> changes, IReadOnlyList<ClientMember> added)
    {
        Changes = changes;
        this.added = added;
    }

    public IReadOnlyList<Asked> Changes { get; }

    public static Migration In(AdditionalText file, CancellationToken cancellationToken)
    {
        var lines = (file.GetText(cancellationToken)?.ToString() ?? string.Empty).Split('\n').Select(line => line.TrimEnd('\r').Split('\t')).ToList();
        return new Migration(
            [.. lines.Where(fields => fields.Length == 5).Select(Asked.Read).OfType<Asked>()],
            [.. lines.Where(fields => fields.Length == 2).Select(fields => new ClientMember(fields[0], fields[1]))]);
    }

    /// <summary>
    /// The members the version adds to this type, optional ones included: each may be the new name of one it removes, which
    /// nothing in the comparison of two contracts tells from a member that is only gone.
    /// </summary>
    public IEnumerable<string> AddedTo(ITypeSymbol? type) => added.Where(member => member.IsOf(type)).Select(member => member.Name);
}
