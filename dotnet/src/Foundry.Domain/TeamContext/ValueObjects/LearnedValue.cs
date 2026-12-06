namespace Foundry.Domain.TeamContext;

/// <summary>A value a team learned for a field (E4.2): <c>customer.id</c> = <c>CUS-20931</c>.</summary>
public sealed record LearnedValue(MemoryField Field, MemoryValue Value)
{
    /// <summary>
    /// What a correction at this path with this JSON text teaches; nothing for a credential field, a value that is not a
    /// safe scalar, or a path or value out of bounds (§11 Données).
    /// </summary>
    public static LearnedValue? Corrected(string? path, string? json)
    {
        var field = MemoryField.LearnedAt(path);
        return field is null || field.NamesCredential() ? null : Taught(field, MemoryValue.Corrected(json));
    }

    /// <summary>The learned value a person names by its field and value; none when either is out of bounds, so that it is found nowhere.</summary>
    public static LearnedValue? Named(string? field, string? value) => Taught(MemoryField.Named(field), MemoryValue.Named(value));

    private static LearnedValue? Taught(MemoryField? field, MemoryValue? value) =>
        field is null || value is null ? null : new LearnedValue(field, value);
}
