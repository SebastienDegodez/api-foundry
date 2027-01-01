using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Api.Proposals;

/// <summary>The checks of E1.10 on a proposal: may it leave Foundry, and what each check found.</summary>
internal sealed record DeliveryVerdictView(bool Deliverable, IReadOnlyList<DeliveryVerdictView.CheckView> Checks)
{
    /// <summary>A check: its code, its name, its outcome and its findings.</summary>
    internal sealed record CheckView(string Check, string Name, string Outcome, IReadOnlyList<FindingView> Findings);

    /// <summary>A finding: its reason, its file, its detail, its message and whether it fails its check rather than flags it.</summary>
    internal sealed record FindingView(string Reason, string Path, string Detail, string Message, bool Fails);

    public static DeliveryVerdictView Of(DeliveryVerdict verdict, Language language)
    {
        var messages = MessageBundle.For(language);
        return new DeliveryVerdictView(verdict.Deliverable, [.. verdict.Checks.Select(check => new CheckView(check.Check, messages.Text("check." + check.Check), check.Outcome,
            [.. check.Findings.Select(finding => new FindingView(finding.Reason, finding.Path, finding.Detail,
                messages.Text("finding." + finding.Reason, finding.Path, finding.Detail), Fails(finding)))]))]);
    }

    /// <summary>Whether the finding fails its check: its reason is the code of a <see cref="FindingReason"/>, as the core writes it.</summary>
    private static bool Fails(CheckIssue issue) => Enum.Parse<FindingReason>(issue.Reason).Fails();
}

/// <summary>
/// What approving the proposal would let out of Foundry, and why (E1.10): the files with their diff, the reason, algorithm
/// and severity of each change, the checks, and whether it is approved.
/// </summary>
internal sealed record DeliveryPreviewView(
    string ProposalId,
    string Api,
    IReadOnlyList<DeliveryPreviewView.FilePreviewView> Files,
    IReadOnlyList<DeliveryPreviewView.ChangeView> Changes,
    DeliveryVerdictView Checks,
    bool Approved)
{
    /// <summary>A file: its path, its added and removed lines and its diff.</summary>
    internal sealed record FilePreviewView(string Path, int AddedLines, int RemovedLines, IReadOnlyList<LineView> Diff);

    /// <summary>A line of a diff: <c>added</c>, <c>removed</c> or <c>unchanged</c>.</summary>
    internal sealed record LineView(string Kind, string Text);

    /// <summary>A change: its item, its reason, its versioned algorithm and its severity (<c>BREAKING</c>, <c>COMPATIBLE</c>).</summary>
    internal sealed record ChangeView(string Operation, string ItemName, string Reason, string? Algorithm, string Severity);

    public static DeliveryPreviewView Of(DeliveryPreviewViewModel preview, Language language) => new(
        preview.ProposalId.Value,
        preview.Subject.Api.DisplayName(),
        [.. preview.Files.Select(file => new FilePreviewView(file.Path, file.AddedLines, file.RemovedLines,
            [.. file.Diff.Select(line => new LineView(EnumText.Lower(line.Kind), line.Text))]))],
        [.. preview.Changes.Select(change => new ChangeView(change.Item.Operation.Value, change.Item.ItemName.Value, change.Reason, change.Algorithm?.Text(),
            EnumText.Upper(change.Severity)))],
        DeliveryVerdictView.Of(preview.Checks, language),
        preview.Approved);
}

/// <summary>The pull request's title and body before approval (E1.10), in the team's language, and whether a person rewrote it.</summary>
internal sealed record PullRequestDescriptionView(string Language, string Title, string Body, bool Edited)
{
    public static PullRequestDescriptionView Of(PullRequestDescription description) =>
        new(description.Language.Tag, description.Text.Title.Value, description.Text.Body.Value, description.Edited);
}

/// <summary>The title and body a person writes for the pull request (E1.10).</summary>
internal sealed record PullRequestTextInput(string? Title, string? Body);

/// <summary>The repository and base branch a person opens the pull request onto, on its forge (<c>github</c> unless named).</summary>
internal sealed record PullRequestTarget(string? Forge, string? Repository, string? Base);

/// <summary>The pull request opened: its identifier, which closes it, its address and its branch.</summary>
internal sealed record OpenedPullRequestView(string Id, string Address, string Branch)
{
    public static OpenedPullRequestView Of(OpenedPullRequest opened) => new(PullRequestId.Of(opened.Address).Value, opened.Address.ToString(), opened.Branch.Value);
}

/// <summary>
/// The automatic merge of a proposal (E4.3): <c>allowed</c>; <c>state</c> <c>none</c>, <c>awaiting</c>, <c>merged</c> or
/// <c>stopped</c> (a merge asked of the forge, not confirmed yet, still awaits); the pull request's address; the cause of a
/// stop; the merge commit or the forge's words.
/// </summary>
internal sealed record AutomaticMergeView(bool Allowed, string State, string? Address, string? Cause, string? Detail)
{
    public static AutomaticMergeView Of(AutomaticMergeReviewViewModel review) => new(
        review.Allowed,
        review.Status is { } status ? EnumText.Lower(status.State == MergeState.Merging ? MergeState.Awaiting : status.State) : "none",
        review.PullRequest?.Address().ToString(),
        review.Status?.Outcome.Cause?.Code(),
        review.Status?.Outcome.Words is { } words && !string.IsNullOrWhiteSpace(words) ? words : null);
}
