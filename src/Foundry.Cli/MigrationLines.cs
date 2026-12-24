using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// The list of <c>foundry migrate</c> as lines (FR-505): the migration and the count of the touched calls, then one line per call,
/// <c>src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200</c>, and under it the lines its fix changes or why it has
/// none; then, each under its title and never counted, the
/// breaking changes to check by hand, the lines no breaking change explains, those that already failed and what was not read to the
/// end; last, the count of the fixes. The names of the contract, the paths and the words of the compiler are untrusted: <see cref="TerminalText"/>.
/// </summary>
internal sealed class MigrationLines(MessageBundle messages)
{
    private const string Between = " · ";
    private const string Next = " ; ";
    private const string Body = "body";

    public IEnumerable<string> Of(MigrationReport report) => report.Refusal is { } refusal
        ? refusal.Message.ReplaceLineEndings("\n").Split('\n').Select(TerminalText.Of)
        :
        [
            TerminalText.Of(report.Api + " " + report.From + " → " + report.To) + Between + messages.Text("migrate.count", report.TouchedCalls!),
            .. report.Calls!.SelectMany(call => Fix(call).Prepend(TerminalText.Of(call.File + ":" + Number(call.Line)) + " " + Told(call.Changes))),
            .. Titled("migrate.toCheck", report.ToCheck!.GroupBy(Headline).Select(same => Told([.. same]))),
            .. Titled("migrate.unexplained", report.Unexplained!.Select(line => TerminalText.Of(line.File + ":" + Number(line.Line) + " " + line.Message))),
            .. report.AlreadyFailing > 0 ? [messages.Text("migrate.alreadyFailing", report.AlreadyFailing)] : Array.Empty<string>(),
            .. Titled("migrate.unread", report.Unread!.Select(place => TerminalText.Of(place.ToString()))),
            .. Counted(report),
        ];

    /// <summary>The lines of the call its fix changes, as git shows them; or why it has none.</summary>
    private IEnumerable<string> Fix(TouchedCallReport call) => call.Fix is { } fix
        ? [.. fix.Before.Select(line => "  -" + Code(line)), .. fix.After.Select(line => "  +" + Code(line))]
        : ["  " + messages.Text("migrate.noFix." + call.NoFix)];

    /// <summary>A line of the person's code, its tabulations kept: nothing else in it acts on the terminal.</summary>
    private static string Code(string line) => string.Join('\t', line.Split('\t').Select(TerminalText.Of));

    /// <summary>How many fixes are proposed, or written and in which files, and what the person does next.</summary>
    private IEnumerable<string> Counted(MigrationReport report)
    {
        if (report.TouchedCalls == 0)
        {
            return [];
        }
        if (report is not { Applied: true, Fixes: > 0 })
        {
            return [messages.Text("migrate.fixes", report.Fixes!)];
        }
        var files = report.Calls!.Where(call => call.Fix is not null).Select(call => TerminalText.Of(call.File)).Distinct();
        return
        [
            messages.Text("migrate.applied", report.Fixes, string.Join(", ", files)),
            messages.Text("migrate.next", ClientName.Of(new ApiName(report.Api)).Folder, TerminalText.Of(report.From!), ShellWord.Of(report.Api)),
        ];
    }

    private static string Number(int line) => line.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private IEnumerable<string> Titled(string title, IEnumerable<string> lines)
    {
        var told = lines.Select(line => "  " + line).ToList();
        return told.Count == 0 ? told : told.Prepend(messages.Text(title));
    }

    /// <summary>The changes, each once whatever the operations it is in: <c>status PENDING retiré · orders.get, réponse 200 ; orders.list, réponse 200</c>.</summary>
    private string Told(IReadOnlyList<BreakingChangeReport> changes) =>
        string.Join(Next, changes.GroupBy(Headline).Select(same => same.Key + Between + string.Join(Next, same.Select(Place).Distinct())));

    /// <summary>What changed: <c>customerId requis</c>; a kind of change this command line does not know, by its code.</summary>
    private string Headline(BreakingChangeReport change)
    {
        var key = "migrate.change." + change.Kind + "." + change.Sign;
        return TerminalText.Of(messages.Has(key)
            ? messages.Text(key, NameOf(change), change.Value ?? string.Empty)
            : messages.Text("migrate.change.other", NameOf(change), change.Kind, change.Sign, change.Value ?? string.Empty)).Trim();
    }

    /// <summary>Where the change sits, by its name in the contract: <c>billing.city</c> for a field of the body, else its last step.</summary>
    private static string NameOf(BreakingChangeReport change) => change.Location switch
    {
        [Body, _, ..] => string.Join('.', change.Location.Skip(1)),
        [.., var last] => last,
        _ => string.Empty,
    };

    private string Place(BreakingChangeReport change) => TerminalText.Of(change.Operation) + (change.Kind == "operation"
        ? string.Empty
        : ", " + (change.Part == "request" ? messages.Text("migrate.request") : messages.Text("migrate.response", TerminalText.Of(change.Part))));
}
