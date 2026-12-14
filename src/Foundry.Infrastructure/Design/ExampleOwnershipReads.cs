using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;

namespace Foundry.Infrastructure.Design;

/// <summary>Forwarding adapter of <see cref="IExampleOwnershipReads"/>: answers each read with the collaborator it holds.</summary>
internal sealed class ExampleOwnershipReads(
    IOwnedApis owned,
    IRepositoryOwners owners,
    ITeamRepositoryReads teamReads,
    IRepositoryContractsGateway repositories,
    IMicrocksContractsGateway microcks) : IExampleOwnershipReads
{
    public IOwnedApis Owned() => owned;

    public IRepositoryOwners Owners() => owners;

    public ITeamRepositoryReads TeamReads() => teamReads;

    public IRepositoryContractsGateway Repositories() => repositories;

    public IMicrocksContractsGateway Microcks() => microcks;
}
