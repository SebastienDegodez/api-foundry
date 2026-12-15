using System.Text;

namespace Foundry.Domain.Design;

/// <summary>
/// Writes a dispatch rule as the JS dispatcher of Microcks (#626 AC-03, AC-04): the body of a function, one
/// <c>if (…) return "…";</c> per choice, in order, then always <c>return</c> the fallback. Every known value and every
/// name is written as a JSON string; a value of the request is compared as text (<c>String(…)</c>), and a value of the body
/// also as a number when the known text is a JSON number (<c>String(0.00)</c> is <c>"0"</c>). The helpers it needs
/// come first: the body read as JSON (else its raw text, none when the request sends none) with <c>at</c> for a JSON pointer, a header in either case (Microcks
/// answers an empty array for a missing one), a query parameter; a path parameter is <c>getURIParameter</c>.
/// </summary>
public static class JsEmitter
{
    private const string Kind = "JS";

    private const string BodyHelpers = """
        const at = (doc, pointer) => pointer.split('/').slice(1)
          .map((key) => key.replace(/~1/g, '/').replace(/~0/g, '~'))
          .reduce((node, key) => (node == null ? undefined : node[key]), doc);
        const raw = mockRequest.requestContent();
        let body;
        try { body = raw ? JSON.parse(raw) : undefined; } catch (e) { body = raw; }
        """;

    private const string HeaderHelper = """
        const header = (name) => {
          for (const key of [name, name.toLowerCase()]) {
            const values = mockRequest.getRequestHeader(key);
            if (values && values.length > 0) return values[0];
          }
          return undefined;
        };
        """;

    private const string QueryHelper = """
        const query = (name) => {
          const values = (mockRequest.getRequest().parameters || {})[name];
          return values && values.length > 0 ? values[0] : undefined;
        };
        """;

    public static MicrocksDispatcher Emit(DispatchRule rule)
    {
        var tests = rule.Choices
            .Select(choice => "if (" + choice.Condition.Accept(Conditions.Instance) + ") return " + JsonStrings.Quoted(choice.Example.Value) + ";")
            .Append("return " + JsonStrings.Quoted(rule.Otherwise.Value) + ";")
            .ToList();
        var script = new StringBuilder();
        Helper(script, tests, "at(body, ", BodyHelpers);
        Helper(script, tests, "header(", HeaderHelper);
        Helper(script, tests, "query(", QueryHelper);
        return new MicrocksDispatcher(Kind, script.Append(string.Join('\n', tests)).ToString());
    }

    private static void Helper(StringBuilder script, IEnumerable<string> tests, string use, string helper)
    {
        if (tests.Any(test => test.Contains(use, StringComparison.Ordinal)))
        {
            script.Append(helper).Append('\n');
        }
    }

    private sealed class Conditions : IDispatchConditionVisitor<string>
    {
        internal static readonly Conditions Instance = new();

        public string OneOf(OneOfCondition condition)
        {
            var value = condition.Value.Accept(Values.Instance);
            var texts = "[" + string.Join(", ", condition.Known.Texts.Select(JsonStrings.Quoted)) + "].includes(String(" + value + "))";
            var numbers = condition.Value is BodyValue ? condition.Known.Texts.Where(JsonNumbers.IsNumber).ToList() : [];
            return numbers.Count == 0 ? texts : texts + " || [" + string.Join(", ", numbers) + "].includes(" + value + ")";
        }

        public string Missing(MissingCondition condition) => condition.Value.Accept(Values.Instance) + " === undefined";

        public string All(AllCondition condition) => string.Join(" && ", condition.Conditions.Select(each => "(" + each.Accept(this) + ")"));
    }

    private sealed class Values : IDispatchValueVisitor<string>
    {
        internal static readonly Values Instance = new();

        public string Body(BodyValue value) => "at(body, " + JsonStrings.Quoted(value.Location) + ")";

        public string Path(PathValue value) => "mockRequest.getURIParameter(" + JsonStrings.Quoted(value.Name) + ")";

        public string Query(QueryValue value) => "query(" + JsonStrings.Quoted(value.Name) + ")";

        public string Header(HeaderValue value) => "header(" + JsonStrings.Quoted(value.Name) + ")";
    }
}
