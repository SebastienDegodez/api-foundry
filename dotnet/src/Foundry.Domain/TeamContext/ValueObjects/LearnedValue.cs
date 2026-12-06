namespace Foundry.Domain.TeamContext;

/// <summary>
/// A value a team learned for a field (E4.2): <c>customer.id</c> = <c>CUS-20931</c>. Built only by its two factories: a
/// correction never teaches a credential field nor a value that may not leave Foundry (§11 Données); a value named by a
/// person (discarded, read back from the journal) is taken as named, as in Java.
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
    /// The learned value a person names by its field and value; none when either is out of bounds, so that it is found
    /// nowhere.
    /// </summary>
    public static LearnedValue? Named(string? field, string? value) => Built(MemoryField.Named(field), MemoryValue.Named(value));

    private static LearnedValue? Taught(MemoryField? field, MemoryValue? value) =>
        field is null || field.NamesCredential() || value is null ? null : new LearnedValue(field, value);

    private static LearnedValue? Built(MemoryField? field, MemoryValue? value) =>
        field is null || value is null ? null : new LearnedValue(field, value);
}
