using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port, read only: the design of the examples of a generation, its gaps filled with the AI answers already kept for the
/// team space (E4.4, E4.5, E1.7). It asks no AI and writes nothing: the answers are asked and kept by the command that
/// fills the gaps (<see cref="IExampleGapFilling"/>).
/// </summary>
public interface IExampleGapAnswers
{
    /// <summary>The design with the kept answers its gaps accept, or without AI when the team space has none.</summary>
    ValueTask<ExampleDesign> DesignAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, CancellationToken cancellationToken);
}
