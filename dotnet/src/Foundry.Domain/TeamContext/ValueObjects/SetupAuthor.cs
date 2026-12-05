using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The person who ran a first launch, as their identity names them (E5.6, §11 Audit). Not blank.</summary>
public sealed record SetupAuthor
{
    public SetupAuthor(string? name)
    {
        Name = PlainText.IsBlank(name) ? throw new ArgumentException("a first launch is run by a named person", nameof(name)) : name;
    }

    public string Name { get; }
}
