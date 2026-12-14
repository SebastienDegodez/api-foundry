using Foundry.Application.Design;
using Foundry.Application.Shared.Design;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>The two reads of Azure DevOps: a contract file on a branch (E1.1) and the files of a branch (E5.6).</summary>
internal sealed record AzureDevOpsReads(IRepositoryContractsGateway Contracts, IRepositoryContractFilesGateway Files);
