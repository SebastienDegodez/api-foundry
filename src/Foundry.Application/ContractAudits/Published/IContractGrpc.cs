namespace Foundry.Application.ContractAudits.Published;

/// <summary>Published query interface of Contract governance: what the contract of a gRPC service describes. Implemented by ContractGrpcDescriptions.</summary>
public interface IContractGrpc
{
    /// <summary>None when the contract cannot be read, is not written in proto3, does not describe this service or is beyond the bounds of its description.</summary>
    ContractGrpc? Service(GrpcContractSource source);
}

/// <summary>
/// The contract of a gRPC service: the full name of the service (<c>acme.payments.v1.RefundService</c>), what <c>protoc</c> made of its files, a
/// <c>FileDescriptorSet</c> in base 64, and the texts of these files, which alone keep the comments.
/// </summary>
public sealed record GrpcContractSource(string Service, string Descriptor, IReadOnlyList<string> Texts);
