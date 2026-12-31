namespace Foundry.Domain.Design;

/// <summary>Refusal of a technique that does not suit the operations of a GraphQL API.</summary>
public sealed class TechniqueNotForGraphQlException(string technique) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TechniqueNotForGraphQl";

    public string Technique { get; } = technique;
}
