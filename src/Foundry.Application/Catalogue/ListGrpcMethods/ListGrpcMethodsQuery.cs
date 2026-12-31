using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the methods of a gRPC service with their description and the direction of their streams.</summary>
public sealed record ListGrpcMethodsQuery(ApiName Api);
