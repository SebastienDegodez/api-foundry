using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What heads a scenario (E1.3): its title, and the operation its <c>@operation:VERB_/path</c> tag names, if any.</summary>
public sealed record ScenarioHeading(ScenarioTitle Title, OperationKey? TaggedOperation)
{
    internal ScenarioReference Reference() => Title.Reference;
}
