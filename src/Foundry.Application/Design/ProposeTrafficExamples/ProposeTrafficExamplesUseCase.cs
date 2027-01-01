using Foundry.Application.Shared;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeTrafficExamplesQuery"/>, answering the draft of the proposal: the candidate examples of the API, one per class of the exchanges
/// that match one of its operations, each review item with the calls it stands for (E2.16), written as its APIExamples
/// file (method, path values, query, bodies and status: no header, trace or span of the raw traffic, §11 Données) and
/// submitted as a proposal with the contract, one review item per candidate attached to its operation (E2.3, E1.5). A
/// response field that changed at every call of its class is a Microcks expression (E2.14); a body value the sender
/// masked takes the value the resolution of PRD §9 gives it, the team space's generation settings read only then, or is
/// noted <c>MaskedValueToComplete</c> (E2.15): without seed in the team space every masked value is kept so, and the
/// proposal noted <c>MaskedValuesWithoutSeed</c>. An example of a GraphQL API whose replaced arguments are those of an earlier one is left out, and reported. Refused with <see cref="TrafficCandidatesNotFoundException"/> when no
/// exchange matches the API, and with <c>ApiOwnedByAnotherTeam</c> for another team's API (API ownership rule).
/// </summary>
public sealed class ProposeTrafficExamplesUseCase(
    ITrafficCandidateSources sources,
    IApiExamplesWriterGateway apiExamplesWriter,
    IGenerationSettings generationSettings,
    IDrawSource draws, IUserAuthorization authorization)
{
    private const string MaskedValuesWithoutSeed = "MaskedValuesWithoutSeed";

    public async ValueTask<ProposedExamples> HandleAsync(ProposeTrafficExamplesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireChange(query.TeamSpaceId, query.Api.Name);
        var api = (await TrafficReads.Of(sources.Rest).CandidatesAsync(query.TeamSpaceId, sources.GraphQl.Asked, GraphQlTrafficReads.Of(sources.GraphQl), cancellationToken)).Apis.FirstOrDefault(found => found.Api.Equals(query.Api) && found.Cases.Stream().Any())
            ?? throw new TrafficCandidatesNotFoundException(query.Api);
        api.Owner.RequireChangeBy(query.TeamSpaceId, api.Api);
        var observed = api.Cases;
        var masked = observed.HoldsMaskedValue();
        // Stryker disable once Conditional : equivalent, without a masked value the resolution is never read, only the settings are read for nothing
        var resolution = masked ? await MaskedValueResolutions.OfAsync(generationSettings, draws, query.TeamSpaceId, cancellationToken) : null;
        var cases = observed.Unmasked(resolution);
        ValueList<ProposalNoteDraft> notes = masked && resolution is null ? [new ProposalNoteDraft(MaskedValuesWithoutSeed, [])] : [];
        var slug = ApiSlug.Of(api.Api);
        return new ProposedExamples(
                query.ProposalId,
                query.TeamSpaceId,
                api.Api.Name.Value,
                api.Api.Version.Value,
                slug.Value,
                [new SubmittedFile(new ExamplesFileName(slug).Path(), await apiExamplesWriter.WriteAsync(api.Api, cases.Candidates(), cancellationToken))],
                [.. cases.Stream().Select(found => ExampleDrafts.Draft(found.Candidate()).Observing(found.Calls().Value))],
                [.. cases.GapsFrom(observed).Select(ExampleGenerations.Draft)],
                [.. api.Notices.Select(ExampleGenerations.Notice)],
                notes,
                new SubmittedFile(api.Contract.Name, api.Contract.Content));
    }
}
