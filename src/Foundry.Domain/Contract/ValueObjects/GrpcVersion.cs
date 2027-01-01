namespace Foundry.Domain.Contract;

/// <summary>One version of a gRPC service: what it holds, by place, and the names it gives its types.</summary>
internal sealed record GrpcVersion(GrpcElements Elements, GrpcVocabulary Vocabulary)
{
    internal static GrpcVersion Of(ShapeFacts facts)
    {
        var elements = new GrpcElements(facts);
        return new GrpcVersion(elements, new GrpcVocabulary(elements));
    }
}
