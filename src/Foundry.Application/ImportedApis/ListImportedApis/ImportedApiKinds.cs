namespace Foundry.Application.ImportedApis;

/// <summary>Which of the APIs Microcks has imported are listed: those of REST, or also those of events, whose messages get examples (E1.11).</summary>
public enum ImportedApiKinds
{
    /// <summary>The REST APIs only.</summary>
    Rest,

    /// <summary>The REST APIs and those of events.</summary>
    RestAndEvents,
}
