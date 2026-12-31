using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.GraphQlOperations;

/// <summary>A GraphQL schema read as the catalogue reads it at its pass, for the tests of one rule at a time.</summary>
internal static class Sdl
{
    private static readonly MockAddress Mock = MockAddress.OfGraphQl(new Uri("https://mocks.acme.test"), ApiIdentity.Of("films-graph", "1.0.0"));

    internal static CatalogueGraphQl Kept(string schema) => PublishedGraphQl.Of(new GraphQlSchemaDescriptions().Schema(schema));

    internal static GraphQlSchema Of(string schema) => Kept(schema).ToSchema();

    /// <summary>The detail of the query <c>film</c>.</summary>
    internal static GraphQlOperationDetailViewModel Detail(string schema) => Page(schema).Detail!;

    internal static GraphQlOperationViewModel Page(string schema, string key = "QUERY film") => GraphQlOperationViewModel.Of(ApiIdentity.Of("films-graph", "1.0.0"), key, Kept(schema), Mock);

    /// <summary>The names of the lines, those left out told after them.</summary>
    internal static string Lines(GraphQlFieldsViewModel fields) => string.Join(' ', fields.Shown.Select(field => field.Name)) + (fields.LeftOut == 0 ? string.Empty : $" +{fields.LeftOut}");

    /// <summary>This many texts, each written from its rank.</summary>
    internal static string Many(int count, Func<int, string> written) => string.Join('\n', Enumerable.Range(0, count).Select(written));
}
