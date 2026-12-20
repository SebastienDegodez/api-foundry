namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// A version of the client generator, Kiota (FR-401, FR-410), as it names itself without its build metadata
/// (« 1.40.0+baf6a48 » is « 1.40.0 »). Foundry pins one; a client is generated only with that very one.
/// </summary>
public sealed record GeneratorVersion
{
    private GeneratorVersion(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The version this text names, its build metadata dropped; refused when blank.</summary>
    public static GeneratorVersion Of(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return new GeneratorVersion(text.Trim().Split('+')[0]);
    }
}
