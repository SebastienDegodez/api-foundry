namespace Foundry.Domain.ClientGeneration;

/// <summary>The migration guides published of the changes of a comparison, first-class collection (FR-304, FR-505).</summary>
public sealed class PublishedGuides
{
    private readonly Dictionary<ClassifiedChange, GuideCalls> guides = [];

    public PublishedGuides(IEnumerable<KeyValuePair<ClassifiedChange, GuideCalls>> published)
    {
        published.ToList().ForEach(guide => guides[guide.Key] = guide.Value);
    }

    public static PublishedGuides None => new([]);

    /// <summary>The calls of the guide of this change; none when it is not published.</summary>
    public GuideCalls? Of(ClassifiedChange change) => guides.GetValueOrDefault(change);
}
