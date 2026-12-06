using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: does the value a person is typing at a path of an item's example conform to the schema of the contract (E5.5)?
/// Asked at each keystroke of the example editor; changes nothing. Port of ValidateEditedValue.java.
/// </summary>
public sealed record ValidateEditedValueQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId, ReviewItemKey Key, ValueEdit Edit);
