using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry divergences</c>: the field-level divergences between the contracts of the team space and their traffic, as the
/// Contract vs traffic screen lists them (E2.9, E2.11, E5.4), for every API or the one named by <c>--api "&lt;name&gt;:&lt;version&gt;"</c>.
/// Exits <c>2</c> when a divergence is listed, so that a pipeline stops on it, <c>1</c> when none is but a contract could not
/// be reached (nothing was compared for it), <c>0</c> otherwise: an API that diverges nowhere, or is not observed, has nothing listed.
/// </summary>
internal sealed class DivergencesCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; private set; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var language = environment.Language(scan.Value(model.Language));
        Messages = MessageBundle.ForCommandLine(language);
        var filter = ApiFilter.Of(scan.Value(model.Api));
        using var foundry = FoundryConnection.Of(environment, model, scan, language, files);
        var list = await foundry.DivergencesAsync(cancellation);
        var divergences = list.Path("apis").Elements().Where(filter.Admits).ToList().Sum(Print);
        list.Path("unreached").Elements().ToList().ForEach(unreached => Line(Messages.Text("divergences.unreached", unreached.AsText())));
        if (divergences == 0 && !list.Path("unreached").IsEmpty)
        {
            Line(Messages.Text("divergences.unchecked"));
            return ExitCode.Impossible;
        }
        if (divergences == 0)
        {
            Line(Messages.Text("divergences.none"));
            return ExitCode.Valid;
        }
        Line(Messages.Text("divergences.summary", divergences));
        return ExitCode.DivergenceFound;
    }

    private int Print(JsonTree found)
    {
        Line(Messages.Text("divergences.api", found.Path("apiName").AsText(), found.Path("apiVersion").AsText(), found.Path("source").AsText(), found.Path("artifact").AsText()));
        return found.Path("operations").Elements().ToList().Sum(Operation);
    }

    private int Operation(JsonTree operation)
    {
        Line(Messages.Text("divergences.operation", operation.Path("operation").AsText(), operation.Path("calls").AsInt(0), operation.Path("impact").AsText()));
        var listed = operation.Path("divergences").Elements().ToList();
        listed.ForEach(divergence => Line(Messages.Text(
            "divergences.line",
            divergence.Path("part").AsText(),
            divergence.Path("location").AsText(),
            divergence.Path("field").AsText(),
            divergence.Path("rule").AsText(),
            divergence.Path("impact").AsText(),
            divergence.Path("level").AsText(),
            divergence.Path("calls").AsInt(0),
            divergence.Path("of").AsInt(0))));
        var unlisted = operation.Path("unlisted").AsInt(0);
        if (unlisted > 0)
        {
            Line(Messages.Text("divergences.unlisted", unlisted));
        }
        return listed.Count + unlisted;
    }

    private void Line(string text) => output.Write(text + "\n");

    /// <summary>Every API, or the one named <c>&lt;name&gt;:&lt;version&gt;</c>.</summary>
    private sealed record ApiFilter(string? Name, string? Version)
    {
        public static ApiFilter Of(string? api)
        {
            if (api is null)
            {
                return new ApiFilter(null, null);
            }
            var colon = api.LastIndexOf(':');
            return colon <= 0 || colon == api.Length - 1
                ? throw new UsageRefusedException("usage.api", api)
                : new ApiFilter(api[..colon], api[(colon + 1)..]);
        }

        public bool Admits(JsonTree found) =>
            Name is null || (Name == found.Path("apiName").AsText() && Version == found.Path("apiVersion").AsText());
    }
}
