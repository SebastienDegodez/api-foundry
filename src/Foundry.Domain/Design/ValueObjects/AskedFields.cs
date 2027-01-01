using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The fields a query asks for at one place of its answer, in its order: none where the answer is a scalar.</summary>
public sealed record AskedFields(ValueList<AnswerField> Fields)
{
    /// <summary>The lists within lists that are followed: an answer is untrusted, and no schema nests more.</summary>
    internal const int DeepestList = 8;

    private const string Nothing = "null";

    private static readonly ExampleValue Missing = new("{}");

    /// <summary>The fields as GraphQL writes them (<c>{ number policy { holder } }</c>); empty for none.</summary>
    internal string Text() => Fields.Count == 0 ? string.Empty
        : "{ " + string.Join(' ', Fields.Select(field => field.Within.Text() is { Length: > 0 } within ? field.Name + " " + within : field.Name)) + " }";

    /// <summary>The answer with the fields asked alone, at any depth: what a server adds is not what the client reads.</summary>
    internal ExampleValue Of(ExampleValue answer) => Fields.Count == 0 ? answer : Within(answer, 0);

    /// <summary>Whether this answer owes the field at that place: the query asks for it, and no object on the way is <c>null</c>.</summary>
    internal bool Asks(FieldPath path, ExampleValue answer) => answer.Json != Nothing && (path.IsRoot()
        || Fields.FirstOrDefault(field => field.Name == path.Head()) is { } asked
        && asked.Within.Asks(path.Tail(), JsonText.Members(answer)?.GetValueOrDefault(asked.Name) ?? Missing));

    private ExampleValue Within(ExampleValue answer, int lists)
    {
        if (lists < DeepestList && JsonText.Elements(answer) is { } elements)
        {
            return new ExampleValue("[" + string.Join(',', elements.Select(element => Within(element, lists + 1).Json)) + "]");
        }

        return JsonText.Members(answer) is { } members
            ? new ExampleValue("{" + string.Join(',', Fields.Where(field => members.ContainsKey(field.Name))
                .Select(field => JsonText.Quoted(field.Name) + ":" + field.Within.Of(members[field.Name]).Json)) + "}")
            : answer;
    }
}
