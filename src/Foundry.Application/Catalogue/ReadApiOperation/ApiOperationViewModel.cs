using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of an API of the catalogue as the last pass kept it (FR-103, FR-105, NFR-03): the card of the API (its name,
/// its version, its owner), the address of its mock in Microcks, none when Foundry knows no address of Microcks nor for an Events API or a gRPC service, the date
/// of its last verification and whether it is stale, the operations of the version in force, and the operation asked,
/// none when the page of the API is asked.
/// </summary>
public sealed record ApiOperationViewModel(
    ApiIdentity Api,
    ApiOwner Owner,
    string? MockAddress,
    DateTimeOffset? VerifiedAt,
    bool Stale,
    IReadOnlyList<OperationOutlineViewModel> Operations,
    OperationPageViewModel? Operation)
{
    /// <summary>
    /// The operations observed in the traffic counted, out of those of the version in force, dated (EP-001-S11); none while
    /// the last pass kept no count of them, nor for an API that is not REST, whose traffic Foundry does not read.
    /// </summary>
    public ApiTrafficViewModel? Traffic { get; init; }

    /// <summary>How Microcks serves the API: <c>REST</c>, <c>EVENT</c>, <c>GRAPHQL</c> or <c>GRPC</c> (EP-001-S24, FR-101).</summary>
    public required string Protocol { get; init; }

    /// <summary>When Microcks imported it (FR-102); none when it gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }

    /// <summary>The dated summary of its last audit, never its detail (EP-001-S24, FR-102, rule of EP-001-S03).</summary>
    public CatalogueAuditViewModel? Audit { get; init; }

    /// <summary>Its contract / traffic divergences, dated, and those of each operation (EP-001-S24, FR-102).</summary>
    public ApiDivergencesViewModel Divergences { get; init; } = ApiDivergencesViewModel.NotObserved;

    /// <summary>The examples delivered of each of its operations that has one, in the order of the operations (EP-001-S24, FR-104).</summary>
    public IReadOnlyList<ApiOperationExamplesViewModel> Examples { get; init; } = [];

    /// <summary>
    /// The bound repository that carries its contract, as Microcks imported it (EP-001-S23, FR-102); none for an API whose
    /// importer reads no repository bound to a team.
    /// </summary>
    public string? Repository { get; init; }

    /// <summary>
    /// Whether its contract in force can be downloaded (P1.3): it is a REST, an Events, a GraphQL or a gRPC API whose contract the last pass read in Microcks;
    /// never one whose contract is only proposed.
    /// </summary>
    public bool Downloadable { get; init; }

    /// <summary>Whether it is a GraphQL API, whose schema says what an operation takes and gives.</summary>
    public bool ServesGraphQl() => Protocol == ApiProtocol.GraphQl.Name;

    /// <summary>Whether it is a gRPC service, whose contract says what a method takes and gives.</summary>
    public bool ServesGrpc() => Protocol == ApiProtocol.Grpc.Name;

    /// <summary>Whether it is an Events API, whose messages no address of a mock answers.</summary>
    public bool ServesEvents() => Protocol == ApiProtocol.Events.Name;
}

/// <summary>An operation of the version in force: how the page names it (its <c>operationId</c>, else its key), its key and its group.</summary>
public sealed record OperationSummaryViewModel(string Operation, string Key, string? Group);

/// <summary>
/// An operation of the page of an API: how the page names it, its key, its group, and the fields of its request, in the order
/// of the contract, by which the command line lists the arguments it takes (FR-501).
/// </summary>
public sealed record OperationOutlineViewModel(string Operation, string Key, string? Group, IReadOnlyList<OperationFieldViewModel> Fields);

/// <summary>A field of the request of an operation, without its type nor its rules, which the page of the operation gives: its name, its place and whether the contract requires it.</summary>
public sealed record OperationFieldViewModel(string Name, string Place, bool Required);

/// <summary>The operation asked: how the page names it, its key, its group and the fields of its request.</summary>
public sealed record OperationPageViewModel(string Operation, string Key, string? Group, IReadOnlyList<CatalogueField> Fields)
{
    /// <summary>What the contract says of the operation, as written, never interpreted; none when it says nothing (EP-001-S18, FR-103).</summary>
    public string? Description { get; init; }

    /// <summary>The statuses of the responses the contract declares for it, as written (FR-503); none while the last pass kept none of them.</summary>
    public IReadOnlyList<string>? Responses { get; init; }

    /// <summary>What each of these responses carries, in the order of the contract; none while the last pass kept nothing of it.</summary>
    public IReadOnlyList<OperationAnswerViewModel>? Answers { get; init; }

    /// <summary>The accesses that open the operation, as the contract declares them (<c>http bearer</c>, FR-502); none while the last pass kept none of them.</summary>
    public IReadOnlyList<string>? Security { get; init; }

    /// <summary>Whether the operation also opens without any of these accesses.</summary>
    public bool SecurityOptional { get; init; }

    /// <summary>Whether what the contract says of its fields is still to be read, by the next pass: it was kept before Foundry read it.</summary>
    public bool AwaitsMeanings { get; init; }

    /// <summary>The address of the operation in the console of Microcks (P1.4); none when Foundry knows no Microcks.</summary>
    public string? MicrocksUrl { get; init; }

    /// <summary>Its examples delivered by a merged pull request: reviewed, then apart those the team's rule accepted (FR-104).</summary>
    public OperationExamplesViewModel Examples { get; init; } = OperationExamplesViewModel.None;

    /// <summary>Its calls and those of the fields of its request in the traffic counted, dated (EP-001-S11); none while the last pass kept no count of it.</summary>
    public OperationTrafficViewModel? Traffic { get; init; }

    /// <summary>Its trial on the mock of its API (EP-001-S08); none when Foundry knows no address of Microcks.</summary>
    public OperationTrialViewModel? Trial { get; init; }

    /// <summary>
    /// The fields the version in force added to its request, with that version (EP-001-S23, FR-301); none when the merged
    /// comparison that delivered the version in force added none to it, or when Foundry keeps no such comparison.
    /// </summary>
    public AddedFieldsViewModel? Added { get; init; }
}
