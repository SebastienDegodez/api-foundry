using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>
/// What is too heavy for an agent, by the one correction that lightens it, named by its code: <c>lighten-sends</c>,
/// <c>write-maximum</c> or <c>lower-maximum</c>; how many operations need it, and the first of them, the heaviest at the top.
/// It changes neither the points nor the status.
/// </summary>
public sealed record OverloadViewModel(string Correction, int Count, IReadOnlyList<HeavyOperationViewModel> Operations)
{
    internal static IReadOnlyList<OverloadViewModel> Of(ContractAppraisal appraisal) => [.. appraisal.Advice.Overloads.Select(Of)];

    private static OverloadViewModel Of(Overload overload) => new(overload.Correction, overload.Where.Count, [.. overload.Where.First.Select(HeavyOperationViewModel.Of)]);
}

/// <summary>An operation (<c>POST /claims</c>), and what weighs too much in it: what the agent sends, or the list it receives.</summary>
public sealed record HeavyOperationViewModel(string Operation, SentViewModel? Sent, ReceivedViewModel? Received)
{
    internal static HeavyOperationViewModel Of(HeavyOperation heavy) => new(
        heavy.Operation,
        heavy.Load.Sent is { } sent ? new SentViewModel(sent.Fields, sent.Levels) : null,
        heavy.Load.Read is { } list ? new ReceivedViewModel(list.RowTokens, list.TooManyRows(), list.Maximum, list.SuggestedMaximum()) : null);
}

/// <summary>What an agent sends: how many fields, and how many levels of objects.</summary>
public sealed record SentViewModel(int Fields, int Levels);

/// <summary>
/// The list an agent receives: how many tokens a row weighs, from how many rows a page is too long, the maximum the contract writes,
/// none when it writes none, and one that would do, none when a single row is too long.
/// </summary>
public sealed record ReceivedViewModel(int RowTokens, int TooManyRows, int? Maximum, int? SuggestedMaximum);
