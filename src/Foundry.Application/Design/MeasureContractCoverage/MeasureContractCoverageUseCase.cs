using Foundry.Application.Shared;
using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.ContractCoverageViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="MeasureContractCoverageQuery"/> (E2.18, E2.10; §11 Isolation): the coverage of each contract the team
/// space owns or shares, measured by <see cref="ContractCoverage"/> and shaped as <see cref="ContractCoverageViewModel"/>.
/// A contract whose measure fails is listed with the omission <c>unmeasured</c> and nothing else. Reads only.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class MeasureContractCoverageUseCase(IContractCoverageSources sources, IUserAuthorization user)
{
    public async ValueTask<ContractCoverageViewModel> HandleAsync(MeasureContractCoverageQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var observed = await TrafficReads.Of(sources).ObservedAsync(query.TeamSpaceId, cancellationToken);
        var window = await sources.WindowAsync(query.TeamSpaceId, cancellationToken);
        var patterns = new DeferredPatterns();
        var measured = ContractCoverage.Measure(query, observed, window, sources.QueryKeysOf, patterns.Pending);
        if (patterns.Needed)
        {
            await patterns.LoadAsync(PathReads.Of(sources).DecidedAsync(query.TeamSpaceId, cancellationToken));
            measured = ContractCoverage.Measure(query, observed, window, sources.QueryKeysOf, patterns.Loaded);
        }
        ValueList<ApiCoverage> apis = [.. measured.Apis.Select(View)];
        return new ContractCoverageViewModel(
            measured.Window.Days, measured.Window.Hours, apis, measured.ApisLeftOut, measured.Unreached);
    }

    private static ApiCoverage View(ContractCoverage.MeasuredApi measured)
    {
        var api = measured.Contract.Contract.Api;
        var source = measured.Contract.Source;
        var unmeasured = new ApiCoverage(api.Name.Value, api.Version.Value, source, 0, [], [], [], [new OmittedView(Unmeasured, 1)]);
        if (measured.Report is not { } report)
        {
            return unmeasured;
        }
        try
        {
            return View(api, source, report);
        }
        // Stryker disable once Equality : the pass-through of an exhausted memory, which no test provokes
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            return unmeasured;
        }
    }

    private static ApiCoverage View(ApiIdentity api, string source, TrafficCoverageReport report) =>
        new(
            api.Name.Value,
            api.Version.Value,
            source,
            report.Calls,
            [.. report.Findings.Operations.Unobserved.Select(operation => new UnobservedView(operation.Value, NotReported))],
            [.. report.Findings.Operations.Undocumented.Select(View)],
            [.. report.Findings.Parameters.Select(parameter => new UndocumentedParameterView(
                parameter.Key.Operation.Value, parameter.Key.Name, parameter.Presence.Present, parameter.Presence.Of))],
            [.. report.Omissions.Made().Select(omission => new OmittedView(omission.Key.Code(), omission.Value))]);

    private static UndocumentedOperationView View(UndocumentedOperation undocumented)
    {
        var operation = undocumented.Operation.Operation;
        return new UndocumentedOperationView(
            operation.Method,
            operation.Pattern.Text(),
            undocumented.Operation.Status.ToString().ToLowerInvariant(),
            [.. operation.Pattern.NamedSegments().Select(segment => segment.Name.Value)],
            undocumented.Calls,
            undocumented.Statuses.MostFrequent().ToString(CultureInfo.InvariantCulture),
            ProposeAddition);
    }
}
