using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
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
    private readonly IOwnedApis rights;
    private readonly IGenerationSettings generationSettings;
    private readonly ArazzoInputs inputs;
    private readonly ArazzoProposal proposal;

    public GenerateArazzoExamplesUseCase(
        IOwnedApis rights,
        IGenerationSettings generationSettings,
        IArazzoReaderGateway arazzoReader,
        IWorkflowContractsGateway workflowContracts,
        IContractReaderGateway contractReader,
        IApiExamplesWriterGateway apiExamplesWriter,
        IDrawSource draws)
    {
        this.rights = rights;
        this.generationSettings = generationSettings;
        inputs = new ArazzoInputs(arazzoReader, workflowContracts, contractReader, draws);
        proposal = new ArazzoProposal(apiExamplesWriter);
    }

    public async ValueTask<ProposedExamples?> GenerateAsync(GenerateArazzoExamplesQuery query, CancellationToken cancellationToken)
    {
        await rights.RequireChangeOfAsync(query.TeamSpaceId, query.Contract, cancellationToken);
        var settings = await generationSettings.OfAsync(query.TeamSpaceId, cancellationToken);
        var written = await inputs.ArazzoReader.ReadAsync(query.Arazzo, cancellationToken);
        var rest = await inputs.ContractReader.ReadAsync(query.Contract, cancellationToken);
        var workflowContract = await inputs.WorkflowContracts.ReadAsync(query.Contract, cancellationToken);
        var completed = ArazzoCompletions.Complete(settings, written, workflowContract, rest, inputs.Draws);
        return completed.Designed.IsEmpty() ? null : await proposal.DraftAsync(query, rest.Api, completed.Designed, cancellationToken);
    }

    /// <summary>The gateways that read the document and the contract, and the draws.</summary>
    private sealed record ArazzoInputs(
        IArazzoReaderGateway ArazzoReader, IWorkflowContractsGateway WorkflowContracts, IContractReaderGateway ContractReader, IDrawSource Draws);

    /// <summary>Writes the designed examples as the draft of a proposal.</summary>
    private sealed record ArazzoProposal(IApiExamplesWriterGateway Writer)
    {
        internal async ValueTask<ProposedExamples> DraftAsync(GenerateArazzoExamplesQuery query, ApiIdentity api, ExampleSet designed, CancellationToken cancellationToken)
        {
            var slug = ApiSlug.Of(api);
            var file = new SubmittedFile(new ExamplesFileName(slug).Path(), await Writer.WriteAsync(api, designed.Valid(), cancellationToken));
            return new ProposedExamples(
                new SubmitProposalCommand(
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
                    new SubmittedFile(query.Contract.Name, query.Contract.Content)));
        }
    }
}
