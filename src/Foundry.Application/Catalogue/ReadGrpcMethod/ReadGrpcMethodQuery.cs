using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: a method of a gRPC service, by its name (<c>CreateRefund</c>).</summary>
public sealed record ReadGrpcMethodQuery(ApiName Api, string Method);
