using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; [--ops &lt;operations&gt;] [--update] --lang &lt;language&gt;</c> (FR-401, FR-405, FR-410,
/// EP-004-S02, EP-004-S04): plans the typed client of the API (the language delivered, Kiota found in the PATH at the version
/// Foundry pins, the lock Kiota wrote beside the client, the contract as the catalogue of the Foundry instance serves it to
/// the person: at the version of the lock, or in force without a lock or with <c>--update</c>; the operations asked, else
/// those of the lock), then has Kiota write it in <c>src/Generated/&lt;Api&gt;/</c> (.NET) or <c>src/generated/&lt;api&gt;/</c> (Python) of the repository it runs in, with
/// Kiota's <c>kiota-lock.json</c>; a lock written by another version of Kiota is warned of, then written again by the pinned
/// one. In Python, it then gives the packages to install, those of .NET being on the « SDK » tab. Nothing is written when a check refuses. Distinct from
/// <c>foundry generate --contract</c>, the generation of examples, which it leaves as it is, and from <c>--project</c>
/// (<see cref="ClientProjectCommand"/>), the code of an SDK repository.
/// </summary>
internal sealed class ClientGenerateCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan, string workingDirectory) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        if (scan.Value(model.ClientContractRepository) is not null || scan.Value(model.ClientCommit) is not null || scan.Value(model.ClientProposed) is not null || scan.Flag(model.ClientJson))
        {
            throw new UsageRefusedException("usage.client-project-only");
        }
        var language = ClientLanguage.Of(scan.Value(model.ClientLanguage)!); // a language not delivered is refused before the instance is even named
        var path = environment.Value(null, "PATH");
        using var foundry = FoundryConnection.Of(environment, model, scan, environment.Language(null), files);
        var query = new PlanApiClientQuery(new ApiName(scan.Argument!), language.Value) { Operations = scan.Values(model.ClientOperations), Update = scan.Flag(model.ClientUpdate) };
        var plan = await ClientGenerationModule.Planning(foundry, path, workingDirectory).HandleAsync(query, cancellation);
        if (plan.LockedGeneratorVersion is { } locked)
        {
            await output.WriteAsync(Messages.Text("client.lockedByOtherKiota", locked, plan.GeneratorVersion) + "\n");
        }
        await ClientGenerationModule.GenerateAsync(plan, path, workingDirectory, cancellation);
        await output.WriteAsync(Messages.Text("client.generated", plan.GeneratorVersion, plan.Api.Name.Value, plan.Api.Version.Value, plan.Folder, plan.ClassName) + "\n");
        if (language == ClientLanguage.Python)
        {
            await output.WriteAsync(Messages.Text("client.packages.python", string.Join(' ', plan.Packages.Select(package => package.Name + "==" + package.Version))) + "\n");
        }
        return ExitCode.Valid;
    }
}
