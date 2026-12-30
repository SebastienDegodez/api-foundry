using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: an operation of a GraphQL API, named as the page of the API names it (<c>QUERY film</c>).</summary>
public sealed record ReadGraphQlOperationQuery(ApiName Api, string Operation);
