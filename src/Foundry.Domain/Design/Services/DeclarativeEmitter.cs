using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// Writes a dispatch rule as a declarative dispatcher of Microcks when a single criterion decides it, so that it reads in
/// review (#626 AC-03): every choice tests one value, the same one, against one known text. On a path parameter it is
/// <c>FALLBACK</c> over <c>URI_PARTS</c>, on a query parameter <c>FALLBACK</c> over <c>URI_PARAMS</c> (Microcks serves the
/// example whose own request holds the value, the fallback otherwise), on a value of the body <c>JSON_BODY</c> with
/// <c>equals</c>, unless a case is a number Jackson reads back as another text (<c>0.00</c> as <c>0.0</c>). None otherwise:
/// a header, a missing value, several values, several criteria or such a number need the JS dispatcher.
/// </summary>
public static class DeclarativeEmitter
{
    private const string Fallback = "FALLBACK";
    private const string JsonBody = "JSON_BODY";
    private const string DefaultCase = "default";

    public static MicrocksDispatcher? Emit(DispatchRule rule)
    {
        var tested = rule.Choices.Select(choice => choice.Condition as OneOfCondition).ToList();
        var single = tested.Count > 0 && tested.All(condition => condition is { Known.Texts.Count: 1 } && condition.Value.Equals(tested[0]!.Value));
        var cases = single ? tested.Select(condition => condition!.Known.Texts[0]).ToList() : [];
        return single && cases.Distinct(StringComparer.Ordinal).Count() == cases.Count && !cases.Contains(DefaultCase)
            ? tested[0]!.Value.Accept(new Criterion(rule, cases))
            : null;
    }

    private sealed class Criterion(DispatchRule rule, IReadOnlyList<string> cases) : IDispatchValueVisitor<MicrocksDispatcher?>
    {
        public MicrocksDispatcher? Body(BodyValue value) =>
            value.Location.Length == 0 || !cases.All(JsonNumbers.ReadBackAsWritten)
                ? null
                : new MicrocksDispatcher(JsonBody, string.Create(CultureInfo.InvariantCulture,
                    $"{{\"exp\": {JsonStrings.Quoted(value.Location)}, \"operator\": \"equals\", \"cases\": {{{Cases()}, \"default\": {JsonStrings.Quoted(rule.Otherwise.Value)}}}}}"));

        public MicrocksDispatcher? Path(PathValue value) => Fallback("URI_PARTS", value.Name);

        public MicrocksDispatcher? Query(QueryValue value) => Fallback("URI_PARAMS", value.Name);

        public MicrocksDispatcher? Header(HeaderValue value) => null;

        private MicrocksDispatcher Fallback(string dispatcher, string name) =>
            new(DeclarativeEmitter.Fallback, string.Create(CultureInfo.InvariantCulture,
                $"{{\"dispatcher\": \"{dispatcher}\", \"dispatcherRules\": {JsonStrings.Quoted(name)}, \"fallback\": {JsonStrings.Quoted(rule.Otherwise.Value)}}}"));

        private string Cases() =>
            string.Join(", ", cases.Zip(rule.Choices, (known, choice) => JsonStrings.Quoted(known) + ": " + JsonStrings.Quoted(choice.Example.Value)));
    }
}
