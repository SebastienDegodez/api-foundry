using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What an agent asks of the text of a contract: the line to start at, or the word to go to, read a few lines before the first one that
/// contains it; neither, its start.
/// </summary>
public sealed record ExcerptAsked(int? From, string? Containing)
{
    private const int LinesBefore = 10;

    internal int StartWith(ValueList<int> found) => From ?? found.Select(line => Math.Max(1, line - LinesBefore)).FirstOrDefault(1);
}
