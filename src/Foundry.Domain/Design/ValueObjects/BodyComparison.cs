namespace Foundry.Domain.Design;

/// <summary>
/// A body compared with its schema, walked from its root along the declared object schemas (E2.9), at most
/// <see cref="Deepest"/> levels: each property its present object requires and the body leaves out; each scalar value
/// outside its schema, as <c>traffic.dedup v1</c> tells it (<see cref="FieldPartition"/>); an object or an array given
/// another value; then each member the contract does not declare of an object closed to it: one whose
/// <c>additionalProperties</c> is <c>false</c>, or that declares properties and says nothing of others
/// (<see cref="AdditionalProperties"/>). Array items, <c>pattern</c> and <c>format</c> are not judged.
/// </summary>
internal sealed class BodyComparison
{
    internal const int Deepest = 16;
    private const string ObjectOpening = "{";
    private const string ArrayOpening = "[";

    private readonly string part;
    private readonly CallFindings findings;

    internal BodyComparison(string part, CallFindings findings)
    {
        this.part = part;
        this.findings = findings;
    }

    /// <summary>Whether a body of that schema is an object whose properties are judged.</summary>
    internal static bool DeclaresObject(SchemaSpecification schema) =>
        schema.Type.IsObject() || schema.Structure.Members.Properties.Names().Count != 0;

    internal void Walk(FieldPath path, SchemaSpecification schema, ObservedObject observed)
    {
        findings.Judge(DivergencePlace.BodyOf(part, path));
        Properties properties = schema.Structure.Members.Properties;
        var required = properties.Required().ToHashSet(StringComparer.Ordinal);
        IReadOnlyList<string> declared = properties.Names();
        foreach (string name in declared)
        {
            Property(path.Child(name), new DeclaredField(required.Contains(name), properties.Schema(name)!), observed);
        }

        if (!properties.Closed())
        {
            return;
        }

        var known = declared.ToHashSet(StringComparer.Ordinal);
        findings.Unnamed(observed.Beyond());
        foreach (string name in observed.Names().Where(name => !known.Contains(name)))
        {
            Undeclared(path.Child(name));
        }
    }

    private void Property(FieldPath path, DeclaredField declared, ObservedObject observed)
    {
        if (observed.Member(path.Last()) is { } value)
        {
            findings.Present(DivergencePlace.BodyField(part, path));
            Judge(path, declared, value);
            return;
        }

        if (declared.Required)
        {
            Found(path, DivergenceRule.RequiredFieldAbsent, FindingDetail.DeclaredAs(true, declared.Schema));
        }
    }

    private void Judge(FieldPath path, DeclaredField declared, ExampleValue value)
    {
        SchemaSpecification schema = declared.Schema;
        if (value.Json.StartsWith(ObjectOpening, StringComparison.Ordinal) && DeclaresObject(schema))
        {
            WalkChild(path, schema, value);
            return;
        }

        bool otherShape = schema.Type.IsObject() || (schema.Type.IsArray() && !value.Json.StartsWith(ArrayOpening, StringComparison.Ordinal));
        if (otherShape)
        {
            Valued(path, DivergenceRule.ValueOutsideType, declared, value);
            return;
        }

        if (schema.IsScalar() && FieldPartition.OutsideRule(schema, value) is { } rule)
        {
            Valued(path, rule, declared, value);
        }
    }

    private void WalkChild(FieldPath path, SchemaSpecification schema, ExampleValue value)
    {
        if (path.Names.Count < Deepest && ObservedObject.Read(value) is { } child)
        {
            Walk(path, schema, child);
        }
    }

    private void Undeclared(FieldPath path)
    {
        if (!ObservedName.Listable(path.Last()))
        {
            findings.Unnamed(1);
            return;
        }

        Found(path, DivergenceRule.FieldNotDeclared, FindingDetail.None());
    }

    private void Valued(FieldPath path, DivergenceRule rule, DeclaredField declared, ExampleValue value) =>
        Found(path, rule, FindingDetail.Valued(declared, NamedValue.Of(path.Text(), value)));

    private void Found(FieldPath path, DivergenceRule rule, FindingDetail detail) =>
        findings.Found(DivergenceKey.Of(part, DivergenceLocation.Body, path, rule), detail);
}
