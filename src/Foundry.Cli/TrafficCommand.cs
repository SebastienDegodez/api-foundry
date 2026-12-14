using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry traffic --har &lt;file&gt;</c>: imports a HAR file into the traffic of the team space, as zone 3 of the Sources
/// screen does (E2.17, E5.4), through the same HTTP resource. A file Foundry refuses (a credential in a header, too large)
/// ends with <c>1</c> and its reason.
/// </summary>
internal sealed class TrafficCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; private set; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var language = environment.Language(scan.Value(model.Language));
        Messages = MessageBundle.ForCommandLine(language);
        using var foundry = FoundryConnection.Of(environment, model, scan, language, files);
        var imported = await foundry.ImportHarAsync(scan.Value(model.Har)!, cancellation);
        await output.WriteAsync(Messages.Text("traffic.imported", imported.Path("exchanges").AsInt(0), imported.Path("ignored").AsInt(0), imported.Path("incomplete").AsLong(0)) + "\n");
        return ExitCode.Valid;
    }
}
