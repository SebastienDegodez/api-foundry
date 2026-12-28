using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientContractsGateway"/>: asks the Foundry instance, with the person's identity, for the
/// contract its catalogue serves to them, in force or at the version a lock fixes
/// (<c>GET /api/portal/apis/{name}/client-contract[?version=]</c>, EP-004-S02 Q6, EP-004-S04 Q1), and reads its operations
/// with the published reader of Contract governance: each one with its <c>operationId</c>, if any, its path and its method
/// (EP-004-S04 Q3), after the languages it offers (<c>GET /api/portal/client-generator</c>, FR-410). To a person of a partner company, whom the portal refuses, it is the contract open to their company
/// (<c>GET /api/partner/apis/{name}/client-contract</c>, EP-006-S10). None when the instance no longer serves that version; any other refusal passes as it is (<see cref="FoundryRefusedException"/>), in the person's language.
/// </summary>
internal sealed class PortalClientContracts(FoundryInstance foundry, IContractOperations reader) : IClientContractsGateway
{
    private const int Forbidden = 403;
    private const int NotFound = 404;
    private const string RouteClosedToToken = "PersonalTokenNotAccepted";
    private const string VersionNotServed = "ContractVersionNotServed";

    public async Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            var served = await AskedAsync(
                () => foundry.ClientContractAsync(api.Value, version?.Value, cancellationToken),
                () => foundry.PartnerClientContractAsync(api.Value, version?.Value, cancellationToken));
            var content = served.Path("content").AsText();
            return new ServedClientContract(
                new ApiIdentity(new ApiName(served.Path("name").AsText()), new ApiVersion(served.Path("version").AsText())),
                content,
                OperationsOf(reader, content));
        }
        catch (FoundryRefusedException refused) when (refused.Reason == VersionNotServed && version is not null)
        {
            return null;
        }
    }

    /// <summary>
    /// The languages of the generator the « SDK » tab shows; one this command line does not know, as a newer instance may offer, is
    /// left out, and an instance that names none it knows refuses none. Nor does an instance older than the choice of the languages: it
    /// tells no maturity of them (those it lists are the ones it could show), keeps that route from a personal token, or has no such route.
    /// </summary>
    public async Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken)
    {
        try
        {
            return OfferedBy(await AskedAsync(() => foundry.ClientGeneratorAsync(cancellationToken), () => foundry.PartnerClientGeneratorAsync(cancellationToken)));
        }
        catch (FoundryRefusedException refused) when (refused is { Status: NotFound } or { Reason: RouteClosedToToken })
        {
            return OfferedLanguages.All;
        }
    }

    private static OfferedLanguages OfferedBy(JsonTree generator)
    {
        string[] known = [.. generator.Path("languages").Elements().Where(offered => !offered.Path("maturity").IsMissing).Select(offered => offered.Path("language").AsText())
            .Where(name => ClientLanguage.Delivered.Any(language => language.Value == name))];
        return known.Length == 0 ? OfferedLanguages.All : OfferedLanguages.Of(known);
    }

    /// <summary>
    /// What the portal of the platform answers, or, when it refuses the person, without a reason, as it does a person of another company, what
    /// the portal of the partners does: the instance alone knows by their token who they are. A refusal with its reason is for a person it knows.
    /// </summary>
    private static async Task<JsonTree> AskedAsync(Func<Task<JsonTree>> platform, Func<Task<JsonTree>> partners)
    {
        try
        {
            return await platform();
        }
        catch (FoundryRefusedException refused) when (refused is { Status: Forbidden, Reason: "" })
        {
            return await partners();
        }
    }

    /// <summary>
    /// The operations of a contract text, each with its <c>operationId</c>, if any, and its path and method, read from its key
    /// (<c>POST /payments/{paymentId}/refunds</c>); none when the text is not an OpenAPI 3.x contract.
    /// </summary>
    internal static ClientOperations OperationsOf(IContractOperations reader, string content) =>
        new((reader.Operations(content)?.Operations ?? [])
            .Select(operation => new ClientOperation(operation.Id is { } id ? new ClientOperationId(id) : null, OperationAddress.Of(operation.Key))));
}
