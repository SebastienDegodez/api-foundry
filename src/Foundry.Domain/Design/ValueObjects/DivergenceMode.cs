namespace Foundry.Domain.Design;

/// <summary>
/// How a team, or one of its APIs, follows a divergence up (E2.10, §14): an alert and the pull request on demand, the
/// default; an alert and the pull request with it; or the pull request only, for contracts generated from code.
/// </summary>
public enum DivergenceMode
{
    AlertPullRequestOnDemand,
    AlertAndPullRequest,
    PullRequestOnly,
}

/// <summary>The written form of a <see cref="DivergenceMode"/>, and when its pull request comes.</summary>
public static class DivergenceModeExtensions
{
    /// <summary>The mode as written in <c>.foundry/config.yaml</c>: <c>alert-pr-on-demand</c>.</summary>
    public static string Identifier(this DivergenceMode mode) => mode switch
    {
        DivergenceMode.AlertPullRequestOnDemand => "alert-pr-on-demand",
        DivergenceMode.AlertAndPullRequest => "alert-and-pr",
        _ => "pr-only",
    };

    /// <summary>The mode written so, none for any other text.</summary>
    public static DivergenceMode? Named(string identifier) =>
        Enum.GetValues<DivergenceMode>().Where(mode => mode.Identifier() == identifier).Select(mode => (DivergenceMode?)mode).FirstOrDefault();

    /// <summary>When the pull request of a divergence followed this way comes.</summary>
    internal static PullRequestTiming Timing(this DivergenceMode mode) => mode switch
    {
        DivergenceMode.AlertPullRequestOnDemand => PullRequestTiming.OnDemand,
        DivergenceMode.AlertAndPullRequest => PullRequestTiming.WithAlert,
        _ => PullRequestTiming.Only,
    };
}
