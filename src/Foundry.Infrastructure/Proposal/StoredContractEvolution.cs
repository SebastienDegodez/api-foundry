using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>An evolution of a contract as every storage mode keeps it (FR-204), one JSON document each: plain fields, so that a change of the domain leaves it readable.</summary>
internal sealed record StoredContractEvolution(
    string Id, string TeamSpace, string Person, string Agent, string ProposedAt, string Api, string Version, string Reason, List<StoredContractEdit?> Changes,
    StoredEvolutionDecision? Decision = null)
{
    // The document each evolution was read from, by identity: gone with the evolution.
    private static readonly ConditionalWeakTable<ContractEvolution, string> ReadFrom = [];

    public static string TextOf(ContractEvolution evolution) => JsonSerializer.Serialize(Of(evolution), StoredContractEvolutionJson.Documents.StoredContractEvolution);

    /// <summary>The evolution of the document; none, told to <paramref name="skipped"/>, when it is not one Foundry wrote.</summary>
    public static ContractEvolution? Read(string document, Action<string> skipped)
    {
        try
        {
            var evolution = JsonSerializer.Deserialize(document, StoredContractEvolutionJson.Documents.StoredContractEvolution)?.Evolution();
            if (evolution is not null)
            {
                ReadFrom.Add(evolution, document);
            }

            return evolution;
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped the unreadable evolution of a contract: " + unreadable.Message));
            return null;
        }
    }

    /// <summary>The document this evolution was read from, which a decision replaces, and no other.</summary>
    public static string FormerOf(ContractEvolution evolution) =>
        // Stryker disable once String : exception message
        ReadFrom.TryGetValue(evolution, out var document) ? document : throw new InvalidOperationException("only an evolution read from the store is decided");

    private static StoredContractEvolution Of(ContractEvolution evolution)
    {
        var ((author, at), (api, rationale)) = evolution.File();
        return new(evolution.Id.Value, author.Space.Value, author.Agent.Person, author.Agent.Client, StoreFiles.InstantText(at), api.Name.Value, api.Version.Value,
            rationale.Reason, [.. rationale.Changes.Select(StoredContractEdit.Of)], StoredEvolutionDecision.Of(evolution.Decision()));
    }

    private ContractEvolution Evolution() => new(new EvolutionId(Id), new EvolutionReview(new EvolutionFile(
        new FiledEvolution(new EvolutionAuthor(new TeamSpaceId(TeamSpace), new ProposingAgent(Person, Agent)), StoreFiles.Instant(ProposedAt)),
        new EvolutionSubject(ApiIdentity.Of(Api, Version), new EvolutionRationale(Reason, [.. Changes.Select(change => change?.Change() ?? throw new FormatException("a change of an evolution is missing"))]))), Decision?.Decision()));
}

/// <summary>What was decided: the team space, the person and when, the address of the pull request when it was accepted, the reason when it was rejected.</summary>
internal sealed record StoredEvolutionDecision(string TeamSpace, string Reviewer, string DecidedAt, string? PullRequest, string Reason)
{
    internal static StoredEvolutionDecision? Of(EvolutionDecision? decision) => decision is var ((space, (reviewer, at)), (pullRequest, reason))
        ? new(space.Value, reviewer.Name, StoreFiles.InstantText(at), pullRequest?.Value, reason.Text)
        : null;

    internal EvolutionDecision Decision() => new(
        new DecidingTeam(new TeamSpaceId(TeamSpace), new DecisionStamp(new Reviewer(Reviewer), StoreFiles.Instant(DecidedAt))),
        new EvolutionOutcome(PullRequest is null ? null : new PullRequestAddress(PullRequest), new DecisionReason(Reason)));
}

/// <summary>One change: the passage and what replaces it, then its lines from that line of the contract on, each after <c>-</c>, <c>+</c> or a space.</summary>
internal sealed record StoredContractEdit(string Before, string After, int Line, List<string> Lines)
{
    internal static StoredContractEdit Of(EvolutionChange change) => new(change.Edit.Before, change.Edit.After, change.Passage.Line,
        [.. change.Passage.Lines.Stream().Select(line => MarkOf(line.Change) + line.Text)]);

    internal EvolutionChange Change() => new(new ContractEdit(Before, After), new ChangedPassage(Line, new LineDifferences([.. Lines.Select(Read)])));

    private static char MarkOf(LineChange change) => change switch
    {
        LineChange.Added => '+',
        LineChange.Removed => '-',
        _ => ' ',
    };

    private static LineDifference Read(string line) => line switch
    {
        ['+', .. var text] => new(LineChange.Added, text),
        ['-', .. var text] => new(LineChange.Removed, text),
        [' ', .. var text] => new(LineChange.Unchanged, text),
        _ => throw new FormatException("a line of an evolution starts with its change"),
    };
}

/// <summary>The JSON of an evolution, generated at build time (Native AOT, no reflection): camel-case names, every field required but the decision.</summary>
[JsonSerializable(typeof(StoredContractEvolution))]
internal sealed partial class StoredContractEvolutionJson : JsonSerializerContext
{
    public static StoredContractEvolutionJson Documents { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    });
}
