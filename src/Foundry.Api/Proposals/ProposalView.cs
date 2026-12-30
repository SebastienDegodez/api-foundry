using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Api.Proposals;

/// <summary>
/// A proposal as the review page shows it (E1.5, E4.3, E5.1): its files, its items with their values and confidence, what
/// the generation could not cover, its pending count, whether it is approved, its notices and notes, the team's threshold
/// (and whether it is invalid), the version of the confidence weights, whether the team accepts automatically, and the protocol of
/// its API as the catalogue names it: <c>REST</c>, <c>EVENT</c> when its examples are of messages, <c>GRAPHQL</c> when they are of queries and mutations, <c>GRPC</c> when they are of the methods of a service (E1.11).
/// </summary>
internal sealed record ProposalView(
    string ProposalId,
    string ApiName,
    string ApiVersion,
    IReadOnlyList<ProposalView.FileView> Files,
    IReadOnlyList<ProposalView.ItemView> Items,
    IReadOnlyList<ProposalView.GapView> Uncovered,
    int PendingCount,
    bool Approved,
    IReadOnlyList<ProposalView.NoticeView> Notices,
    IReadOnlyList<ProposalView.NoteOnProposalView> Notes,
    string Threshold,
    bool ThresholdInvalid,
    string Weights,
    bool AutomaticAcceptance,
    string Protocol)
{
    /// <summary>A proposed file: its repository path and its content.</summary>
    internal sealed record FileView(string Path, string Content);

    /// <summary>
    /// A review item: its operation, its name, its technique, its versioned algorithm, its decision, its values with their
    /// origins, the notes on them, its scenario, the observed calls it stands for (E2.16) and its confidence score.
    /// </summary>
    internal sealed record ItemView(
        string Operation,
        string ItemName,
        string Technique,
        string? Algorithm,
        string Decision,
        IReadOnlyList<ValueView> Values,
        IReadOnlyList<NoteView> Notes,
        ScenarioView? Scenario,
        int? ObservedCalls,
        ConfidenceView Confidence);

    /// <summary>The confidence score of an item (E4.3, E4.6): two decimals, null without traced value; the share of each origin.</summary>
    internal sealed record ConfidenceView(string? Score, bool BelowThreshold, IReadOnlyList<ShareView> Shares);

    /// <summary>One kind of origin among an item's values: how many, its weight and its contribution, decimals as text.</summary>
    internal sealed record ShareView(string Kind, int Values, string Weight, string Contribution);

    /// <summary>The scenario an item comes from and the origin of its link (<c>tag</c>, <c>reference</c>, <c>pattern</c>).</summary>
    internal sealed record ScenarioView(string Reference, string Link);

    /// <summary>A value of an item: its path, its JSON text, its origin, that origin in the request's language and its kind.</summary>
    internal sealed record ValueView(string Path, string Value, string Origin, string OriginText, string Kind);

    /// <summary>A note on a value of an item: its path and its reason.</summary>
    internal sealed record NoteView(string Path, string Reason);

    /// <summary>What the generation could not cover: operation, field, technique, algorithm, reason and its message.</summary>
    internal sealed record GapView(string Operation, string Field, string Technique, string? Algorithm, string Reason, string Message);

    /// <summary>A notice on one operation: its reason and its message.</summary>
    internal sealed record NoticeView(string Operation, string Reason, string Message);

    /// <summary>A note on the proposal as a whole: its reason and its parameters.</summary>
    internal sealed record NoteOnProposalView(string Reason, IReadOnlyList<string> Parameters);

    public static ProposalView Of(ProposalReviewViewModel review, Language language)
    {
        var messages = MessageBundle.For(language);
        return new ProposalView(
            review.ProposalId.Value,
            review.Subject.Api.Name.Value,
            review.Subject.Api.Version.Value,
            [.. review.Files.Select(file => new FileView(file.Path, file.Content))],
            [.. review.Items.Select(item => Item(item, messages))],
            [.. review.Uncovered.Select(gap => new GapView(gap.Operation().Value, gap.Field(), gap.Provenance().Technique(), gap.Provenance().Algorithm()?.Text(),
                gap.Reason(), messages.Text("gap." + gap.Reason())))],
            review.PendingCount,
            review.Approved,
            [.. review.Notices.Select(notice => new NoticeView(notice.Operation.Value, notice.Reason, messages.Text(notice.Reason)))],
            [.. review.Notes.Select(note => new NoteOnProposalView(note.Reason, note.Parameters))],
            review.Threshold.ToString(CultureInfo.InvariantCulture),
            review.ThresholdInvalid,
            ConfidenceScore.Weights.Text(),
            review.AutomaticAcceptance,
            ProtocolOf(review.Protocol));
    }

    private static string ProtocolOf(ContractProtocol protocol) => protocol switch
    {
        ContractProtocol.Events => "EVENT",
        ContractProtocol.GraphQl => "GRAPHQL",
        ContractProtocol.Grpc => "GRPC",
        _ => "REST",
    };

    private static ItemView Item(ProposalReviewViewModel.Item item, MessageBundle messages) => new(
        item.Key.Operation.Value,
        item.Key.ItemName.Value,
        item.Technique,
        item.Algorithm?.Text(),
        EnumText.Lower(item.Decision),
        [.. item.Values.Select(value => new ValueView(value.Path, value.Value(), value.Origin(), OriginText.Of(value.Origin(), messages), OriginText.Kind(value.Origin())))],
        [.. item.Notes.Select(note => new NoteView(note.Path, note.Reason))],
        item.Scenario is { } scenario ? new ScenarioView(scenario.Reference, scenario.Link) : null,
        item.RepresentedCalls?.Count,
        Confidence(item));

    private static ConfidenceView Confidence(ProposalReviewViewModel.Item item)
    {
        var confidence = item.Confidence;
        var contributions = confidence.Contributions();
        return new ConfidenceView(
            confidence.Score() is { } score ? Plain(score) : null,
            item.BelowThreshold,
            [.. confidence.Shares.Select((share, index) => new ShareView(share.Kind.Text(), share.Values, Plain(share.Kind.Weight()), Plain(contributions[index])))]);
    }

    private static string Plain(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
