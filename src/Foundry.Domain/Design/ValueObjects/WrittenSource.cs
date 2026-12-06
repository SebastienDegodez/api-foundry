namespace Foundry.Domain.Design;

/// <summary>
/// A source description an existing Arazzo document declares (E3.8): its name (<c>order-api</c>) and its <c>url</c> as
/// written, never fetched.
/// </summary>
public sealed record WrittenSource(string Name, string Url);
