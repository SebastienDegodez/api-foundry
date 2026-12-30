using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the channel of each operation of an Events API, in the order of its page.</summary>
public sealed record ListEventChannelsQuery(ApiName Api);
