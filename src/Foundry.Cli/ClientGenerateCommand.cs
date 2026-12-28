using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; [--ops &lt;operations&gt;] [--update] --lang &lt;language&gt;</c> (FR-401, FR-405, FR-410,
/// EP-004-S02, EP-004-S04): plans the typed client of the API (the language delivered, the Kiota Foundry
/// holds, the lock Kiota wrote beside the client, the contract as the catalogue of the Foundry instance serves it to
/// the person: at the version of the lock, or in force without a lock or with <c>--update</c>; the operations asked, else
/// those of the lock), then has Kiota write it in the folder of its language (<c>src/Generated/&lt;Api&gt;/</c> in .NET) of the repository it runs in, with
/// Kiota's <c>kiota-lock.json</c>; a lock written by another version of Kiota is warned of, then written again by the pinned
/// one. In every other language than .NET, it then gives the packages to install, those of .NET being on the « SDK » tab. Nothing is written when a check refuses. Distinct from
/// <c>foundry generate --contract</c>, the generation of examples, which it leaves as it is, and from <c>--project</c>
/// (<see cref="ClientProjectCommand"/>), the code of an SDK repository.
/// With <c>--contract &lt;file or https address&gt;</c> (FR-401), the contract is read there, without a Foundry instance nor a token: its title
/// names the client unless the API is given, its version is the one generated, and the command says which address the code calls.
/// </summary>
internal sealed class ClientGenerateCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan, string workingDirectory) : ICommandRun
{
    /// <summary>What stands between a package and its version where its language declares it; none for .NET, whose packages the « SDK » tab gives.</summary>
    private static readonly Dictionary<ClientLanguage, string> VersionMarks = new()
    {
        [ClientLanguage.Java] = ":",
        [ClientLanguage.Python] = "==",
        [ClientLanguage.TypeScript] = "@",
        [ClientLanguage.Go] = "@",
        [ClientLanguage.Php] = ":",
        [ClientLanguage.Ruby] = ":",
        [ClientLanguage.Dart] = ":",
    };

    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var held = scan.Value(model.ClientContract);
        if (held is not null && AsksAnInstance())
        {
            throw new UsageRefusedException("usage.client-contract");
        }
        if (scan.Value(model.ClientContractRepository) is not null || scan.Value(model.ClientCommit) is not null || scan.Value(model.ClientProposed) is not null || scan.Flag(model.ClientJson))
        {
            throw new UsageRefusedException("usage.client-project-only");
        }
        var language = ClientLanguage.Of(scan.Value(model.ClientLanguage)!); // a language not delivered is refused before the instance is even named
        var kiota = new KiotaLibrary();
        using var foundry = held is null ? FoundryConnection.Of(environment, model, scan, environment.Language(null), files) : null;
        var (planning, name) = foundry is not null
            ? (ClientGenerationModule.Planning(foundry, kiota, workingDirectory), new ApiName(scan.Argument!))
            : ClientGenerationModule.PlanningHeld((await ContractSources.Held(held!, workingDirectory).ReadAsync(cancellation)).Content, kiota, workingDirectory);
        var api = scan.Argument is { } given ? new ApiName(given) : name;
        // The contract the person holds is the one in force: the lock fixes its operations alone.
        var query = new PlanApiClientQuery(api, language.Value) { Operations = scan.Values(model.ClientOperations), Update = scan.Flag(model.ClientUpdate) || held is not null };
        var plan = await planning.HandleAsync(query, cancellation);
        if (plan.LockedGeneratorVersion is { } locked)
        {
            await output.WriteAsync(Messages.Text("client.lockedByOtherKiota", locked, plan.GeneratorVersion) + "\n");
        }
        await ClientGenerationModule.GenerateAsync(plan, kiota, workingDirectory, cancellation);
        await output.WriteAsync(Messages.Text("client.generated", plan.GeneratorVersion, plan.Api.Name.Value, plan.Api.Version.Value, plan.Folder, plan.ClassName) + "\n");
        if (VersionMarks.TryGetValue(language, out var mark))
        {
            await output.WriteAsync(Messages.Text("client.packages." + language.Value, string.Join(' ', plan.Packages.Select(package => package.Name + mark + package.Version))) + "\n");
        }
        if (held is not null)
        {
            await output.WriteAsync(OfHeldContract(plan, language));
        }
        return ExitCode.Valid;
    }

    /// <summary>What the « SDK » tab says for an API of the catalogue: the packages of .NET; and the address the code calls, no mock being there.</summary>
    private string OfHeldContract(ApiClientPlanViewModel plan, ClientLanguage language)
    {
        var packages = language == ClientLanguage.CSharp
            ? Messages.Text("client.packages.csharp", string.Join(", ", plan.Packages.Select(package => package.Name + " " + package.Version))) + "\n"
            : string.Empty;
        return packages + (plan.Address is { } address ? Messages.Text("client.calls", address) : Messages.Text("client.callsNothing")) + "\n";
    }

    private bool AsksAnInstance() =>
        scan.Flag(model.ClientUpdate) || scan.Flag(model.ClientProject) || scan.Value(model.FoundryUrl) is not null || scan.Value(model.TeamSpaceId) is not null;
}
