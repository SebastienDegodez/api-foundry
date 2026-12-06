using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a value source is asked about: the field's address, its operation and its path in the example, and its
/// declaration, its name, its schema and the value an enclosing declared example gives it (the operation's example,
/// or a member or element of the enclosing object's or array's example). Evolution rule: additions only.
/// </summary>
public sealed record ValueField(FieldAddress Address, FieldDeclaration Declaration)
{
    public ValueField(OperationKey operation, ValuePath path, string name, SchemaSpecification schema, ExampleValue? enclosing)
        : this(new FieldAddress(operation, path), new FieldDeclaration(new NamedSchema(name, schema), enclosing))
    {
    }

    public OperationKey Operation => Address.Operation;

    public ValuePath Path => Address.Path;

    public string Name => Declaration.Name;

    public SchemaSpecification Schema => Declaration.Schema;

    /// <summary>The value an enclosing declared example gives the field, if any.</summary>
    public ExampleValue? Enclosing => Declaration.Enclosing;

    /// <summary>The field name in lower case, letters and digits only: <c>postal_code</c> is <c>postalcode</c>.</summary>
    internal string NormalizedName() => Normalized(Name);

    /// <summary>A name in lower case, letters and digits only.</summary>
    internal static string Normalized(string name) =>
        string.Concat(PlainText.LowerCaseRoot(name).Where(character => character is >= 'a' and <= 'z' or >= '0' and <= '9'));

    /// <summary>
    /// Whether it is a parameter its operation's path names, the key Microcks dispatches on: <c>name</c> of
    /// <c>GET /pastry/{name}</c> (PRD §5).
    /// </summary>
    internal bool IsPathParameter() => Path.IsParameter() && Operation.Value.Contains("{" + Name + "}", StringComparison.Ordinal);

    /// <summary>A property of this object field.</summary>
    internal ValueField Property(string property, SchemaSpecification propertySchema, ExampleValue? declared) =>
        new(Address.Property(property), new FieldDeclaration(new NamedSchema(property, propertySchema), declared));

    /// <summary>An element of this array field, named like the array.</summary>
    internal ValueField Element(int index, SchemaSpecification itemSchema, ExampleValue? declared) =>
        new(Address.Element(index), Declaration.Element(itemSchema, declared));
}
