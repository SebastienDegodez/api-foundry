namespace Foundry.Domain.Design;

/// <summary>
/// Writes a dispatch rule in plain words, one line per choice and the fallback last (#626 AC-06):
/// <c>when header Authorization is missing → "declared-error-401"</c>, <c>when body /amount is one of "0" → "…"</c>,
/// <c>otherwise → "nominal"</c>. Values and names are written as JSON strings.
/// </summary>
public static class DispatchDescriber
{
    private const string Arrow = " → ";

    public static IReadOnlyList<string> Describe(DispatchRule rule) =>
    [
        .. rule.Choices.Select(choice => "when " + choice.Condition.Accept(Conditions.Instance) + Arrow + JsonStrings.Quoted(choice.Example.Value)),
        "otherwise" + Arrow + JsonStrings.Quoted(rule.Otherwise.Value),
    ];

    private sealed class Conditions : IDispatchConditionVisitor<string>
    {
        internal static readonly Conditions Instance = new();

        public string OneOf(OneOfCondition condition) =>
            condition.Value.Accept(Values.Instance) + " is one of " + string.Join(", ", condition.Known.Texts.Select(JsonStrings.Quoted));

        public string Missing(MissingCondition condition) => condition.Value.Accept(Values.Instance) + " is missing";

        public string All(AllCondition condition) => string.Join(" and ", condition.Conditions.Select(each => each.Accept(this)));
    }

    private sealed class Values : IDispatchValueVisitor<string>
    {
        internal static readonly Values Instance = new();

        public string Body(BodyValue value) => value.Location.Length == 0 ? "body" : "body " + value.Location;

        public string Path(PathValue value) => "path " + value.Name;

        public string Query(QueryValue value) => "query " + value.Name;

        public string Header(HeaderValue value) => "header " + value.Name;
    }
}
