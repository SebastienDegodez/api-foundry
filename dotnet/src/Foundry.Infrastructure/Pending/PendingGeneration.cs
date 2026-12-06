using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the Gherkin reader a generation from scenarios needs until it lands (Java's <c>CucumberScenarioReader</c>):
/// a generation that reaches it is answered 501.
/// </summary>
public sealed class PendingGeneration : IScenarioReaderGateway
{
    public IReadOnlyList<Scenario> Read(FeatureDocument feature) => throw NotPorted("Gherkin reader");

    private static AdapterNotPortedException NotPorted(string adapter) => new(adapter);
}
