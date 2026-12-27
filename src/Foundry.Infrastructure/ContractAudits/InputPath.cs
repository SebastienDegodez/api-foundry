namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The path of keys to a node a request may take, and how many of them lead to the innermost readOnly property that holds
/// it (0 for none): what a request takes above that property does not bring the node, only a reference to it or into it does.
/// </summary>
internal sealed record InputPath(List<string> Keys, int ReadOnlyDepth)
{
    /// <summary>The pointers that bring the node when a request reaches one of them, the outermost first.</summary>
    public IEnumerable<string> Holders() => JsonPointer.Enclosing(Keys).Skip(Math.Max(0, ReadOnlyDepth - 1));
}
