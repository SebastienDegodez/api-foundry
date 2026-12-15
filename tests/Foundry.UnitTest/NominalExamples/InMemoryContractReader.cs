using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>
/// In-memory double of the contract reader: answers the REST contract a scenario prepared for a document, or refuses a
/// document the scenario declared non-REST. The real reader is proven by the infrastructure and integration tests.
/// </summary>
internal sealed class InMemoryContractReader : IContractReaderGateway
{

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => ValueTask.FromResult(Read(document));
    private readonly Dictionary<string, RestContract> contracts = [];
    private readonly HashSet<string> nonRestDocuments = [];

    public void Prepare(string documentName, RestContract contract) => contracts[documentName] = contract;

    public void DeclareNonRest(string documentName) => nonRestDocuments.Add(documentName);

    public RestContract Read(ContractDocument document) =>
        nonRestDocuments.Contains(document.Name)
            ? throw new ContractNotSupportedException(document.Name)
            : contracts.GetValueOrDefault(document.Name)!; // null for an unprepared document, which the use case then dereferences
}
