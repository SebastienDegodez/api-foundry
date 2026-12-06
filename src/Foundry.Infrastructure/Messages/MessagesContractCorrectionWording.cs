using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words of the pull request of a contract correction, read from the message file of the team space's language (E1.9,
/// E1.21): each change explained finding by finding with the rule's own message, then the findings left as they are and
/// why, then the compatibility of the corrected contract and its suggested version (E1.14). Every text read from the
/// contract (its path, references, operations and names) is written as code on one line, its own backticks removed, so
/// that a contract can never write Markdown, a link or an <c>@mention</c> into the pull request. Java's
/// <c>MessagesContractCorrectionWording</c>.
/// </summary>
public sealed partial class MessagesContractCorrectionWording : IContractCorrectionWording
{
    public string Title(Language language, string path) => MessageBundle.For(language).Text("pr.correction.title", path);

    public string Body(Language language, string author, ContractCorrectionViewModel correction, ContractCompatibilityViewModel compatibility)
    {
        ArgumentNullException.ThrowIfNull(correction);
        ArgumentNullException.ThrowIfNull(compatibility);
        var messages = MessageBundle.For(language);
        var lines = new List<string> { messages.Text("pr.correction.intro", Code(correction.Path), author) };
        Section(lines, messages, "pr.correction.corrected", correction, corrected: true);
        Section(lines, messages, "pr.correction.left", correction, corrected: false);
        lines.Add(string.Empty);
        lines.Add(Compatibility(messages, compatibility));
        lines.Add(string.Empty);
        lines.Add(messages.Text("pr.correction.outro"));
        return string.Join("\n", lines);
    }

    /// <summary>
    /// « Compatibility (diff.classifier v1): Breaking, version 1.3.0 → 2.0.0 suggested. » (E1.14); the version is the
    /// contract's own text, written as code.
    /// </summary>
    private static string Compatibility(MessageBundle messages, ContractCompatibilityViewModel compatibility)
    {
        if (compatibility.Compatibility == ContractCompatibilityViewModel.Unavailable)
        {
            return messages.Text("pr.correction.compatibility.unavailable", compatibility.Algorithm);
        }

        var verdict = messages.Text("ui.compatibility.verdict." + compatibility.Compatibility);
        return compatibility.SuggestedVersion.Length == 0
            ? messages.Text("pr.correction.compatibility.noVersion", compatibility.Algorithm, verdict, Code(compatibility.CurrentVersion))
            : messages.Text("pr.correction.compatibility", compatibility.Algorithm, verdict, Code(compatibility.CurrentVersion), Code(compatibility.SuggestedVersion));
    }

    private static void Section(List<string> lines, MessageBundle messages, string heading, ContractCorrectionViewModel correction, bool corrected)
    {
        var items = correction.Corrections.Where(item => item.IsCorrected() == corrected).ToList();
        if (items.Count == 0)
        {
            return;
        }

        lines.Add(string.Empty);
        lines.Add(messages.Text(heading));
        lines.AddRange(items.Select(item => messages.Text("pr.correction.item",
            item.Line.ToString(CultureInfo.InvariantCulture),
            messages.Text("ui.audit.rule." + item.Rule, [.. item.Arguments.Select(Code)]),
            Place(messages, item),
            Outcome(messages, item),
            item.Citation)));
    }

    private static string Place(MessageBundle messages, FindingCorrectionViewModel item) =>
        item.Places > 1 ? messages.Text("ui.audit.where.operations", item.Places) : Code(item.Site);

    private static string Outcome(MessageBundle messages, FindingCorrectionViewModel item) =>
        item.IsCorrected()
            ? messages.Text("ui.correction.change." + item.Rule, Code(item.Correction))
            : messages.Text("ui.correction.reason." + item.Outcome);

    /// <summary>A text of the contract as code on one line: its backticks removed, its line breaks a space.</summary>
    internal static string Code(string text) => "`" + LineBreaks().Replace(text.Replace("`", string.Empty, StringComparison.Ordinal), " ") + "`";

    [GeneratedRegex("[\\r\\n\\u0085\\u2028\\u2029]+")]
    private static partial Regex LineBreaks();
}
