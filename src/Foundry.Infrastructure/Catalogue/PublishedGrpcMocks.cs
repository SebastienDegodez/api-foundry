using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The examples Test design publishes of a gRPC service, bounded there before each is read, translated into the catalogue's own records.</summary>
internal static class PublishedGrpcMocks
{
    internal static IReadOnlyList<CatalogueGrpcMock> Of(IReadOnlyList<GrpcMethodMock> mocks) => [.. mocks.Select(Method)];

    private static CatalogueGrpcMock Method(GrpcMethodMock mock) => new(mock.Method, Dispatch(mock.Choice), [.. mock.Examples.Select(Example)])
    {
        Compared = mock.Compared.Count > 0 ? mock.Compared : null,
        LeftOut = mock.LeftOut,
    };

    private static CatalogueGrpcExample Example(GrpcMockExample example) =>
        new(example.Name, example.Request, example.Response, Answered(example.Answer)) { Error = example.Error, Given = example.Given };

    private static string Dispatch(GrpcMockChoice choice) => choice switch
    {
        GrpcMockChoice.Fields => "fields",
        GrpcMockChoice.Same => "same",
        GrpcMockChoice.Untold => "untold",
        _ => throw new ArgumentOutOfRangeException(nameof(choice)),
    };

    private static string Answered(GrpcMockAnswer answer) => answer switch
    {
        GrpcMockAnswer.Itself => "itself",
        GrpcMockAnswer.Another => "another",
        GrpcMockAnswer.Failed => "failed",
        GrpcMockAnswer.Unsent => "unsent",
        GrpcMockAnswer.Untold => "untold",
        _ => throw new ArgumentOutOfRangeException(nameof(answer)),
    };
}
