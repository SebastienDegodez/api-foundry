using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>What is told of a part of a document, read once however many others refer to it: a short text may name a long part thousands of times.</summary>
internal sealed class ToldOnce<TPart, TTold>(Func<TPart, TTold> tell)
    where TPart : JsonNode
{
    private readonly Dictionary<TPart, TTold> told = new(ReferenceEqualityComparer.Instance);

    internal TTold Of(TPart part) => told.TryGetValue(part, out var known) ? known : told[part] = tell(part);
}
