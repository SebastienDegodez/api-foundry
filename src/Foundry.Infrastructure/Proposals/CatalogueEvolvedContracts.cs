using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IEvolvedContracts"/> answered by the published queries of the catalogue (<see cref="IWrittenContracts"/>) and of the
/// contract governance (<see cref="IContractIdentities"/>), their refusals told as its own.
/// The line ends of a file written on Windows are read as those of the others, so that a passage of several lines is found.
/// </summary>
internal sealed class CatalogueEvolvedContracts(IWrittenContracts contracts, IContractIdentities identities) : IEvolvedContracts
{
    public async Task<EvolvedContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        try
        {
            var contract = await contracts.InForceAsync(api, teams, cancellationToken);
            return new(contract.Api, WordsOf(contract.Content.Replace("\r\n", "\n", StringComparison.Ordinal)) ?? throw new ContractToEvolveUnreadableException(api));
        }
        catch (NoContractInForceException)
        {
            throw new NoContractToEvolveException(api);
        }
        catch (ContractInForceUnreadableException)
        {
            throw new ContractToEvolveUnreadableException(api);
        }
    }

    public bool IsOf(ApiName api, string contract) => identities.Identify(contract.TrimStart(YamlComments.ByteOrder))?.Name == api.Value;

    private static ContractWords? WordsOf(string text)
    {
        if (YamlComments.In(text) is not { } comments)
        {
            return null;
        }

        var searched = text.ToCharArray();
        foreach (var (start, end) in comments)
        {
            searched.AsSpan(start, end - start).Clear();
        }

        return new(text, new string(searched));
    }
}
