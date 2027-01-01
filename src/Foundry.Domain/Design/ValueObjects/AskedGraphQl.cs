using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the text of a query asks (E2.3), its variables given: the root type it starts from (<c>Query</c>, <c>Mutation</c>) and what it selects there.</summary>
public sealed record AskedGraphQl(string Root, AskedSelection Selection);

/// <summary>A field a query asks for, and what it selects within it: nothing for a scalar.</summary>
public sealed record SelectedField(AnsweredField Field, AskedSelection Within)
{
    /// <summary>Its name in the schema.</summary>
    internal string Name() => Field.Called.Name;

    /// <summary>Whether the schema allows it where that type is expected: the type of a field it has, and something asked of an object alone.</summary>
    internal bool Fits(string? type, AnswerTypes types) => type is not null && types.IsObject(type) != Within.IsEmpty() && Within.Fits(type, types);

    /// <summary>A path of the answer, from this field, under the names of the schema: as far as the call asked for what it names.</summary>
    internal IReadOnlyList<ExampleValue> Named(IReadOnlyList<ExampleValue> path) => path is [var first, ..] && first.IsText() && first.Text() == Field.Alias
        ? [new ExampleValue(JsonText.Quoted(Name())), .. Within.Named([.. path.Skip(1)])]
        : [];

    internal bool TakesArguments() => Field.Called.Arguments.Count > 0;

    /// <summary>The field that gives the type of an object.</summary>
    internal static SelectedField TypeName => new(new AnsweredField(AnswerTypes.TypeName, new CalledField(AnswerTypes.TypeName, [])), new AskedSelection([], []));
}

/// <summary>A field called, and the name its answer has: its alias, else its own.</summary>
public sealed record AnsweredField(string Alias, CalledField Called);

/// <summary>A field of the schema and the arguments given to it.</summary>
public sealed record CalledField(string Name, ValueList<AskedArgument> Arguments);

/// <summary>An argument and its value, whether the query writes it or takes it from a variable.</summary>
public sealed record AskedArgument(string Name, ExampleValue Value);

/// <summary>What a query selects on the objects of one type; of any type when it names none.</summary>
public sealed record AskedFragment(string? On, AskedSelection Within);

/// <summary>A call of GraphQL observed in traffic: what its query asks, and the exchange that carried it.</summary>
public sealed record ObservedGraphQl(AskedGraphQl Asked, GraphQlRequest Request);
