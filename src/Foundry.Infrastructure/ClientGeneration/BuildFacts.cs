namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>What a target of <c>Resources/migration</c> wrote of one build (FR-505): a fact per line, <c>framework=net10.0</c>.</summary>
internal sealed class BuildFacts
{
    private readonly ILookup<string, string> facts;

    private BuildFacts(string file)
    {
        facts = File.ReadLines(file).Select(line => line.Split('=', 2)).Where(fact => fact.Length == 2).ToLookup(fact => fact[0], fact => fact[1]);
    }

    /// <summary>The project, by its full path.</summary>
    public string Project => facts["project"].First();

    /// <summary>The frameworks it is built for; an empty one for a project of the older format.</summary>
    public IEnumerable<string> Frameworks => facts["framework"].Select(framework => framework.Trim());

    public static BuildFacts Of(string file) => new(file);

    /// <summary>The values of this fact, as MSBuild evaluated them.</summary>
    public IReadOnlyList<string> Values(string fact) => [.. facts[fact].Where(value => !string.IsNullOrWhiteSpace(value))];

    /// <summary>Whether it says something of this fact, be it empty.</summary>
    public bool Tells(string fact) => facts.Contains(fact);
}
