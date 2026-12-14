using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words of the pull request that updates a contract to its traffic (E2.10, E2.13, E1.21), from the message files of
/// its language (<c>pr.update.*</c>, with the sections and the compatibility line of a contract correction,
/// <c>pr.correction.*</c>): each change and the divergence it answers, the departures left as they are and why, the
/// compatibility of the updated contract (E1.14), then who asked for it. A text from the contract is written as code.
/// </summary>
public sealed partial class MessagesContractUpdateWording : IContractUpdateWording
{
    public string Title(Language language, string path) => MessageBundle.For(language).Text("pr.update.title", path);

    public string Body(Language language, string author, ContractCorrectionViewModel correction, ContractCompatibilityViewModel compatibility)
    {
        ArgumentNullException.ThrowIfNull(correction);
        ArgumentNullException.ThrowIfNull(compatibility);
        var messages = MessageBundle.For(language);
        var lines = new List<string> { messages.Text("pr.update.intro", Code(correction.Path), author) };
        Section(lines, messages, "pr.correction.corrected", [.. correction.Corrections.Where(item => item.IsCorrected())]);
        Section(lines, messages, "pr.correction.left", [.. correction.Corrections.Where(item => !item.IsCorrected())]);
        lines.Add(string.Empty);
        lines.Add(Compatibility(messages, compatibility));
        lines.Add(string.Empty);
        lines.Add(messages.Text("pr.update.outro"));
        return string.Join('\n', lines);
    }

    /// <summary>
    /// « Compatibility (diff.classifier v1): Breaking, version 1.3.0 → 2.0.0 suggested. » (E1.14); the version is the
    /// contract's own text, written as code.
    /// </summary>
    internal static string Compatibility(MessageBundle messages, ContractCompatibilityViewModel compatibility)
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

    /// <summary>A text as Markdown code on one line: no backquote, each run of line breaks one space.</summary>
    internal static string Code(string text) => "`" + LineBreaks().Replace(text.Replace("`", string.Empty, StringComparison.Ordinal), " ") + "`";

    private static void Section(List<string> lines, MessageBundle messages, string heading, List<FindingCorrectionViewModel> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        lines.Add(string.Empty);
        lines.Add(messages.Text(heading));
        lines.AddRange(items.Select(item => messages.Text("pr.update.item",
            messages.Text("ui.audit.rule." + item.Rule, [.. item.Arguments.Select(Code)]),
            Code(item.Site), Outcome(messages, item), item.Citation)));
    }

    private static string Outcome(MessageBundle messages, FindingCorrectionViewModel item) => item.IsCorrected()
        ? messages.Text("ui.correction.change." + item.Rule, Code(item.Correction))
        : messages.Text("ui.correction.reason." + item.Outcome);

    [GeneratedRegex("[\\r\\n\\u0085\\u2028\\u2029]+")]
    private static partial Regex LineBreaks();
}
