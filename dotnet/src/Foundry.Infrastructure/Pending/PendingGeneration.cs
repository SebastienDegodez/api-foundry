using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the adapters a generation needs past the contract reader until they land (EP-015, PR #388: the APIExamples
/// writer and the seeded draws; Java's <c>CucumberScenarioReader</c>): never reached while
/// <see cref="PendingContractReader"/> refuses every contract, each one says so if it is.
/// </summary>
public sealed class PendingGeneration : IApiExamplesWriterGateway, IDrawSource, IScenarioReaderGateway
{
    public string Write(ApiIdentity api, ExampleSet examples) => throw NotPorted("APIExamples writer");

    public IDraws DrawsFor(DrawKey key) => throw NotPorted("seeded draws");

    public IReadOnlyList<Scenario> Read(FeatureDocument feature) => throw NotPorted("Gherkin reader");

    private static InvalidOperationException NotPorted(string adapter) => new($"the {adapter} is not available on this host yet");
}
