namespace Foundry.Domain.TeamContext;

/// <summary>The person who ran a first launch, as their identity names them (E5.6, §11 Audit). Not blank.</summary>
public sealed record SetupAuthor
{
    public SetupAuthor(string? name)
    {
        // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("a first launch is run by a named person", nameof(name)) : name;
    }

    public string Name { get; }
}
