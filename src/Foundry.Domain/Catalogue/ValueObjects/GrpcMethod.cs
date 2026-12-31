namespace Foundry.Domain.Catalogue;

/// <summary>A method of a gRPC service: its name, what the file says of it, and what goes each way.</summary>
public sealed record GrpcMethod(GrpcNaming Naming, GrpcExchange Exchange)
{
    public string Name() => Naming.Name;
}
