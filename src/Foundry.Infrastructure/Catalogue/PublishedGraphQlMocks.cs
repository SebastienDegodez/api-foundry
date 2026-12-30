using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The examples Test design publishes of a GraphQL API, translated into the catalogue's own records, within what a page can show: fifty examples
/// for an operation, half a million characters for the API, as for the messages of an Events API. What is beyond is left out whole, and counted.
/// </summary>
internal sealed class PublishedGraphQlMocks
{
    private const int MostOfAnOperation = 50;
    private const long MostCharacters = 500_000;

    private long taken;

    internal static IReadOnlyList<CatalogueGraphQlMock> Of(IReadOnlyList<GraphQlOperationMock> mocks)
    {
        var kept = new PublishedGraphQlMocks();
        return [.. mocks.Select(kept.Operation)];
    }

    private CatalogueGraphQlMock Operation(GraphQlOperationMock mock)
    {
        List<CatalogueGraphQlExample> examples = [.. mock.Examples.Take(MostOfAnOperation).Where(Fits).Select(Example)];
        return new CatalogueGraphQlMock(mock.Operation, Dispatch(mock.Choice), examples) { LeftOut = mock.Examples.Count - examples.Count };
    }

    /// <summary>Whether the example still fits, counted when it does: one too large leaves room for a smaller one.</summary>
    private bool Fits(GraphQlMockExample example)
    {
        var weight = (long)example.Name.Length + example.Query.Length + example.Response.Length
            + (example.Variables?.Length ?? 0) + (example.OperationName?.Length ?? 0) + (example.Given?.Length ?? 0);
        if (taken + weight > MostCharacters)
        {
            return false;
        }

        taken += weight;
        return true;
    }

    private static CatalogueGraphQlExample Example(GraphQlMockExample example) => new(example.Name, example.Query, example.Response, Answered(example.Answer))
    {
        Variables = example.Variables,
        OperationName = example.OperationName,
        Given = example.Given,
    };

    private static string Dispatch(GraphQlMockChoice choice) => choice switch
    {
        GraphQlMockChoice.Arguments => "arguments",
        GraphQlMockChoice.First => "first",
        GraphQlMockChoice.Rule => "rule",
        _ => throw new ArgumentOutOfRangeException(nameof(choice)),
    };

    private static string Answered(GraphQlMockAnswer answer) => answer switch
    {
        GraphQlMockAnswer.Itself => "itself",
        GraphQlMockAnswer.Another => "another",
        GraphQlMockAnswer.Nothing => "nothing",
        GraphQlMockAnswer.Untold => "untold",
        _ => throw new ArgumentOutOfRangeException(nameof(answer)),
    };
}
