using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="PlanSdkRegenerationQuery"/> (EP-007 AC-01, AC-03): the repository the command runs in must be the SDK of the
/// API (<c>SdkCheckout.Require</c>); the instance says which contract it imported; a repository already generated from it by its
/// Kiota (<c>SdkCheckout.IsOn</c>) has nothing to regenerate, and neither Kiota nor the text is asked for; otherwise the Kiota
/// installed must be the one the repository pins, the one its own check generates with, before the text is read. The version it
/// releases is deduced from the one of the main branch and from the changes between its contract and that text, whatever versions
/// were skipped, so that asked again for a pull request still open it never raises twice.
/// </summary>
public sealed class PlanSdkRegenerationUseCase(
    ISdkCheckoutGateway checkouts,
    IImportedSdkContractsGateway contracts,
    IInstalledClientGeneratorGateway installed,
    ISdkReleasesGateway releases)
{
    public async Task<SdkRegenerationPlanViewModel> HandleAsync(PlanSdkRegenerationQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var checkout = await checkouts.ReadAsync(cancellationToken);
        checkout.Require(query.Api);
        var target = new SdkTarget(checkout.Api, checkout.Toolchain.Language);
        var source = await contracts.DescribedAsync(target, query.Reference, cancellationToken);
        var plan = new SdkRegenerationPlanViewModel(source, checkout.Toolchain);
        if (checkout.IsOn(new ApiVersion(source.Version)))
        {
            return plan;
        }

        new PinnedGenerator(checkout.Toolchain.Generator).Require(await installed.VersionAsync(cancellationToken));
        var contract = await contracts.ContractAsync(target, source, cancellationToken);
        var project = SdkProject.Of(target);
        var versions = await releases.VersionsAsync(project, source.Commit, cancellationToken);
        return plan with { Contract = contract, Release = new SdkRelease(versions, await releases.ChangesToAsync(project, contract, source.Guides, cancellationToken)) };
    }
}
