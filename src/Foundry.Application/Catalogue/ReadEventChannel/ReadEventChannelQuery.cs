using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the channel of this operation of an Events API, named as the page of the API names it (<c>SUBSCRIBE orders/created</c>).</summary>
public sealed record ReadEventChannelQuery(ApiName Api, string Operation);
