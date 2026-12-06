namespace Foundry.Domain.Design;

/// <summary>
/// When the pull request of a divergence comes (E2.10): none for an ignored one; on demand, once a person judged the
/// contract outdated; with its alert; or alone, without alert. A person always opens it from its preview (principle 1).
/// </summary>
public enum PullRequestTiming
{
    None,
    OnDemand,
    WithAlert,
    Only,
}

/// <summary>The written form of a <see cref="PullRequestTiming"/>.</summary>
public static class PullRequestTimingExtensions
{
    /// <summary>The timing as written: <c>on-demand</c>.</summary>
    public static string Identifier(this PullRequestTiming timing) => DesignCodes.Kebab(timing.ToString());

    /// <summary>Whether the pull request comes without waiting for a person's judgement.</summary>
    internal static bool PresumesOutdated(this PullRequestTiming timing) =>
        timing == PullRequestTiming.WithAlert || timing == PullRequestTiming.Only;
}
