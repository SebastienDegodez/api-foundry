namespace Foundry.Domain.TeamContext;

/// <summary>
/// A value a team learned for a field (E4.2): <c>customer.id</c> = <c>CUS-20931</c>. Never a credential field nor a value
/// that may not leave Foundry (masked, shaped as a key or token, §11 Données): such a learned value cannot be built, so
/// no memory entry ever holds one.
/// </summary>
public sealed record LearnedValue
{
    private LearnedValue(MemoryField field, MemoryValue value)
    {
        Field = field;
        Value = value;
    }

    public MemoryField Field { get; }

    public MemoryValue Value { get; }

    /// <summary>
    /// What a correction at this path with this JSON text teaches; nothing for a credential field, a value that is not a
    /// safe scalar, or a path or value out of bounds (§11 Données).
    /// </summary>
    public static LearnedValue? Corrected(string? path, string? json) => Taught(MemoryField.LearnedAt(path), MemoryValue.Corrected(json));

    /// <summary>
    /// The learned value a person names by its field and value; none when either is out of bounds or could never be
    /// learned, so that it is found nowhere.
    /// </summary>
    public static LearnedValue? Named(string? field, string? value) => Taught(MemoryField.Named(field), MemoryValue.Named(value));

    private static LearnedValue? Taught(MemoryField? field, MemoryValue? value) =>
        field is null || value is null || field.NamesCredential() || !value.IsSafe() ? null : new LearnedValue(field, value);
}
