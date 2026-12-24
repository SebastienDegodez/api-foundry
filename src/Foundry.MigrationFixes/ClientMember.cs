using Microsoft.CodeAnalysis;

namespace Foundry.MigrationFixes;

/// <summary>
/// A member of the client, by the full name of its type and its own. A type nested in another is named as if it were not, as
/// <c>foundry migrate</c> reads the client.
/// </summary>
internal sealed class ClientMember(string type, string name)
{
    public string Name { get; } = name;

    /// <summary>Whether this type has it, its own or of one it derives from.</summary>
    public bool IsOf(ITypeSymbol? holder)
    {
        for (var current = holder; current is not null; current = current.BaseType)
        {
            if (current.ContainingNamespace?.ToDisplayString() + "." + current.Name == type)
            {
                return true;
            }
        }
        return false;
    }
}
