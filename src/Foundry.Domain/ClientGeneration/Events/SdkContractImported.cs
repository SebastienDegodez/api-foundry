using Foundry.SharedKernel.Events;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Domain event (EP-007): Foundry saw in force a version of the contract of an API whose SDK has a repository, and found it in
/// git. Journaled before it is published: the journal says what the CI of that repository may read, and which repository it is.
/// </summary>
public sealed record SdkContractImported(KnownSdk Sdk, ContractRevision Revision) : IDomainEvent
{
    public SdkTarget Target => Sdk.Target;
}
