using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractUpdates"/> (E2.10, E2.13): what the contract of that API departs from in the
/// traffic the team space sees (<see cref="IContractDepartures"/>), the contract as its source holds it now
/// (<see cref="ContractNoLongerFoundException"/> otherwise, <see cref="ImportedContractsUnavailableException"/> when Microcks
/// does not answer), the edits the domain decides (<see cref="TrafficCorrector"/>) applied to its
/// original text by the <see cref="IContractEditor"/>, every other line kept byte for byte. One correction per departure
/// and per addition, cited <c>diff.classifier v1</c>; an operation whose path pattern awaits a person is said, never
/// dropped silently. The departures already prove the contract is the caller's to change: those of another team's API
/// are never shown. Writes nothing, records nothing.
/// </summary>
public sealed class ContractUpdateAnswers(
    IContractDepartures departures, IImportedContractTexts imported, ITeamContracts teams, IContractEditor editor) : IContractUpdates
{
    private const string Separator = " · ";
    private const string Status = "status";
    private const string Body = "body";
    private const string Path = "path";

    private static readonly string Citation = CompatibilityClassifier.Algorithm.Text();

    public async ValueTask<ContractCorrectionViewModel> UpdateAsync(UpdateContractToTrafficQuery query, CancellationToken cancellationToken)
    {
        var teamSpaceId = query.TeamSpaceId;
        var api = query.Api;
        var departed = await departures.OfAsync(teamSpaceId, api, cancellationToken);
        var located = await LocatedContract.OfAsync(
            departed.Source,
            departed.Artifact,
            () => imported.TextOfAsync(api, cancellationToken),
            () => teams.AtAsync(teamSpaceId, departed.Artifact, cancellationToken))
            ?? throw new ContractNoLongerFoundException(api.DisplayName());
        var current = located.Content;
        var planned = TrafficCorrector.Plan(
            departed.Departures.Select(Departure).Concat(departed.Added.Select(Addition)));
        var edited = planned.Edits().Count == 0 ? new EditedContract(current, []) : editor.Edit(current, planned.Edits());
        return new ContractCorrectionViewModel(
            api.DisplayName(),
            api,
            departed.Source,
            departed.Artifact,
            located.Branch,
            current,
            edited.Revised,
            [.. planned.Refusing(edited.Refused).Values.Select(View).Concat(departed.AwaitingPattern.Select(Awaiting))]);
    }

    /// <summary>An operation the update leaves out until a person confirms or corrects its path pattern (E2.12).</summary>
    private static FindingCorrectionViewModel Awaiting(ContractDepartures.Addition addition)
    {
        var operation = addition.Method + " " + addition.Pattern;
        return new FindingCorrectionViewModel(
            TrafficCorrector.OperationNotDocumented, Citation, [operation], operation, 0, 1, CorrectionOutcome.PatternNotConfirmed.Identifier(), string.Empty);
    }

    private static ContractDeparture Departure(ContractDepartures.Departure departure) =>
        new(
            new DepartedField(
                new(departure.Operation),
                new FieldPlace(departure.Part, new FieldTrail(departure.Location, [.. Names(departure.Field)]))),
            new DepartureCause(departure.Rule, departure.Values));

    private static string[] Names(string field) => field.Length == 0 ? [] : field.Split('.');

    private static ContractDeparture Addition(ContractDepartures.Addition addition) =>
        new(
            new DepartedField(
                new(addition.Method + " " + addition.Pattern),
                new FieldPlace(addition.Response, new FieldTrail(Path, addition.Parameters))),
            new DepartureCause(TrafficCorrector.OperationNotDocumented, []));

    private static FindingCorrectionViewModel View(TrafficCorrection correction)
    {
        var departure = correction.Departure;
        return new FindingCorrectionViewModel(
            departure.Cause.Rule,
            Citation,
            [Place(departure), .. departure.Cause.Values],
            departure.Field.Operation.Value,
            0,
            1,
            correction.Verdict.Outcome.Identifier(),
            correction.Verdict.Edit is { } edit ? Change(edit) : string.Empty);
    }

    /// <summary>« 201 · status », « request · customer.email », « 201 · header x-request-id », « 202 ».</summary>
    private static string Place(ContractDeparture departure)
    {
        var place = departure.Field.Place;
        var trail = place.Trail;
        if (departure.Cause.Rule == TrafficCorrector.OperationNotDocumented)
        {
            return departure.Field.Operation.Value;
        }
        if (trail.Location == Status)
        {
            return place.Part;
        }
        var field = trail.Location == Body ? trail.Text() : trail.Location + " " + trail.Text();
        return place.Part + Separator + field;
    }

    private static string Change(IContractEdit edit) =>
        edit switch
        {
            EnumExtension extension => string.Join(", ", extension.Values),
            RequiredRelease release => release.Field.Place.Trail.Text(),
            StatusDeclaration declaration => declaration.Response.Status,
            OperationAddition addition => addition.Operation.Value,
            // Stryker disable once String : the arm of an edit an update to the traffic never makes
            _ => string.Empty,
        };
}
