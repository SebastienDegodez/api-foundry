using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Foundry.Api.Design;
using Foundry.Api.Proposals;
using Foundry.Api.Shared;
using Foundry.Api.Workflows;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractScores;
using Foundry.Application.Proposal;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contract of the HTTP API names each field of the JSON the host reads and answers, and no other (#1057): the names are held against the type
/// the host turns into JSON; what each field may hold is not. A content the contract leaves open tells an agent nothing.
/// </summary>
public sealed class FoundryContractFieldsTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const int LeastServed = 220;
    private static readonly FoundryContract Contract = FoundryContract.Read();

    /// <summary>What the routes whose signature hides it answer.</summary>
    private static readonly Dictionary<string, Type> Hidden = new()
    {
        ["GET /api/portal/apis/{name}/contribution"] = typeof(ContributionViewModel),
        ["GET /api/portal/apis/{name}/score"] = typeof(ContractScoreViewModel),
        ["GET /api/portal/apis/{name}/scoring"] = typeof(ScoringViewModel),
        ["POST /api/portal/apis/{name}/operations/{operation}/examples/{example}/try"] = typeof(MockAnswerViewModel),
        ["POST /api/proposals/scenarios/check"] = typeof(ScenarioFileView),
        ["POST /api/workflows/arazzo-examples"] = typeof(ArazzoExamplesView),
        ["POST /api/workflows/scenarios"] = typeof(ScenarioWorkflowsPreview),
        ["POST /api/workflows/traffic"] = typeof(TrafficWorkflowsPreview),
    };

    /// <summary>The JSON the host writes or reads as a file, whose format is not that of a type.</summary>
    private static readonly HashSet<string> Files =
    [
        "answered GET /api/admin/partner-companies/{company}/export", "read POST /api/admin/partner-companies/import",
        "answered GET /api/audits/sarif", "answered GET /api/portal/apis/{name}/contract", "answered GET /api/portal/apis/{name}/agent-card.json",
    ];

    [Fact]
    public void No_content_is_left_open()
    {
        var left = Contents().SelectMany(one => Contract.UntoldIn(one.Content.Schema, one.Place));

        AssertNone(left);
    }

    [Fact]
    public void Each_field_the_host_reads_or_answers_is_named_and_no_other()
    {
        var differing = Contents().Where(one => !Files.Contains(one.Place)).SelectMany(Differences);

        AssertNone(differing);
    }

    // The host published has no reflection: it does not start when a route reads or answers a type its JSON was not generated for.
    [Fact]
    public void Each_type_the_host_reads_or_answers_has_its_JSON_generated()
    {
        var missing = Contents().Where(one => !Files.Contains(one.Place) && FoundryJsonContext.Default.GetTypeInfo(TypeOf(one)) is null).Select(one => $"{one.Place}: {TypeOf(one)}");

        AssertNone(missing);
    }

    [Fact]
    public void The_answers_told_by_hand_are_those_of_routes_that_hide_them()
    {
        var hiding = Contents().Where(one => Answered(one.Route.Metadata.GetRequiredMetadata<MethodInfo>().ReturnType, one.Content.Status).IsAssignableTo(typeof(IResult))).Select(one => one.Operation);

        AssertNone(Hidden.Keys.Except(hiding));
    }

    /// <summary>Fails with every field left, each on its line.</summary>
    private static void AssertNone(IEnumerable<string> left) => Assert.Equal(string.Empty, string.Join('\n', left));

    /// <summary>The fields served that the contract leaves out, then those it makes up.</summary>
    private IEnumerable<string> Differences(ServedContent one)
    {
        var told = Contract.FieldsIn(one.Content.Schema, one.Place).ToHashSet();
        var served = FieldsOf(TypeOf(one), one.Place).Concat(PageOf(one)).ToHashSet();
        var neverFilled = Contract.NeverFilledIn(one.Content.Schema, one.Place).ToHashSet();
        return served.Except(told).Where(field => !neverFilled.Any(empty => IsUnder(empty, field))).Select(field => $"left out: {field}")
            .Concat(told.Except(served).Select(field => $"made up: {field}"));
    }

    /// <summary>What an answer by pages adds to its type.</summary>
    private IEnumerable<string> PageOf(ServedContent one) =>
        one.Content.Use == "answered" && one.Route.Metadata.GetRequiredMetadata<MethodInfo>().ReturnType.GenericTypeArguments is [{ IsGenericType: true } result] && result.GetGenericTypeDefinition() == typeof(PagedAnswer<>)
            ? FieldsOf(typeof(PageView), $"{one.Place}.page").Prepend($"{one.Place}.page")
            : [];

    private static bool IsUnder(string place, string field) =>
        field.StartsWith($"{place}.", StringComparison.Ordinal) || field.StartsWith($"{place}[]", StringComparison.Ordinal);

    /// <summary>The fields the host writes for a type, by the same places as those of the contract.</summary>
    private IEnumerable<string> FieldsOf(Type type, string place)
    {
        var told = Options.GetTypeInfo(Nullable.GetUnderlyingType(type) ?? type);
        return told.Kind switch
        {
            JsonTypeInfoKind.Object => told.Properties.Where(property => property.Get is not null)
                .SelectMany(property => FieldsOf(property.PropertyType, $"{place}.{property.Name}").Prepend($"{place}.{property.Name}")),
            JsonTypeInfoKind.Enumerable => FieldsOf(told.ElementType!, $"{place}[]").Prepend($"{place}[]"),
            _ => [],
        };
    }

    private JsonSerializerOptions Options => host.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

    private static Type TypeOf(ServedContent one) => one.Content.Use == "read"
        ? one.Route.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType ?? throw new InvalidOperationException($"no type read by {one.Place}")
        : Hidden.GetValueOrDefault(one.Operation) ?? Answered(one.Route.Metadata.GetRequiredMetadata<MethodInfo>().ReturnType, one.Content.Status);

    /// <summary>The type answered with this status, out of the task and of the result that carry it.</summary>
    private static Type Answered(Type type, string status) => type switch
    {
        { IsGenericType: false } => type,
        _ when type.GetGenericTypeDefinition() == typeof(Results<,>) => Answered(type.GetGenericArguments().Single(one => one.GetGenericTypeDefinition() == ResultOf(status)), status),
        _ when type.GetGenericTypeDefinition() == typeof(Task<>) || type.GetGenericTypeDefinition() == typeof(ValueTask<>) || type.IsAssignableTo(typeof(IResult)) => Answered(type.GetGenericArguments()[0], status),
        _ => type,
    };

    /// <summary>The result a route with two answers gives each of its statuses.</summary>
    private static Type ResultOf(string status) => status == "201" ? typeof(Created<>) : typeof(Ok<>);

    private IReadOnlyList<ServedContent> Contents()
    {
        ServedContent[] contents =
        [
            .. from route in host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
               from method in route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? []
               let path = "/" + route.RoutePattern.RawText!.Trim('/')
               from content in Contract.JsonOf(method, path)
               select new ServedContent($"{method} {path}", route, content),
        ];
        Assert.InRange(contents.Length, LeastServed, int.MaxValue);
        return contents;
    }

    private sealed record ServedContent(string Operation, RouteEndpoint Route, ContractContent Content)
    {
        internal string Place => $"{Content.Use} {Operation}";
    }
}
