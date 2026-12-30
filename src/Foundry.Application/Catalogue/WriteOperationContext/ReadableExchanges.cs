namespace Foundry.Application.Catalogue;

/// <summary>What an agent may read of the examples of an operation (requests and responses, or the headers and the content of messages), in the order of the page, and how many of the first are written in full.</summary>
internal sealed record ReadableExchanges(IReadOnlyList<OperationContextMarkdown> Readable, int InFull)
{
    public int Cut() => Readable.Count - InFull;
}
