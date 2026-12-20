using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --lang csharp</c> (FR-401, FR-410, EP-004-S02): plans the typed client of the API
/// (the language delivered, Kiota found in the PATH at the version Foundry pins, the contract in force as the catalogue of
/// the Foundry instance serves it to the person), then has Kiota write it in <c>src/Generated/&lt;Api&gt;/</c> of the
/// repository it runs in, with Kiota's <c>kiota-lock.json</c>. Nothing is written when a check refuses. Distinct from
/// <c>foundry generate --contract</c>, the generation of examples, which it leaves as it is.
/// </summary>
internal sealed class ClientGenerateCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan, string workingDirectory) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var language = scan.Value(model.ClientLanguage)!;
        ClientLanguage.Of(language); // a language not delivered is refused before the instance is even named
        var path = environment.Value(null, "PATH");
        using var foundry = FoundryConnection.Of(environment, model, scan, environment.Language(null), files);
        var plan = await ClientGenerationModule.Planning(foundry, path).HandleAsync(new PlanApiClientQuery(new ApiName(scan.Argument!), language), cancellation);
        await ClientGenerationModule.GenerateAsync(plan, path, workingDirectory, cancellation);
        await output.WriteAsync(Messages.Text("client.generated", plan.GeneratorVersion, plan.Api.Name.Value, plan.Api.Version.Value, plan.Folder, plan.ClassName) + "\n");
        return ExitCode.Valid;
    }
}
