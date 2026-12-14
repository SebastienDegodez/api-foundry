using Foundry.Application.Design;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The generation of an uploaded contract on an instance with AI engines, in the order the entry point sends it: the
/// command that fills the gaps of the design, then the query that answers the draft from the answers it kept.
/// </summary>
internal sealed class AiGeneration(FillExampleGapsUseCase fill, ProposeContractExamplesUseCase propose)
{
    /// <summary>The query alone: the draft from the answers already kept, no AI asked.</summary>
    internal ValueTask<ProposedExamples> ReadAsync(GenerateExamplesQuery query, CancellationToken cancellationToken) =>
        propose.HandleAsync(query, cancellationToken);

    internal ValueTask<ProposedExamples> HandleAsync(GenerateExamplesQuery query, CancellationToken cancellationToken) =>
        HandleAsync(query, AiRegeneration.NotRequested, cancellationToken);

    internal async ValueTask<ProposedExamples> HandleAsync(GenerateExamplesQuery query, AiRegeneration regeneration, CancellationToken cancellationToken)
    {
        await FillAsync(query, regeneration, cancellationToken);
        return await propose.HandleAsync(query, cancellationToken);
    }

    /// <summary>The command alone: the AI asked and its answers kept for the proposal of the query.</summary>
    internal ValueTask FillAsync(GenerateExamplesQuery query, AiRegeneration regeneration, CancellationToken cancellationToken) =>
        fill.HandleAsync(
            new FillExampleGapsCommand(new ProposalId(query.ProposalId), query.TeamSpaceId, new ExampleGapSource.Upload(query.Contract), query.Techniques, regeneration),
            cancellationToken);
}
