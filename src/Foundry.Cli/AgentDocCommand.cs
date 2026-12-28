using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry agent-doc &lt;api&gt;</c> (P5.4): writes a Markdown sheet per group of operations of the API in <c>docs/agents/&lt;api&gt;/</c>, to give
/// to an agent. Every operation is read before the first sheet is written, so that a refusal leaves the folder as it was. A sheet already
/// there is replaced; any other file is left, and a Markdown one named, as it may be the sheet of a group that no longer exists. A link on the way is refused: a repository would choose the file replaced. A refusal
/// has the message and the exit code a call has.
/// </summary>
internal sealed class AgentDocCommand(TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    private const string Folder = "docs/agents/";
    private const string Extension = ".md";

    /// <summary>The directory the person gave, where they want it, links included; none for <see cref="Folder"/> in the current one.</summary>
    private string? Given => scan.Value(model.AgentDocDirectory);

    private string Root => Given ?? string.Empty;

    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var api = new ApiName(scan.Arguments[0]);
        var language = environment.Language(scan.Value(model.AgentDocLanguage));
        DescribedApiViewModel described;
        try
        {
            using var foundry = FoundryConnection.Connected(environment, model, scan, files);
            described = await CatalogueModule.DescribingApi(foundry).HandleAsync(new DescribeApiQuery(api), cancellation);
        }
#pragma warning disable CA1031 // Whatever stopped the description is told with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested)
#pragma warning restore CA1031
        {
            var (code, _, message) = new CallRefusals(Messages, "DescribingFailed").Of(refusal);
            await errors.WriteAsync(message + "\n");
            return code;
        }
        var folder = (Given is null ? Folder : string.Empty) + AgentSheetName.Of(api.Value).Value;
        List<(string File, int Operations, string Text)> sheets = [.. described.Groups.Select(group => (folder + "/" + group.Sheet.Value + Extension, group.Operations.Count, SheetOf(new ApiIdentity(api, described.Version), group, language)))];
        if (sheets.Select(sheet => files.LinkIn(Root, sheet.File)).FirstOrDefault(link => link is not null) is { } linked)
        {
            await errors.WriteAsync(Messages.Text("agent-doc.linked", Shown(linked)) + "\n");
            return ExitCode.CallUsage;
        }
        await WriteAsync(folder, sheets);
        return ExitCode.Valid;
    }

    private string SheetOf(ApiIdentity api, DescribedGroupViewModel group, Language language)
    {
        var usage = new CallUsage(model);
        List<TypedOperation> operations = [.. group.Operations.Select(operation => new TypedOperation(operation, usage.Of(api.Name.Value, operation.Operation.Text, operation.Described)))];
        return CatalogueModule.WritingAgentSheet().Handle(new WriteAgentSheetQuery(api, group.Name, operations, language));
    }

    private async Task WriteAsync(string folder, IReadOnlyList<(string File, int Operations, string Text)> sheets)
    {
        foreach (var (file, operations, text) in sheets)
        {
            CommandFiles.WriteText(files.Under(Root, file) ?? throw new UsageRefusedException("usage.unsafe-file", file), text);
            await output.WriteAsync(Messages.Text("agent-doc.written", Shown(file), operations) + "\n");
        }
        foreach (var other in files.NamesIn(Shown(folder), Extension).Select(name => folder + "/" + name).Except(sheets.Select(sheet => sheet.File), StringComparer.OrdinalIgnoreCase))
        {
            await output.WriteAsync(Messages.Text("agent-doc.other", TerminalText.Of(Shown(other))) + "\n");
        }
    }

    /// <summary>A file or a folder as the person would write it: under the directory they gave, the current one when it is empty.</summary>
    private string Shown(string path) => (Root, Root.TrimEnd('/')) switch
    {
        ("", _) => path,
        (_, var directory) => directory + "/" + path,
    };
}
