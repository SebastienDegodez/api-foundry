using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the AI answers about the gaps of a design, asked of the AI of the team space when it allows one and kept
/// (E4.4, E4.5). Its implementation writes the journal and the outputs of the AI calls and keeps their log, so only the
/// command that fills the gaps holds it; the generation reads the answers kept for its proposal through <see cref="IExampleGapAnswers"/>.
/// </summary>
public interface IExampleGapFilling
{
    /// <summary>
    /// Asks the AI about the gaps of this design and keeps its answers in the AI outputs, awaited, cancelled by the caller's
    /// token. It answers the gaps as this request resolves them: the written answers taken again, those just given, and no
    /// answer for a gap asked of an AI that answered nothing or whose call the journal refused. None when no AI is asked.
    /// </summary>
    ValueTask<IReadOnlyList<AnsweredGap>> FillAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, IExampleContract contract, ValueResolution resolution, AiRegeneration regeneration, CancellationToken cancellationToken);
}
