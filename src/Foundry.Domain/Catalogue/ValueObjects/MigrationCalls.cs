namespace Foundry.Domain.Catalogue;

/// <summary>
/// The calls before and after of a migration guide in C# (FR-304, FR-410), and the name of the verified example whose
/// values they hold, never a value of the traffic (NFR-02).
/// </summary>
public sealed record MigrationCalls(string Example, CallPair Code);
