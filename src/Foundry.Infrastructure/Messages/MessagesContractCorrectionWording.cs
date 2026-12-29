using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words of the pull request of a contract correction, read from the message file of the team space's language (E1.9,
/// E1.21): each change explained finding by finding with the rule's own message, then the findings left as they are and
/// why, then the compatibility of the corrected contract and its suggested version (E1.14). The findings a
/// pull request has no room for are counted, not listed (<see cref="PullRequestBody.Limit"/>). Every text read from the
/// contract (its path, references, operations and names) is written as code on one line, its own backticks removed, so
/// that a contract can never write Markdown, a link or an <c>@mention</c> into the pull request.
/// </summary>
internal sealed partial class MessagesContractCorrectionWording : IContractCorrectionWording
{
    /// <summary>What the last section keeps for itself when the corrected findings alone would fill the body: its heading and its count.</summary>
    private const int RoomOfTheCount = 400;

    public string Title(Language language, string path) => MessageBundle.For(language).Text("pr.correction.title", path);

    public string Body(Language language, string author, ContractCorrectionDraft correction, ProposedCompatibility compatibility)
    {
        ArgumentNullException.ThrowIfNull(correction);
        ArgumentNullException.ThrowIfNull(compatibility);
        var messages = MessageBundle.For(language);
        var intro = messages.Text("pr.correction.intro", Code(correction.Path), author);
        var end = string.Join("\n", string.Empty, Compatibility(messages, compatibility), string.Empty, messages.Text("pr.correction.outro"));
        // What is corrected takes its room first: what is left as it is can be read in the audit.
        var room = PullRequestBody.Limit - LengthOf([intro, end]);
        var corrected = Section(messages, "pr.correction.corrected", correction, corrected: true, room - (correction.Corrections.All(item => item.IsCorrected()) ? 0 : RoomOfTheCount));
        var left = Section(messages, "pr.correction.left", correction, corrected: false, room - LengthOf(corrected));
        return string.Join("\n", [intro, .. corrected, .. left, end]);
    }

    /// <summary>
    /// « Compatibility (diff.classifier v1): Breaking, version 1.3.0 → 2.0.0 suggested. » (E1.14); the version is the
    /// contract's own text, written as code.
    /// </summary>
    private static string Compatibility(MessageBundle messages, ProposedCompatibility compatibility)
    {
        if (compatibility.Compatibility == ProposedCompatibility.Unavailable)
        {
            return messages.Text("pr.correction.compatibility.unavailable", compatibility.Algorithm);
        }

        var verdict = messages.Text("ui.compatibility.verdict." + compatibility.Compatibility);
        return compatibility.SuggestedVersion.Length == 0
            ? messages.Text("pr.correction.compatibility.noVersion", compatibility.Algorithm, verdict, Code(compatibility.CurrentVersion))
            : messages.Text("pr.correction.compatibility", compatibility.Algorithm, verdict, Code(compatibility.CurrentVersion), Code(compatibility.SuggestedVersion));
    }

    /// <summary>The findings of a section, as many as <paramref name="room"/> characters hold, then how many are not listed; nothing when there is none.</summary>
    private static List<string> Section(MessageBundle messages, string heading, ContractCorrectionDraft correction, bool corrected, int room)
    {
        var items = correction.Corrections.Where(item => item.IsCorrected() == corrected).ToList();
        if (items.Count == 0)
        {
            return [];
        }

        List<string> title = [string.Empty, messages.Text(heading)];
        var lines = items.Select(item => Item(messages, item)).ToList();
        var listed = CountWithin(lines, room - LengthOf([.. title, messages.Text("pr.correction.more", items.Count)]));
        return listed == lines.Count ? [.. title, .. lines] : [.. title, .. lines.Take(listed), messages.Text("pr.correction.more", lines.Count - listed)];
    }

    /// <summary>How many of the first lines these characters hold.</summary>
    private static int CountWithin(List<string> lines, int room)
    {
        var count = 0;
        while (count < lines.Count && (room -= lines[count].Length + 1) >= 0)
        {
            count++;
        }

        return count;
    }

    /// <summary>The characters these lines take, each with its line break.</summary>
    private static int LengthOf(IEnumerable<string> lines) => lines.Sum(line => line.Length + 1);

    private static string Item(MessageBundle messages, CorrectionFinding item) => messages.Text("pr.correction.item",
        item.Line.ToString(CultureInfo.InvariantCulture),
        messages.Text("ui.audit.rule." + item.Rule, [.. item.Arguments.Select(Code)]),
        Place(messages, item),
        Outcome(messages, item),
        item.Citation);

    private static string Place(MessageBundle messages, CorrectionFinding item) =>
        item.Places > 1 ? messages.Text("ui.audit.where.operations", item.Places) : Code(item.Site);

    private static string Outcome(MessageBundle messages, CorrectionFinding item) =>
        item.IsCorrected()
            ? messages.Text("ui.correction.change." + item.Rule, Code(item.Correction))
            : messages.Text("ui.correction.reason." + item.Outcome);

    /// <summary>A text of the contract as code on one line: its backticks removed, its line breaks a space.</summary>
    internal static string Code(string text) => "`" + LineBreaks().Replace(text.Replace("`", string.Empty, StringComparison.Ordinal), " ") + "`";

    [GeneratedRegex("[\\r\\n\\u0085\\u2028\\u2029]+")]
    private static partial Regex LineBreaks();
}
