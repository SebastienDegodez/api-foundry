using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;
using Foundry.Kiota;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --project [--contract-repository &lt;name&gt; --commit &lt;commit&gt;] [--json]</c> (EP-007):
/// generates again the code of the SDK repository it runs in, from the last contract Foundry imported, or from the one of that
/// repository at that commit; for the CI of the repository, by the OIDC token of its forge given in <c>FOUNDRY_TOKEN</c>, as for a
/// person of the owner team. The generated code, the contract it is generated from and the manifest are written, and in the team's
/// files the version of the SDK and its entry of the changelog, deduced from the changes of the contract; with
/// <c>--proposed &lt;folder&gt;</c>, the project, the changelog and the manifest of the pull request still open, those start from
/// them. Nothing
/// when the repository is already generated from that version, or when Foundry imported no contract for this SDK yet, which a
/// person or a CI can do nothing about (<see cref="ExitCode.Valid"/> too, the outcome says which). The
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
        var copy = (workingDirectory, scan.Value(model.ClientProposed) is { } proposed ? Path.GetFullPath(proposed, workingDirectory) : null);
        var (kiota, path) = (new KiotaLibrary(), environment.Value(null, "PATH"));
        using var foundry = FoundryConnection.Of(environment, model, scan, environment.Language(null), files);
        try
        {
            var plan = await ClientGenerationModule.PlanningProject(foundry, kiota, path, copy).HandleAsync(query, cancellation);
            await ClientGenerationModule.RegenerateAsync(plan, foundry, kiota, path, copy, cancellation);
            await output.WriteAsync(scan.Flag(model.ClientJson) ? Document(ReportOf(plan)) : Sentence(plan) + "\n");
        }
        catch (SdkContractNotImportedException none)
        {
            await output.WriteAsync(scan.Flag(model.ClientJson) ? Document(new ClientProjectReport("notImported", none.Api.Value)) : Messages.Text("client.project.notImported", none.Api.Value) + "\n");
        }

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
        : Messages.Text("client.project.regenerated", plan.GeneratorVersion, plan.Source.Api, plan.Source.Version, plan.Source.Repository, plan.Source.Commit) + " " + Released(plan.Release);

    private string Released(SdkRelease? release) => release is { Previous: { } previous, Next: { } next }
        ? Messages.Text("client.project.released", previous.Value, next.Value)
        : Messages.Text("client.project.unversioned");

    private static ClientProjectReport ReportOf(SdkRegenerationPlanViewModel plan) =>
        new(plan.Contract is null ? "upToDate" : "regenerated", plan.Source.Api, plan.Source.Version, plan.Source.Repository, plan.Source.Commit, plan.GeneratorVersion, plan.Release?.Previous?.Value, plan.Release?.Next?.Value);

    private static string Document(ClientProjectReport report) => JsonSerializer.Serialize(report, ClientProjectReportJson.Default.ClientProjectReport) + "\n";
}

/// <summary>What <c>--project --json</c> prints: what was done (<c>regenerated</c>, <c>upToDate</c>, or <c>notImported</c>, which names the API alone), the contract, where it is in git, the version of Kiota, and the version of the SDK on the main branch then in the pull request, none when the team manages it.</summary>
internal sealed record ClientProjectReport(string Outcome, string Api, string? Version = null, string? Repository = null, string? Commit = null, string? Kiota = null, string? PreviousSdk = null, string? Sdk = null);

/// <summary>The JSON of the report, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ClientProjectReport))]
internal sealed partial class ClientProjectReportJson : JsonSerializerContext;
