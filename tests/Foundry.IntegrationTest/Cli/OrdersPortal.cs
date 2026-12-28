using System.Text.Json;
using Foundry.Api.Catalogue;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// A portal that serves acme-orders, in the documents the entry points of Foundry write: its contract
/// (<c>/client-contract</c>) and its « Changements » page (<c>/changes</c>), whose changes are those <c>diff.classifier v1</c>
/// gives between the two contracts of <c>tests/Resources/reference/client-migration</c>.
/// </summary>
internal static class OrdersPortal
{
    /// <summary>The contract of acme-orders at this version.</summary>
    public static string Contract(string version) => File.ReadAllText(Path.Combine(CheckoutRepository.Reference, "acme-orders-" + version + ".yaml"));

    /// <summary>Serves this contract, whose version is read in it, and this page of changes.</summary>
    public static LocalAnswers Serving(string contract, string changes = "{}") => new(target => target.Split('?')[0] switch
    {
        "/api/portal/apis/acme-orders/changes" => (200, changes),
        "/api/portal/apis/acme-orders/client-contract" => (200, JsonSerializer.Serialize(
            ClientContractView.Of(new ClientContractViewModel(ApiIdentity.Of("acme-orders", contract.Contains("version: \"3.0.0\"", StringComparison.Ordinal) ? "3.0.0" : "2.4.1"), contract)),
            FoundryJsonContext.Default.ClientContractView)),
        _ => (404, """{"reason":"NotFound","detail":"not found"}"""),
    });

    /// <summary>The guide of a change whose calls Foundry writes so (<c>KiotaCalls</c>), as its owner team published it; no call after for an operation removed.</summary>
    public static ChangeGuideViewModel Guide(string before, string? after) =>
        new(true, "Adaptez l'appel.", new MigrationCallsViewModel("commande de la visite", before, after), "orders-team", DateTimeOffset.UnixEpoch, false);

    /// <summary>
    /// The page once a pull request proposed this contract in place of the version 2.4.1, merged by default; each breaking change
    /// with the guide <paramref name="guides"/> gives of its place (<c>body/customerId</c>), not published for the others.
    /// </summary>
    public static async Task<string> ChangesTo(string proposed, string state = VersionComparisonViewModel.Merged, IReadOnlyDictionary<string, ChangeGuideViewModel>? guides = null)
    {
        var classified = await new ContractCompatibilities(new YamlContractShapes()).ClassifyAsync(Contract("2.4.1"), proposed, TestContext.Current.CancellationToken);
        var operations = classified.Changes.GroupBy(change => change.Operation).Select(operation => new OperationChangesViewModel(NameOf(operation.Key), operation.Key,
            [.. operation.Select(change => new ApiChangeViewModel(change.Part, change.Location, change.Kind, change.Value, change.Sign, change.Verdict)
            {
                Guide = change.Verdict == "breaking" ? guides?.GetValueOrDefault(string.Join('/', change.Location)) ?? ChangeGuideViewModel.Unpublished : null,
            })]));
        return Page(new VersionComparisonViewModel("2.4.1", "3.0.0", state, state == VersionComparisonViewModel.Merged ? DateTimeOffset.UnixEpoch : null,
            new ProposingPullRequestViewModel("acme/orders-contracts", 7, new Uri("https://github.com/acme/orders-contracts/pull/7"), "c0ffee1"),
            DateTimeOffset.UnixEpoch, classified.Compatibility == "unavailable", [.. operations]));
    }

    private static string Page(VersionComparisonViewModel comparison) =>
        JsonSerializer.Serialize(ApiChangesView.Of(new ApiChangesViewModel([comparison]), new Paging(1, Paging.Most)), FoundryJsonContext.Default.ApiChangesView);

    private static string NameOf(string key) => key switch
    {
        "GET /orders/{orderId}" => "orders.get",
        "DELETE /orders/{orderId}" => "orders.cancel",
        "POST /orders" => "orders.create",
        _ => key,
    };
}
