using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The guides of an API as its page lists them, in the order their team chose: the team that wrote them, each guide, and, for a person
/// of that team alone, what was left out of them, and whether a private API of the same folder keeps them from the other teams.
/// </summary>
public sealed record ApiGuidesViewModel(ApiOwner Owner, IReadOnlyList<GuideOutlineViewModel> Guides, GuidesLeftOutViewModel? LeftOut, bool SharedWithPrivate);

/// <summary>A guide in the list: the name of its file, which names it, its title and when it last changed.</summary>
public sealed record GuideOutlineViewModel(string Name, string Title, DateTimeOffset? ChangedAt)
{
    internal static GuideOutlineViewModel Of(ApiGuide guide) => new(guide.File.Name, guide.Title, guide.Text.ChangedAt);
}

/// <summary>The guides left out: the files too long, how many are too many, and both limits.</summary>
public sealed record GuidesLeftOutViewModel(IReadOnlyList<string> TooLong, int TooMany, int Most, int LongestKilobytes)
{
    internal static GuidesLeftOutViewModel? Of(GuidesLeftOut left) =>
        left.Any ? new GuidesLeftOutViewModel([.. left.TooLong.Select(file => file.Name)], left.TooMany, ApiGuides.Most, ApiGuides.LongestKilobytes) : null;
}
