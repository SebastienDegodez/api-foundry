using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the queries and the modifications of a GraphQL API with their description, and the subscriptions its schema declares.</summary>
public sealed record ListGraphQlOperationsQuery(ApiName Api);
