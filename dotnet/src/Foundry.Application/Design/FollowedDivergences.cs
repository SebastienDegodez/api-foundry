using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.FieldDivergenceListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// The divergences a team space sees now (<see cref="ListFieldDivergencesUseCase"/>: its own and common APIs only, §11
/// Isolation), each with what follows it by the team's divergence settings and the decisions of its journal (E2.6, E2.10).
/// Shared by the follow-ups, the decisions, the test proposal and the departures of a contract. Reads only.
/// </summary>
internal sealed class FollowedDivergences(
    ListFieldDivergencesUseCase divergences, ITeamDivergenceSettingsGateway settings, IDivergenceDecisionJournalGateway journal)
{
    /// <summary>The decisions a team space's journal keeps at most (§11 Audit).</summary>
    internal const int Limit = 10_000;

    /// <summary>The divergences of this team space and their follow-up.</summary>
    internal Followed Of(TeamSpaceId teamSpaceId)
    {
        var listed = divergences.Handle(new ListFieldDivergencesQuery(teamSpaceId));
        var handling = settings.HandlingOf(teamSpaceId);
        var decisions = new DivergenceDecisions(journal.Decisions(teamSpaceId, Limit));
        IReadOnlyList<FollowedDivergence> followed =
        [
            .. from api in listed.Apis
               from operation in api.Operations
               from divergence in operation.Divergences
               let reference = new DivergenceReference(
                   api.ApiName, api.ApiVersion, operation.Operation, divergence.Part, divergence.Location, divergence.Field, divergence.Rule)
               let subject = Subject(reference)
               where subject is not null
               select new FollowedDivergence(api, reference, divergence, subject, decisions.FollowUp(subject, handling), decisions.On(subject)),
        ];
        return new Followed(handling, followed);
    }

    /// <summary>The divergence this reference names, as the journal keeps it: none when its location or rule is not one the catalogue knows.</summary>
    private static DivergenceSubject? Subject(DivergenceReference reference)
    {
        var location = Enum.GetValues<DivergenceLocation>().Where(known => known.Identifier() == reference.Location).Cast<DivergenceLocation?>().FirstOrDefault();
        var rule = DivergenceRule.Values.FirstOrDefault(known => known.Identifier() == reference.Rule);
        if (location is not { } at || rule is null)
        {
            return null;
        }

        return new DivergenceSubject(
            ApiIdentity.Of(reference.ApiName, reference.ApiVersion),
            new DivergencePoint(
                new OperationKey(reference.Operation),
                new DivergenceKey(new DivergencePlace(reference.Part, new DivergenceField(at, Path(reference.Field))), rule)));
    }

    private static FieldPath Path(string field) => field.Length == 0 ? FieldPath.Root() : new FieldPath([.. field.Split('.')]);

    /// <summary>The divergences of a team space and its settings.</summary>
    internal sealed record Followed(DivergenceHandling Handling, IReadOnlyList<FollowedDivergence> Divergences)
    {
        /// <summary>The divergence this reference names, if the team space sees it now.</summary>
        internal FollowedDivergence? Find(DivergenceReference reference) =>
            Divergences.FirstOrDefault(followed => followed.Reference.Equals(reference));

        /// <summary>The divergences of this API.</summary>
        internal IReadOnlyList<FollowedDivergence> Of(ApiIdentity api) => [.. Divergences.Where(followed => followed.Subject.Api.Equals(api))];
    }

    /// <summary>
    /// One divergence: the API it diverges in, its reference, its view, the subject the journal keeps, what follows it and
    /// the decision standing on it.
    /// </summary>
    internal sealed record FollowedDivergence(
        ApiDivergences Api,
        DivergenceReference Reference,
        DivergenceView Divergence,
        DivergenceSubject Subject,
        DivergenceFollowUp FollowUp,
        DivergenceDecided? Decided)
    {
        /// <summary>The choice standing on it, none when nobody decided.</summary>
        internal DivergenceChoice? Choice() => Decided?.Verdict.Choice;

        /// <summary>Its follow-up, as the screens read it.</summary>
        internal FollowUpViewModel View() =>
            new(
                Reference,
                FollowUp.Treatment.Identifier(),
                FollowUp.Alerts(),
                FollowUp.PullRequest().Identifier(),
                FollowUp.AwaitsDecision(Choice()),
                Choice() is { } choice ? choice.Identifier() : "none",
                Decided?.Stamp.Decider.Name,
                Decided?.Stamp.DecidedAt);
    }
}
