using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// One entry of the section <c>gherkin</c> of <c>.foundry/mappings.yaml</c>: its source as written (a scenario reference
/// <c>file#name</c> or a step pattern) and the operation it links to (E1.3, PRD §14).
/// </summary>
public sealed record GherkinMapping
{
    /// <summary>The reason code of the refusal of a blank source.</summary>
    public const string SourceMissing = "gherkin-mapping-has-a-source";

    /// <summary>The reason code of the refusal of a mapping without operation.</summary>
    public const string OperationMissing = "gherkin-mapping-has-an-operation";

    public GherkinMapping(string source, OperationKey operation)
    {
        Source = string.IsNullOrWhiteSpace(source) ? throw new ArgumentException(SourceMissing, nameof(source)) : source;
        Operation = operation ?? throw new ArgumentException(OperationMissing, nameof(operation));
    }

    public string Source { get; }

    public OperationKey Operation { get; }
}
