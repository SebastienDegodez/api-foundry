namespace Foundry.Domain.Contract;

/// <summary>
/// A link deduced from traffic, added under the <c>links</c> of a response of the contract (E3.7, E1.15): the response
/// it joins and the link.
/// </summary>
public sealed record LinkAddition(LinkSite Site, AddedLink Link) : IContractEdit;
