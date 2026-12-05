using Foundry.Application.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Languages;

/// <summary>
/// The contracts the scenarios name, in business words: a contract « API Pastry 2.0 » and its operations « lire une
/// pâtisserie »… A contract is read by its name, which ends with its version; the examples are written by a fixed writer
/// that ignores any language.
/// </summary>
internal sealed class ScenarioContracts : IContractReader, IExamplesWriter, ISeeds
{
    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lister les pâtisseries"] = new("GET /pastry"),
        ["lire une pâtisserie"] = new("GET /pastry/{name}"),
        ["modifier une pâtisserie"] = new("PATCH /pastry/{name}"),
    };

    private readonly Dictionary<string, ContractOutline> contracts = [];

    public static IReadOnlyList<string> PastryOperations { get; } = [.. Operations.Keys];

    public static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new InvalidOperationException("Opération inconnue des scénarios : " + businessName);

    public void Prepare(string contractName)
    {
        var lastSpace = contractName.LastIndexOf(' ');
        var api = ApiIdentity.Of(contractName[..lastSpace], contractName[(lastSpace + 1)..]);
        contracts[contractName] = new ContractOutline(api, [.. PastryOperations.Select(Operation)]);
    }

    public ContractOutline Read(string contractName) => contracts[contractName];

    public string Write(ApiIdentity api, IReadOnlyList<OperationKey> operations, Seed seed) =>
        "APIExamples " + api.DisplayName() + " seed " + seed.Value + ": " + string.Join(", ", operations.Select(key => key.Value));

    public Seed SeedOf(TeamSpaceId teamSpaceId) => new("4211");
}
