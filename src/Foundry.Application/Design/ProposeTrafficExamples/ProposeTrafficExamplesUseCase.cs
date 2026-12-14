using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeTrafficExamplesCommand"/>: the candidate examples of the API, one per class of the exchanges
/// that match one of its operations, each review item with the calls it stands for (E2.16), written as its APIExamples
/// file (method, path values, query, bodies and status: no header, trace or span of the raw traffic, §11 Données) and
/// submitted as a proposal with the contract, one review item per candidate attached to its operation (E2.3, E1.5). A
/// response field that changed at every call of its class is a Microcks expression (E2.14); a body value the sender
/// masked takes the value the resolution of PRD §9 gives it, the team space's generation settings read only then, or is
/// noted <c>MaskedValueToComplete</c> (E2.15): without seed in the team space every masked value is kept so, and the
/// proposal noted <c>MaskedValuesWithoutSeed</c>. Refused with <see cref="TrafficCandidatesNotFoundException"/> when no
/// exchange matches the API, and with <c>ApiOwnedByAnotherTeam</c> for another team's API (API ownership rule).
/// </summary>
public sealed class ProposeTrafficExamplesUseCase(
    ITrafficDesignSources sources,
    IApiExamplesWriterGateway apiExamplesWriter,
    IProposalSubmissions submitProposal,
    IGenerationSettings generationSettings,
    IDrawSource draws)
{
    private const string MaskedValuesWithoutSeed = "MaskedValuesWithoutSeed";

    public async Task HandleAsync(ProposeTrafficExamplesCommand command, CancellationToken cancellationToken)
    {
        var api = TrafficCandidates.Of(await TrafficReads.Of(sources).ObservedAsync(command.TeamSpaceId, cancellationToken)).Apis.FirstOrDefault(found => found.Api.Equals(command.Api))
            ?? throw new TrafficCandidatesNotFoundException(command.Api);
        api.Owner.RequireChangeBy(command.TeamSpaceId, api.Api);
        var observed = api.Cases;
        var masked = observed.HoldsMaskedValue();
        // Stryker disable once Conditional : equivalent, without a masked value the resolution is never read, only the settings are read for nothing
        var resolution = masked ? await Resolution(command.TeamSpaceId, cancellationToken) : null;
        var cases = observed.Unmasked(resolution);
        ValueList<ProposalNoteDraft> notes = masked && resolution is null ? [new ProposalNoteDraft(MaskedValuesWithoutSeed, [])] : [];
        var slug = ApiSlug.Of(api.Api);
        await submitProposal.SubmitAsync(
            new SubmitProposalCommand(
                command.ProposalId,
                command.TeamSpaceId,
                api.Api.Name.Value,
                api.Api.Version.Value,
                slug.Value,
                [new SubmittedFile(new ExamplesFileName(slug).Path(), await apiExamplesWriter.WriteAsync(api.Api, cases.Candidates(), cancellationToken))],
                [.. cases.Stream().Select(found => ExampleDrafts.Draft(found.Candidate()).Observing(found.Calls().Value))],
                [],
                [],
                notes,
                new SubmittedFile(api.Contract.Name, api.Contract.Content)),
            cancellationToken);
    }

    /// <summary>
    /// The value resolution of PRD §9 for the team space, as a generation builds it: the contract, the team's dictionaries
    /// and promoted memory, <c>generators.format v1</c> drawing from its seed; none when the team space has no seed, its
    /// masked values then kept to complete rather than the proposal refused (E2.15).
    /// </summary>
    private async ValueTask<ValueResolution?> Resolution(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await generationSettings.IfSeededAsync(teamSpaceId, cancellationToken) is { } settings
            ? ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(TeamDictionaryDrafts.Dictionaries(settings, draws))
                .With(TeamDictionaryDrafts.Memory(settings, draws))
            : null;
}
