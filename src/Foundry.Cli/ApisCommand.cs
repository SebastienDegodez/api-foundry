using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry apis [--mine | --unowned | --all] [--json]</c> (FR-501): lists the APIs of the catalogue the person may see, those
/// of their team spaces, those no team owns, or all of them, which is the default. It prints a line per API
/// (<see cref="ApiLines"/>) or, with <c>--json</c>, one document (<see cref="ApiListReport"/>), which then also tells why there
/// is no list. The exit code is 0 for a list, even empty, <see cref="ExitCode.Usage"/> for a command it does not accept and
/// <see cref="ExitCode.Impossible"/> when the instance gives no list.
/// </summary>
internal sealed class ApisCommand(TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var (code, report) = await ReportOf(cancellation);
        if (scan.Flag(model.ApisJson))
        {
            await output.WriteAsync(report.Document());
            return code;
        }
        await (report.Refusal is null ? output : errors).WriteAsync(string.Concat(new ApiLines(Messages).Of(report).Select(line => line + "\n")));
        return code;
    }

    /// <summary>The list, or what stopped it, but the person who interrupts it.</summary>
    private async Task<(int Code, ApiListReport Report)> ReportOf(CancellationToken cancellation)
    {
        try
        {
            var scope = Scope();
            using var foundry = FoundryConnection.Connected(environment, model, scan, files);
            return (ExitCode.Valid, ApiListReport.Of(scope, await CatalogueModule.Discovering(foundry).HandleAsync(new DiscoverApisQuery(scope), cancellation)));
        }
#pragma warning disable CA1031 // Whatever stopped the list is told in its report, with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested)
#pragma warning restore CA1031
        {
            var (_, reason, message) = new CallRefusals(Messages, "ListingFailed").Of(refusal);
            var usage = refusal is UsageRefusedException;
            return (usage ? ExitCode.Usage : ExitCode.Impossible, ApiListReport.Refused(Chosen() is [var only] ? only : null, usage, new CallRefusalReport(reason, message)));
        }
    }

    /// <summary>The scope chosen, all without a choice; two choices are refused.</summary>
    private CatalogueScopeChoice Scope() => Chosen() switch
    {
        [var only] => only,
        _ => throw new UsageRefusedException("usage.apis-scope"),
    };

    private List<CatalogueScopeChoice> Chosen()
    {
        var chosen = new[] { (model.MineApis, CatalogueScopeChoice.Mine), (model.UnownedApis, CatalogueScopeChoice.Common), (model.AllApis, CatalogueScopeChoice.All) }
            .Where(choice => scan.Flag(choice.Item1)).Select(choice => choice.Item2).ToList();
        return chosen.Count == 0 ? [CatalogueScopeChoice.All] : chosen;
    }
}
