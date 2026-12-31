namespace Foundry.Application.Design.Published;

/// <summary>A gRPC service as Microcks holds it: the name of each method it serves (<c>CreateRefund</c>), in its order, and its contract.</summary>
public sealed record PublishedGrpcService(IReadOnlyList<string> Methods)
{
    /// <summary>The <c>.proto</c> file of the service, as imported; none when Microcks holds none.</summary>
    public string? Proto { get; init; }

    /// <summary>What <c>protoc</c> made of this file and of those it imports, a <c>FileDescriptorSet</c> in base 64, without their comments; none when Microcks holds none.</summary>
    public string? Descriptor { get; init; }

    /// <summary>The <c>.proto</c> files Microcks imported with it.</summary>
    public IReadOnlyList<string> Imported { get; init; } = [];
}
