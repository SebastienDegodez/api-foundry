namespace Foundry.Domain.Contract;

/// <summary>A place in a contract: the site and the line of its artifact (E1.9, E1.19).</summary>
public sealed record Location(Site Site, Line Line)
{
    public static Location Of(Site site, int line) => new(site, new Line(line));
}
