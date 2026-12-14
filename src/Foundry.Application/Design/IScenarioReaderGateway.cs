using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Reads the scenarios of a Gherkin feature document, in file order (E1.3). The document is only read, never written.
/// </summary>
public interface IScenarioReaderGateway
{
    IReadOnlyList<Scenario> Read(FeatureDocument feature);

    /// <summary>The async twin of <see cref="Read"/>: the same scenarios, read without blocking.</summary>
    ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken);
}
