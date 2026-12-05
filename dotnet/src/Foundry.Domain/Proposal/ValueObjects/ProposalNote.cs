using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What the producer reports about a proposal as a whole: a reason (<c>UnusedDictionary</c>) and its parameters
/// (<c>vat-numbers.yaml</c>, <c>vatNumber</c>); the entry point picks the text.
/// </summary>
public sealed record ProposalNote(string Reason, ValueList<string> Parameters)
{
    public const string UncoveredScenario = "UncoveredScenario";
    public const string ScenarioWithoutExample = "ScenarioWithoutExample";
}
