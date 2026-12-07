using System.Text;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Design;

/// <summary>
/// The skill of an AI call as its journal keeps it (§11 Audit, E4.1): <c>gap-filling</c>, Foundry's own gap filling,
/// when no skill of the company or of the team was sent; otherwise the skills sent, <c>&lt;name&gt;@&lt;commit&gt;</c>
/// separated by <c>, </c>, as many as hold in <see cref="Longest"/> characters with <c>… and &lt;n&gt; more</c> after
/// them. Never a skill's instructions.
/// </summary>
internal static class AiCallSkills
{
    internal const string GapFilling = "gap-filling";
    internal const int Longest = 512;
    private const string Separator = ", ";

    /// <summary>Room kept for « … and &lt;n&gt; more », n at most 20.</summary>
    private const int More = 16;

    internal static string Of(TeamSkills skills)
    {
        var citations = skills.Skills.Select(skill => skill.Citation()).ToList();
        if (citations.Count == 0)
        {
            return GapFilling;
        }
        var all = string.Join(Separator, citations);
        return all.Length <= Longest ? all : Cut(citations);
    }

    private static string Cut(List<string> citations)
    {
        var kept = new StringBuilder(citations[0]);
        var written = 1;
        // Stryker disable once Equality : the loop never reaches written == Count, the whole list being longer than Longest while every kept prefix holds in Longest - More
        while (written < citations.Count && kept.Length + Separator.Length + citations[written].Length <= Longest - More)
        {
            kept.Append(Separator).Append(citations[written++]);
        }
        return kept + " … and " + (citations.Count - written) + " more";
    }
}
