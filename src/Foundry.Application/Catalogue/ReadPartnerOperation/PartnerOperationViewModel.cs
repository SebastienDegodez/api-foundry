using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of an operation at the « Portail partenaires » (FR-607, FR-104, principle 7), as the view of the company holds
/// it: the API (its name, its version, the date it was verified), the operation (how the page names it, its key, its group,
/// what the contract says of it), the accesses that open it, the fields of its request and of its responses with their type and rules, and its verified examples. Nothing
/// else: no owner team, no repository, no traffic, no divergence, no audit, no reviewer, no provenance.
/// </summary>
public sealed record PartnerOperationViewModel(
    string Api,
    string Version,
    DateTimeOffset VerifiedAt,
    string Operation,
    string Key,
    string? Group,
    IReadOnlyList<CatalogueField> Fields,
    IReadOnlyList<PartnerExampleViewModel> Examples)
{
    /// <summary>What the contract says of the operation, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>The accesses that open the operation, as the contract declares them; none while its view was written before they were, or when one would name what is masked.</summary>
    public IReadOnlyList<string>? Security { get; init; }

    /// <summary>Whether the operation also opens without any of these accesses.</summary>
    public bool SecurityOptional { get; init; }

    /// <summary>What each of its responses carries; none while its view was written before it was.</summary>
    public IReadOnlyList<OperationAnswerViewModel>? Answers { get; init; }

    /// <summary>The page of this operation of this API open to the company, with its responses and its verified examples among those of the API.</summary>
    public static PartnerOperationViewModel Of(PartnerApi api, CatalogueOperation operation, PartnerApiContent content) => new(
        api.Api.Name.Value, api.Api.Version.Value, api.VerifiedAt, operation.Name, operation.Key, operation.Group, operation.Fields,
        [.. content.Examples.For(new OperationKey(operation.Key)).Select(PartnerExampleViewModel.Of)])
    {
        Description = operation.Description,
        Security = operation.Security,
        SecurityOptional = operation.SecurityOptional,
        Answers = OperationAnswerViewModel.Of(operation, content.Contract.Answers),
    };
}

/// <summary>
/// A verified example as a partner reads it (FR-104, FR-607): its name, whether it is nominal or an error (<c>nominal</c>,
/// <c>error</c>) and the status of its response when known, its technique, and the day the owner team last reviewed it,
/// never who.
/// </summary>
public sealed record PartnerExampleViewModel(string Example, string Kind, string? Status, string Technique, DateTimeOffset? ReviewedAt)
{
    /// <summary>This example as the page shows it.</summary>
    public static PartnerExampleViewModel Of(PartnerExample example)
    {
        var answer = example.Trace.Answer;
        return new(example.Example.Name, answer.Kind().ToString().ToLowerInvariant(), answer.Status, answer.Technique, example.Trace.ReviewedAt);
    }
}
