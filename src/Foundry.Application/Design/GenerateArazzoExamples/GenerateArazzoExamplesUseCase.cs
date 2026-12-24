using Foundry.Application.Shared;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateArazzoExamplesQuery"/> (E3.8): the API ownership rule first, then the team space's
/// generation settings, the existing Arazzo document (<see cref="IArazzoReaderGateway"/>) and the contract, read as a
/// workflow reads it and as a generation designs from it; the domain gives each step an example, reused from the contract
/// or designed with the identifiers the earlier steps propagate, or flags it. When at least one example is designed, the
/// valid ones are written as the API's APIExamples file and answered as the draft of a proposal, one review item each,
/// technique <c>arazzo</c>, with the contract for the checks of E1.10; none otherwise. The caller submits the draft:
/// <see cref="ReadArazzoExamplesUseCase"/> answers what each step was given, from the same inputs.
/// </summary>
public sealed class GenerateArazzoExamplesUseCase
{
    private readonly IArazzoExampleSources sources;
    private readonly IDrawSource draws;
    private readonly IUserAuthorization authorization;
    private readonly ArazzoProposal proposal;

    public GenerateArazzoExamplesUseCase(IArazzoExampleSources sources, IApiExamplesWriterGateway apiExamplesWriter, IDrawSource draws,
        IUserAuthorization authorization)
    {
        this.authorization = authorization;
        this.sources = sources;
        this.draws = draws;
        proposal = new ArazzoProposal(apiExamplesWriter);
    }

    public async ValueTask<ProposedExamples?> GenerateAsync(GenerateArazzoExamplesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpaceId);
        await sources.RequireChangeOfAsync(query.TeamSpaceId, query.Contract, cancellationToken);
        var rest = await sources.ContractAsync(query.Contract, cancellationToken);
        authorization.RequireChange(query.TeamSpaceId, rest.Api.Name);
        var settings = await sources.SettingsAsync(query.TeamSpaceId, cancellationToken);
        var written = await sources.ArazzoAsync(query.Arazzo, cancellationToken);
        var workflowContract = await sources.WorkflowContractAsync(query.Contract, cancellationToken);
        var completed = ArazzoCompletions.Complete(settings, written, workflowContract, rest, draws);
        return completed.Designed.IsEmpty() ? null : await proposal.DraftAsync(query, rest.Api, completed.Designed, cancellationToken);
    }

    /// <summary>Writes the designed examples as the draft of a proposal.</summary>
    private sealed record ArazzoProposal(IApiExamplesWriterGateway Writer)
    {
        internal async ValueTask<ProposedExamples> DraftAsync(GenerateArazzoExamplesQuery query, ApiIdentity api, ExampleSet designed, CancellationToken cancellationToken)
        {
            var slug = ApiSlug.Of(api);
            var file = new SubmittedFile(new ExamplesFileName(slug).Path(), await Writer.WriteAsync(api, designed.Valid(), cancellationToken));
            return new ProposedExamples(
                    query.ProposalId.Value,
                    query.TeamSpaceId,
                    api.Name.Value,
                    api.Version.Value,
                    slug.Value,
                    [file],
                    [.. designed.Stream().Select(ExampleDrafts.Draft)],
                    [],
                    [],
                    [],
                    new SubmittedFile(query.Contract.Name, query.Contract.Content));
        }
    }
}
