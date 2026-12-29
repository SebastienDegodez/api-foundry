using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One name a search of a view of the catalogue can find (FR-106): an API of the view, and where in it.</summary>
public sealed record SearchHit(ApiIdentity Api, HitSpot Spot)
{
    /// <summary>The name searched: that of the skill, the field or the operation, else the name of the API.</summary>
    internal string Name() => Spot.Name() ?? Api.Name.Value;

    /// <summary>The name of the API it belongs to.</summary>
    internal string ApiName() => Api.Name.Value;

    /// <summary>The name of the operation it is in, none for the API itself.</summary>
    internal string? OperationName() => Spot.Operation;

    internal int Rank(bool named) => Spot.Rank(named);
}
