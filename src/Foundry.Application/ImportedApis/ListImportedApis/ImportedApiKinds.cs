namespace Foundry.Application.ImportedApis;

/// <summary>Which of the APIs Microcks has imported are listed: those of REST, and those of the other protocols examples are generated for (E1.11).</summary>
[Flags]
public enum ImportedApiKinds
{
    None = 0,

    /// <summary>The REST APIs.</summary>
    Rest = 1,

    /// <summary>Those of events, whose messages get examples.</summary>
    Events = 2,

    /// <summary>Those of GraphQL, whose queries and mutations get examples.</summary>
    GraphQl = 4,

    /// <summary>The REST APIs and those of events.</summary>
    RestAndEvents = Rest | Events,

    /// <summary>Every API examples are generated for.</summary>
    Generated = Rest | Events | GraphQl,
}
