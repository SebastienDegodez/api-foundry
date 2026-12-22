using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// The answer of a mock on one line (FR-501, FR-502, FR-503): its status, its fields and the target it came from,
/// <c>201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)</c>. An error the contract declares names its code and its message
/// first, <c>422 AMOUNT_EXCEEDS_PAYMENT · le montant dépasse le reste à rembourser (mock)</c>; an answer it does not declare
/// says so before its status. A member of an object is named by its path (<c>owner.name</c>), a list is told by its count
/// (<c>items [3]</c>); a body that is not JSON is shown as it is. Everything the answer holds is untrusted:
/// <see cref="TerminalText"/>.
/// </summary>
internal static class MockAnswerLine
{
    private const string Between = " · ";

    public static string Of(CallReport report, MessageBundle messages)
    {
        string?[] parts = [report.Outcome == CallReport.UndeclaredResponse ? messages.Text("call.undeclared") : null, Status(report), Shown(report.Error?.Message), .. Fields(report)];
        return string.Join(Between, parts.Where(part => !string.IsNullOrEmpty(part))) + " (" + report.Target + ")";
    }

    private static string Status(CallReport report)
    {
        var status = report.Status?.ToString(CultureInfo.InvariantCulture);
        return report.Error?.Code is { } code ? status + " " + TerminalText.Of(code) : status!;
    }

    private static string? Shown(string? text) => text is null ? null : TerminalText.Of(text);

    /// <summary>What the body holds, but the code and the message already told.</summary>
    private static IEnumerable<string> Fields(CallReport report) => report.Body switch
    {
        null => [TerminalText.Of((report.Text ?? string.Empty).Trim())],
        { ValueKind: JsonValueKind.Object } body when body.EnumerateObject().Any() =>
            body.EnumerateObject().Where(member => !IsTold(member.Name, report.Error)).SelectMany(member => Fields(member.Name, member.Value)),
        { } body => [TerminalText.Of(Value(body))],
    };

    private static bool IsTold(string member, CallErrorViewModel? error) =>
        (member == CallErrorViewModel.CodeMember && error?.Code is not null) || (member == CallErrorViewModel.MessageMember && error?.Message is not null);

    private static IEnumerable<string> Fields(string path, JsonElement element) =>
        element.ValueKind == JsonValueKind.Object && element.EnumerateObject().Any()
            ? element.EnumerateObject().SelectMany(member => Fields(path + "." + member.Name, member.Value))
            : [TerminalText.Of(path) + " " + TerminalText.Of(Value(element))];

    private static string Value(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString()!,
        JsonValueKind.Array => "[" + element.GetArrayLength() + "]",
        _ => element.GetRawText(),
    };
}
