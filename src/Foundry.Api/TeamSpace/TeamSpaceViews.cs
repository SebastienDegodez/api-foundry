using Foundry.Application.TeamSpace;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Api.TeamSpace;

/// <summary>
/// What the first launch shows (E5.6): the team space's setup, its fields at the top level, and
/// where the Foundry GitHub App is installed from (<c>foundry.github-app.install-url</c>), null when
/// unset; and whether the person may run it again.
/// </summary>
internal sealed record SetupPage(
    string TeamSpace,
    bool FirstLaunch,
    string? Forge,
    string? Repository,
    string? ContractFiles,
    string? Delivery,
    string? MicrocksUrl,
    bool WithoutMicrocks,
    bool GitHubAppRequired,
    string Ai,
    string? GitHubAppInstallation,
    bool Manageable)
{
    public static SetupPage Of(SetupOverviewViewModel setup, string? installation) => new(
        setup.TeamSpace, setup.FirstLaunch, setup.Forge, setup.Repository, setup.ContractFiles, setup.Delivery, setup.MicrocksUrl,
        setup.WithoutMicrocks, setup.GitHubAppRequired, setup.Ai, installation, setup.Manageable);
}

/// <summary>
/// The choices the first launch sends (E5.6): the forge (<c>github</c> when absent, <c>azure-devops</c>), the repository and
/// the pattern of its contract files, the delivery (<c>pull-requests</c>, <c>zip</c>) and, when connected, Microcks.
/// </summary>
internal sealed record SetupChoices(string? Forge, string? Repository, string? ContractFiles, string? Delivery, MicrocksChoice? Microcks)
{
    /// <summary>The forge of this name, GitHub when none is named.</summary>
    public static Forge ForgeNamed(string? forge) => string.IsNullOrWhiteSpace(forge) ? Domain.SharedKernel.Forge.GitHub : Domain.SharedKernel.Forge.Named(forge);
}

/// <summary>The Microcks connected at the first launch: its address, kept and never called, and its service account.</summary>
internal sealed record MicrocksChoice(string? Address, string? ServiceAccount);

/// <summary>A dictionary's edited text and, to open its pull request, the repository and base branch on their forge (<c>github</c> unless named).</summary>
internal sealed record DictionaryInput(string? Text, string? Forge, string? Repository, string? Base);

/// <summary>A confidence threshold as typed and, to open its pull request, the repository and base branch on their forge.</summary>
internal sealed record ThresholdInput(string? Threshold, string? Forge, string? Repository, string? Base);

/// <summary>
/// A learned value promoted into <c>.foundry/memory/</c> (E4.2), or a value observed in traffic promoted into its dictionary
/// (E4.7), and, to open its pull request, the repository and base branch on their forge.
/// </summary>
internal sealed record MemoryInput(string? Field, string? Value, string? Forge, string? Repository, string? Base);

/// <summary>
/// The settings of the Settings screen a person changed, each left out when unchanged: the pull request language and the
/// retention in days, as typed; and, to open its pull request, the repository and base branch on their forge.
/// </summary>
internal sealed record SettingsInput(string? Language, string? RetentionDays, string? Forge, string? Repository, string? Base);

/// <summary>A value, learned or observed in traffic, as JSON: its field and its value.</summary>
internal sealed record FieldValueInput(string? Field, string? Value);

/// <summary>The pull request of a team folder change opened, as JSON: its identifier, which closes it, its address and its branch.</summary>
internal sealed record TeamFolderPullRequestView(string Id, string Address, string Branch)
{
    public static TeamFolderPullRequestView Of(OpenedPullRequest opened) => new(PullRequestId.Of(opened.Address).Value, opened.Address.OriginalString, opened.Branch.Value);
}

/// <summary>
/// The pull request a team folder change would open, as JSON (E5.3): its file, branch, lines and diff (kinds <c>ADDED</c>,
/// <c>REMOVED</c>, <c>UNCHANGED</c>), its title and body in the team space's language, and the flags of its no-secret check
/// in the request's language (E1.10).
/// </summary>
internal sealed record TeamFolderChangeView(
    string Path,
    string Branch,
    int AddedLines,
    int RemovedLines,
    IReadOnlyList<TeamFolderChangeView.DiffLineView> Diff,
    string Title,
    string Body,
    IReadOnlyList<TeamFolderChangeView.FlagView> Flags)
{
    public static TeamFolderChangeView Of(TeamFolderChangePreviewViewModel preview, Language language)
    {
        var messages = MessageBundle.For(language);
        return new TeamFolderChangeView(
            preview.Path,
            preview.Branch,
            preview.AddedLines,
            preview.RemovedLines,
            [.. preview.Diff.Select(line => new DiffLineView(line.Kind.ToString().ToUpperInvariant(), line.Text))],
            preview.Title,
            preview.Body,
            [.. preview.Flags.Select(flag => new FlagView(flag.Reason, flag.Path, flag.Detail, messages.Text("teamFolder.flag." + flag.Reason, flag.Path, flag.Detail)))]);
    }

    /// <summary>A line of the diff: how it changes and its text.</summary>
    internal sealed record DiffLineView(string Kind, string Text);

    /// <summary>A flag: its reason, its file, its detail and its message.</summary>
    internal sealed record FlagView(string Reason, string Path, string Detail, string Message);
}
