using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Api.Proposals;
using Foundry.Api.Traffic;
using Foundry.Application.Shared.Traffic;

namespace Foundry.Api.Shared;

/// <summary>
/// The JSON of the HTTP API, generated at build time (Native AOT, no reflection): the field names of the Java API
/// (camel case, as Jackson writes the records), nulls written, and the text as it is (Jackson escapes neither accents
/// nor quotes).
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Refusal))]
[JsonSerializable(typeof(UiMessages))]
[JsonSerializable(typeof(TrafficView))]
[JsonSerializable(typeof(IReadOnlyList<ObservedExchange>))]
[JsonSerializable(typeof(ProposalView))]
[JsonSerializable(typeof(ScenarioProposalView))]
[JsonSerializable(typeof(CancellationView))]
[JsonSerializable(typeof(DeliveryPreviewView))]
[JsonSerializable(typeof(DeliveryVerdictView))]
[JsonSerializable(typeof(PullRequestDescriptionView))]
[JsonSerializable(typeof(OpenedPullRequestView))]
[JsonSerializable(typeof(AutomaticMergeView))]
[JsonSerializable(typeof(CoverageView))]
[JsonSerializable(typeof(DecisionHistoryView))]
[JsonSerializable(typeof(OpenProposalsSummary))]
[JsonSerializable(typeof(ItemDecision))]
[JsonSerializable(typeof(ItemCorrection))]
[JsonSerializable(typeof(PullRequestTextInput))]
[JsonSerializable(typeof(PullRequestTarget))]
internal sealed partial class FoundryJsonContext : JsonSerializerContext;

internal static class FoundryJson
{
    public static IServiceCollection AddFoundryJson(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            options.SerializerOptions.TypeInfoResolverChain.Insert(0, FoundryJsonContext.Default);
        });
}
