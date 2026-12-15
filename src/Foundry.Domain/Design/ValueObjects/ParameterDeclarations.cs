namespace Foundry.Domain.Design;

/// <summary>
/// What the contract declares of the parameters of an operation besides their schemas: by name, the values its named examples
/// give the path parameters (PRD §5), and what a request must send (#626).
/// </summary>
internal sealed class ParameterDeclarations(IReadOnlyDictionary<string, IReadOnlyList<ExampleValue>> served, RequestRequirements requirements)
{
    private readonly Dictionary<string, IReadOnlyList<ExampleValue>> served = new(served);

    internal RequestRequirements Requirements { get; } = requirements;

    /// <summary>The values the contract's named examples give that parameter.</summary>
    internal IReadOnlyList<ExampleValue> Served(string name) => served.GetValueOrDefault(name) ?? [];
}
