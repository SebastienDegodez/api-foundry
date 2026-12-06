using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// What the receiver kept for a team space, read from the exchange log of the host, where a test counts what one export
/// changed (the routes <c>/api/traffic</c> and <c>/api/traffic/exchanges</c> show it to the caller).
/// </summary>
internal static class ReceivedTraffic
{
    public const string PaymentsTeam = "payments-team";

    public static TrafficHistory History(OtlpHost host, string teamSpace = PaymentsTeam) =>
        host.Service<IExchangeLog>().History(new TeamSpaceId(teamSpace));

    public static int Exchanges(OtlpHost host, string teamSpace = PaymentsTeam) => History(host, teamSpace).Exchanges().Count;

    /// <summary>The exchanges of that path, as the exchanges route shows each.</summary>
    public static List<ExchangeView> OfPath(OtlpHost host, string path, string teamSpace = PaymentsTeam) =>
        History(host, teamSpace).Exchanges().All.Where(exchange => exchange.Request.Line.Target.Path == path).Select(View).ToList();

    /// <summary>An exchange as the exchanges route shows it: its method, path, status, headers and bodies.</summary>
    public sealed record ExchangeView(
        string Method, string Path, string? Query, int Status, string RequestHeaders, string ResponseHeaders, string? RequestBody, string? ResponseBody);

    private static ExchangeView View(Exchange exchange) => new(
        exchange.Request.Line.Method.Value,
        exchange.Request.Line.Target.Path,
        exchange.Request.Line.Target.Query,
        exchange.Response.Status.Value,
        Text(exchange.Request.Message.Headers),
        Text(exchange.Response.Message.Headers),
        exchange.Request.Message.Body?.Content,
        exchange.Response.Message.Body?.Content);

    private static string Text(Headers headers) => string.Join(", ", headers.Values.Select(header => header.Key + "=" + header.Value));
}
