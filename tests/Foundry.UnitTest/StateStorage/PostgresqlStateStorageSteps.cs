// Bindings of postgresql-state-storage.feature: one start of Foundry builds the repositories and gateways of the state
// from its settings, as the composition root does (StateStorageModule.AddStateStorageModule), and the use case that lists
// the proposed contracts over them. No PostgreSQL here: the scenarios that need one are the integration tests of the host
// and the shared suite of the adapters played against PostgreSQL (Foundry.IntegrationTest/StateStorage). Scenario names
// start with their number (S3_).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

namespace Foundry.UnitTest.StateStorage;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PostgresqlStateStorageSteps : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-postgresql-state-storage-").FullName;

    private Dictionary<string, string?> settings = [];
    private Exception? refused;

    [Given(@"^une instance de Foundry dont le mode de stockage est « (postgresql) », sans secret de connexion$")]
    public void AnInstanceWithoutConnectionSecret(string mode) => settings = new()
    {
        ["foundry:storage:mode"] = mode,
        ["foundry:decisions:directory"] = Path.Combine(folder, "decisions"),
        ["foundry:team-spaces:directory"] = Path.Combine(folder, "team-spaces"),
    };

    [When(@"^Malik démarre Foundry$")]
    public void FoundryStarts() => refused = Record.Exception(Start);

    [Then(@"^il refuse de démarrer en nommant le réglage « ([^»]+) »$")]
    public void TheStartIsRefusedNaming(string setting) =>
        Assert.Contains(setting, refused?.Message ?? "(Foundry started without refusing)", StringComparison.Ordinal);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>One start of Foundry: the repositories and gateways of its settings, and the use case listing the proposed contracts over them.</summary>
    private void Start()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        using var provider = new ServiceCollection().AddSingleton(TimeProvider.System).AddStateStorageModule(configuration).BuildServiceProvider();
        _ = new ListProposedContractsUseCase(provider.GetRequiredService<IProposedContractRepository>());
        _ = provider.GetRequiredService<IDecisionJournalGateway>();
    }
}
