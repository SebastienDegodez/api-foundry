using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="PlanSdkRegenerationQuery"/> (EP-007 AC-01, AC-03): the repository the command runs in must be the SDK of the
/// API (<c>SdkCheckout.Require</c>); the instance says which contract it imported; a repository already generated from it by its
/// Kiota (<c>SdkCheckout.IsOn</c>) has nothing to regenerate, and neither Kiota nor the text is asked for; otherwise the Kiota
/// installed must be the one the repository pins, the one its own check generates with, before the text is read.
/// </summary>
public sealed class PlanSdkRegenerationUseCase(ISdkCheckoutGateway checkouts, IImportedSdkContractsGateway contracts, IInstalledClientGeneratorGateway installed)
{
    public async Task<SdkRegenerationPlanViewModel> HandleAsync(PlanSdkRegenerationQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var checkout = await checkouts.ReadAsync(cancellationToken);
        checkout.Require(query.Api);
        var target = new SdkTarget(checkout.Api, checkout.Toolchain.Language);
        var source = await contracts.DescribedAsync(target, query.Reference, cancellationToken);
        var plan = new SdkRegenerationPlanViewModel(source, checkout.Toolchain.Generator.Value);
        if (checkout.IsOn(new ApiVersion(source.Version)))
        {
            return plan;
        }

        new PinnedGenerator(checkout.Toolchain.Generator).Require(await installed.VersionAsync(cancellationToken));
        return plan with { Contract = await contracts.ContractAsync(target, source, cancellationToken) };
    }
}
