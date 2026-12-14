using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateArazzoExamplesCommand"/> (E3.8): the API ownership rule first, then the team space's
/// generation settings, the existing Arazzo document (<see cref="IArazzoReaderGateway"/>) and the contract, read as a
/// workflow reads it and as a generation designs from it; the domain gives each step an example, reused from the contract
/// or designed with the identifiers the earlier steps propagate, or flags it. When at least one example is designed, the
/// valid ones are written as the API's APIExamples file and submitted, one review item each, technique <c>arazzo</c>, with
/// the contract for the checks of E1.10. Answers nothing: <see cref="ReadArazzoExamplesUseCase"/> answers what each step
/// was given, from the same inputs.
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
        IProposalSubmissions submitProposal,
        IDrawSource draws)
    {
        this.rights = rights;
        this.generationSettings = generationSettings;
        inputs = new ArazzoInputs(arazzoReader, workflowContracts, contractReader, draws);
        proposal = new ArazzoProposal(apiExamplesWriter, submitProposal);
    }

    public async Task GenerateAsync(GenerateArazzoExamplesCommand command, CancellationToken cancellationToken)
    {
        await rights.RequireChangeOfAsync(command.TeamSpaceId, command.Contract, cancellationToken);
        var settings = await generationSettings.OfAsync(command.TeamSpaceId, cancellationToken);
        var written = await inputs.ArazzoReader.ReadAsync(command.Arazzo, cancellationToken);
        var rest = await inputs.ContractReader.ReadAsync(command.Contract, cancellationToken);
        var workflowContract = await inputs.WorkflowContracts.ReadAsync(command.Contract, cancellationToken);
        var completed = ArazzoCompletions.Complete(settings, written, workflowContract, rest, inputs.Draws);
        if (!completed.Designed.IsEmpty())
        {
            await proposal.SubmitAsync(command, rest.Api, completed.Designed, cancellationToken);
        }
    }

    /// <summary>The gateways that read the document and the contract, and the draws.</summary>
    private sealed record ArazzoInputs(
        IArazzoReaderGateway ArazzoReader, IWorkflowContractsGateway WorkflowContracts, IContractReaderGateway ContractReader, IDrawSource Draws);

    /// <summary>Writes and submits the designed examples as a proposal.</summary>
    private sealed record ArazzoProposal(IApiExamplesWriterGateway Writer, IProposalSubmissions SubmitProposal)
    {
        internal async Task SubmitAsync(GenerateArazzoExamplesCommand command, ApiIdentity api, ExampleSet designed, CancellationToken cancellationToken)
        {
            var slug = ApiSlug.Of(api);
            var file = new SubmittedFile(new ExamplesFileName(slug).Path(), await Writer.WriteAsync(api, designed.Valid(), cancellationToken));
            await SubmitProposal.SubmitAsync(
                new SubmitProposalCommand(
                    command.ProposalId.Value,
                    command.TeamSpaceId,
                    api.Name.Value,
                    api.Version.Value,
                    slug.Value,
                    [file],
                    [.. designed.Stream().Select(ExampleDrafts.Draft)],
                    [],
                    [],
                    [],
                    new SubmittedFile(command.Contract.Name, command.Contract.Content)),
                cancellationToken);
        }
    }
}
