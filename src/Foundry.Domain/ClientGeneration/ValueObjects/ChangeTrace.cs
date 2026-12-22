using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>A breaking change and what it touches of the client (FR-505); nothing when no symbol of the client shows it, as a header.</summary>
public sealed record ChangeTrace(ClassifiedChange Change, ValueList<ClientSymbol> Symbols)
{
    internal int NamedBy(CompilerWords words) => Symbols.Select(symbol => symbol.NamedBy(words)).DefaultIfEmpty().Max();
}
