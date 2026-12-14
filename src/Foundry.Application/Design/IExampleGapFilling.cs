using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the AI answers about the gaps of a design, asked of the AI of the team space when it allows one and kept
/// (E4.4, E4.5). Its implementation writes the journal and the outputs of the AI calls and keeps their log, so only the
/// command that fills the gaps holds it; the generation reads the kept answers through <see cref="IExampleGapAnswers"/>.
/// </summary>
public interface IExampleGapFilling
{
    /// <summary>Asks the AI about the gaps of this design and keeps its answers, awaited, cancelled by the caller's token.</summary>
    ValueTask FillAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration, CancellationToken cancellationToken);
}
