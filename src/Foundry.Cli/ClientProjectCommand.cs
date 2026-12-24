using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --project [--contract-repository &lt;name&gt; --commit &lt;commit&gt;] [--json]</c> (EP-007):
/// generates again the code of the SDK repository it runs in, from the last contract Foundry imported, or from the one of that
/// repository at that commit; for the CI of the repository, by the OIDC token of its forge given in <c>FOUNDRY_TOKEN</c>, as for a
/// person of the owner team. Only the generated code, the contract it is generated from and the manifest are written; nothing
/// when the repository is already generated from that version (<see cref="ExitCode.Valid"/> too, the outcome says which). The
/// language is the one of the manifest, and the whole contract is generated, so that <c>--lang</c>, <c>--ops</c> and
/// <c>--update</c> are refused beside it.
/// </summary>
internal sealed class ClientProjectCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan, string workingDirectory) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        if (scan.Value(model.ClientLanguage) is not null || scan.Values(model.ClientOperations).Count > 0 || scan.Flag(model.ClientUpdate))
        {
            throw new UsageRefusedException("usage.client-project");
        }

        var query = new PlanSdkRegenerationQuery(new ApiName(scan.Argument!), Reference());
        var path = environment.Value(null, "PATH");
        using var foundry = FoundryConnection.Of(environment, model, scan, environment.Language(null), files);
        var plan = await ClientGenerationModule.PlanningProject(foundry, path, workingDirectory).HandleAsync(query, cancellation);
        await ClientGenerationModule.RegenerateAsync(plan, path, workingDirectory, cancellation);
        await output.WriteAsync(scan.Flag(model.ClientJson) ? Document(plan) : Sentence(plan) + "\n");
        return ExitCode.Valid;
    }

    /// <summary>The contract asked; none for the last one imported. Its two names go together.</summary>
    private ContractReference? Reference()
    {
        var (repository, commit) = (scan.Value(model.ClientContractRepository), scan.Value(model.ClientCommit));
        if (repository is null && commit is null)
        {
            return null;
        }

        try
        {
            return new ContractReference(new RepositoryName(Forge.GitHub, repository ?? string.Empty), new ContractCommit(commit ?? string.Empty));
        }
        catch (Exception unnamed) when (unnamed is RepositoryLocationInvalidException or ContractCommitInvalidException)
        {
            throw new UsageRefusedException("usage.client-commit");
        }
    }

    private string Sentence(SdkRegenerationPlanViewModel plan) => plan.Contract is null
        ? Messages.Text("client.project.upToDate", plan.Source.Api, plan.Source.Version, plan.GeneratorVersion)
        : Messages.Text("client.project.regenerated", plan.GeneratorVersion, plan.Source.Api, plan.Source.Version, plan.Source.Repository, plan.Source.Commit);

    private static string Document(SdkRegenerationPlanViewModel plan) => JsonSerializer.Serialize(
        new ClientProjectReport(plan.Contract is null ? "upToDate" : "regenerated", plan.Source.Api, plan.Source.Version, plan.Source.Repository, plan.Source.Commit, plan.GeneratorVersion),
        ClientProjectReportJson.Default.ClientProjectReport) + "\n";
}

/// <summary>What <c>--project --json</c> prints: what was done (<c>regenerated</c>, <c>upToDate</c>), the contract, where it is in git, and the version of Kiota.</summary>
internal sealed record ClientProjectReport(string Outcome, string Api, string Version, string Repository, string Commit, string Kiota);

/// <summary>The JSON of the report, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ClientProjectReport))]
internal sealed partial class ClientProjectReportJson : JsonSerializerContext;
