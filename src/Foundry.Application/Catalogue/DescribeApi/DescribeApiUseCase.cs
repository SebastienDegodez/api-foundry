using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DescribeApiQuery"/> (P5.4): each operation of the version in force a call takes, in the group the contract puts it in,
/// described from its page as <see cref="DescribeOperationUseCase"/> does (NFR-P05). Nothing is sent to the mock. Refused as a
/// call of one of them, with <see cref="ApiWithoutOwnerException"/> or <see cref="ProtocolNotCallableException"/>; with
/// <see cref="NoCallableOperationException"/> when there is nothing to describe, and with <see cref="VersionChangedMeanwhileException"/> rather than
/// two states of the contract in one answer.
/// </summary>
public sealed class DescribeApiUseCase(IOperationSignaturesGateway signatures, IOperationDescriptionsGateway descriptions)
{
    public async Task<DescribedApiViewModel> HandleAsync(DescribeApiQuery query, CancellationToken cancellationToken)
    {
        var served = await signatures.ServedAsync(query.Api, cancellationToken);
        served.Api.RequireCallable(query.Api);
        List<IGrouping<string?, GroupedSignature>> groups = [.. served.Operations.Where(operation => operation.Signature.IsCallable()).GroupBy(operation => operation.Group)];
        if (groups.Count == 0)
        {
            throw new NoCallableOperationException(query.Api);
        }

        var sheets = AgentSheetNames.Of(query.Api, [.. groups.Select(group => group.Key)]);
        List<DescribedGroupViewModel> described = [];
        foreach (var (group, sheet) in groups.Zip(sheets.Names))
        {
            described.Add(new DescribedGroupViewModel(sheet, group.Key, await DescribedAsync(query.Api, served.Version, group, cancellationToken)));
        }

        return new DescribedApiViewModel(served.Version, described);
    }

    private async Task<List<NamedOperationViewModel>> DescribedAsync(ApiName api, ApiVersion version, IEnumerable<GroupedSignature> group, CancellationToken cancellationToken)
    {
        List<NamedOperationViewModel> operations = [];
        foreach (var name in group.Select(operation => operation.Signature.Name.Identifier!))
        {
            var served = await descriptions.ServedAsync(api, name, cancellationToken);
            operations.Add(served.Version == version && served.Signature.IsCallable() ? new NamedOperationViewModel(name, DescribedOperationViewModel.Of(served)) : throw new VersionChangedMeanwhileException(api));
        }

        return operations;
    }
}
