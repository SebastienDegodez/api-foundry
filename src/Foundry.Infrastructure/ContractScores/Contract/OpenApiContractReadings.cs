using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Application.Design.Published;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.Design;
using Foundry.Infrastructure.OpenApi;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// Reads what the score of a contract judges in an OpenAPI 3.x document (Anti-Corruption Layer), behind
/// <see cref="ContractGuard"/> as every contract: the words of its operations, its fields and parameters
/// (<see cref="DeclaredFields"/>), the examples of the requests and responses of its operations
/// (<see cref="DeclaredExamples"/>), what it gives beside them (<see cref="DeclaredExtras"/>), and how they are called and answered (<see cref="DeclaredCalls"/>). The errors an
/// operation is expected to declare and the broken references are published by Contract governance, so that the audit and the
/// score find the same ones; no rule a team chose is read. No criterion is applied here.
/// </summary>
internal sealed class OpenApiContractReadings(IContractExpectations expectations) : IContractReadingsGateway
{
    public ContractToScore? Read(string content, CancellationToken cancellationToken)
    {
        var document = new ContractDocument("contract", content);
        try
        {
            var guarded = ContractGuard.Guarded(document);
            var (api, version) = OpenApiContractReader.ParsedWithVersion(document, guarded);
            return expectations.Read(guarded) is { } expected
                ? new ContractToScore(Read(api, version, expected.Errors, cancellationToken), expected.HasBrokenReference)
                : null;
        }
        catch (ContractNotSupportedException)
        {
            return null;
        }
    }

    public ContractFlaw Flaw(string content) => new(
        expectations.Flaw(content) ?? (ContractGuard.IsWithinLimits(content) ? null : ContractNotReadableReason.TooLarge),
        ContractGuard.ReferenceLeaving(content));

    private static DeclaredContract Read(OpenApiDocument api, OpenApiSpecVersion version, IReadOnlyDictionary<string, IReadOnlyList<string>> expectedErrors, CancellationToken cancellationToken)
    {
        var found = DeclaredCalls.OperationsOf(api).ToList();
        var operations = found.Select(one => one.Operation).ToList();
        return new DeclaredContract(
            new ContractWording(new ContractPresentation(api.Info.Description, DeclaredExtras.Of(api, version, operations)), new OperationWordings([.. found.Select(Wording)])),
            new ContractUse(
                new ContractExchanges(DeclaredFields.Of(api), new ContractContents(DeclaredExamples.Of(api, found, cancellationToken))),
                DeclaredCalls.Of(api, expectedErrors)));
    }

    private static OperationWording Wording(PathOperation found)
    {
        var operation = found.Operation;
        return new(new ContractPlace(found.Name), new OperationWords(new OperationLabel(operation.OperationId, operation.Tags?.Count > 0), new OperationText(operation.Summary, operation.Description)));
    }
}
