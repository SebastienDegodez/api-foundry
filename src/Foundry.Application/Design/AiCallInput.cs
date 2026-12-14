namespace Foundry.Application.Design;

/// <summary>
/// The input of an AI call as its journal keeps it (§11 Audit): one line per gap asked,
/// <c>&lt;operation&gt; &lt;path&gt; (&lt;field name&gt;)</c>, at most <see cref="Lines"/> lines then <c>… and &lt;n&gt; more</c>,
/// at most <see cref="Longest"/> characters. Only what locates a gap, never a value nor its schema.
/// </summary>
internal static class AiCallInput
{
    internal const int Lines = 20;
    internal const int Longest = 2000;

    internal static string Of(IReadOnlyList<AskedField> asked)
    {
        var lines = string.Join('\n', asked.Take(Lines).Select(field => field.Operation + " " + field.Path + " (" + field.Name + ")"));
        return Bounded(lines + More(asked.Count));
    }

    private static string More(int asked) => asked <= Lines ? "" : "\n… and " + (asked - Lines) + " more";

    private static string Bounded(string input) => input.Length <= Longest ? input : input[..(Longest - 1)] + "…";
}
