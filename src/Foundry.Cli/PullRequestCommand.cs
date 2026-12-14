using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry pr --proposal &lt;id&gt; --repository &lt;name&gt;</c>: opens the pull request of a proposal onto a base branch of a
/// repository (E1.5, E5.4), through the HTTP resource the delivery preview calls, so with the same approval, checks and
/// reviewed description. Exits <c>2</c> when a check blocks the delivery, <c>1</c> on any other refusal.
/// </summary>
internal sealed class PullRequestCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; private set; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var language = environment.Language(scan.Value(model.Language));
        Messages = MessageBundle.ForCommandLine(language);
        using var foundry = FoundryConnection.Of(environment, model, scan, language, files);
        var opened = await foundry.OpenPullRequestAsync(scan.Value(model.Proposal)!, scan.Value(model.Forge) ?? "github", scan.Value(model.Repository)!, scan.Value(model.Base) ?? "main", cancellation);
        await output.WriteAsync(Messages.Text("pr.opened", opened.Path("address").AsText(), opened.Path("branch").AsText()) + "\n");
        return ExitCode.Valid;
    }
}
