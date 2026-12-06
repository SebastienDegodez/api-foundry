namespace Foundry.Domain.Design;

/// <summary>
/// A dictionary whose targeted field is no parameter and no property of the contract (story #55 AC-03): its file name and
/// that field.
/// </summary>
public sealed record UnusedDictionaryTarget(string File, string Field);
