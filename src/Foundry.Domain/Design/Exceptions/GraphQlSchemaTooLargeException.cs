namespace Foundry.Domain.Design;

/// <summary>Refusal of a GraphQL schema whose operations and types, written for the checks of the delivery, are beyond what they read: its examples could not be delivered.</summary>
public sealed class GraphQlSchemaTooLargeException(int characters) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "GraphQlSchemaTooLarge";

    /// <summary>The most characters the checks read.</summary>
    public int Characters { get; } = characters;
}
