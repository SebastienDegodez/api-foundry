using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where the request of a verified example goes: its path, its parameters in place, and its query parameters, each a text.</summary>
public sealed record CallAddress(string Path, ValueList<CallMember> Query)
{
    /// <summary>Whether this query parameter is set.</summary>
    internal bool HasQuery(string name) => Query.Any(parameter => parameter.Name == name);

    /// <summary>The same address without this query parameter.</summary>
    internal CallAddress WithoutQuery(string name) => this with { Query = [.. Query.Where(parameter => parameter.Name != name)] };
}
