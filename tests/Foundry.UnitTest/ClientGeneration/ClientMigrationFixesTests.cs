using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The rules of the fixes of a migration (FR-505): made whole or not at all, shown as they are written, and only those the compiler accepts.</summary>
public sealed class ClientMigrationFixesTests
{
    private const string Text = "one(a);\ntwo(b);\nthree(c);\nfour(d);\n";
    private static readonly RepositoryPath File = new("src/Api.cs");
    private static readonly GuideCalls Guide = new("call()", "call(x)");

    [Theory]
    [InlineData("call()", "call(x)", true)]
    [InlineData("call()", "call()", false)]
    [InlineData("call()", "", false)]
    [InlineData("", "call(x)", false)]
    public void A_guide_describes_a_transformation_when_it_has_two_calls_that_differ(string before, string after, bool transforms) =>
        Assert.Equal(transforms, new GuideCalls(before, after).Transform());

    [Fact]
    public void A_guide_out_of_all_proportion_describes_none()
    {
        Assert.True(new GuideCalls("a", new string('b', GuideCalls.Longest)).Transform());
        Assert.False(new GuideCalls("a", new string('b', GuideCalls.Longest + 1)).Transform());
    }

    [Fact]
    public void A_fix_shows_the_lines_it_changes_and_the_file_once_it_is_made()
    {
        var fixes = Fixes(Text, (2, Insert("(b", ", x")), (4, Insert("(d", ", x")));

        Assert.Equal(2, fixes.Count());
        Assert.Equal(["-two(b);+two(b, x);", "-four(d);+four(d, x);"], Shown(fixes));
        var file = Assert.Single(fixes.Files());
        Assert.Equal((Text, "one(a);\ntwo(b, x);\nthree(c);\nfour(d, x);\n"), (file.Read.Text, file.Text));
    }

    [Theory]
    [InlineData("a(\r\n  b);\r\n", "\r\n  b", ",\r\n  x", "-  b);+  b,+  x);")]
    [InlineData("a(\n  b,\n  c);\n", "b,", "", "-  b,+  ")]
    [InlineData("a(b)", "b", ", x", "-a(b)+a(b, x)")]
    public void Lines_added_or_removed_are_shown_whole_without_their_end(string text, string after, string added, string shown)
    {
        var place = text.IndexOf(after, StringComparison.Ordinal) + after.Length;
        var edit = added.Length > 0 ? new CodeEdit(new CodeSpan(place, place), added) : new CodeEdit(new CodeSpan(place - after.Length, place), added);

        Assert.Equal(shown, Assert.Single(Shown(Fixes(text, (1, edit)))));
    }

    [Fact]
    public void A_whole_line_removed_has_nothing_after()
    {
        var start = Text.IndexOf("two", StringComparison.Ordinal);

        Assert.Equal(["-two(b);"], Shown(Fixes(Text, (2, new CodeEdit(new CodeSpan(start, start + 8), string.Empty)))));
    }

    // What is shown is what is written: the line holds both.
    [Fact]
    public void Two_fixes_of_one_line_are_shown_together()
    {
        var fixes = Fixes("f(a); g(b);\nh();\n", (1, Insert("f(a); g(b", ", y", "f(a); g(b);\nh();\n")), (2, Insert("f(a", ", x", "f(a); g(b);\nh();\n")));

        Assert.All(Shown(fixes), shown => Assert.Equal("-f(a); g(b);+f(a, x); g(b, y);", shown));
    }

    [Fact]
    public void Two_fixes_that_contradict_each_other_are_both_refused()
    {
        var fixes = Fixes(Text, (1, Insert("one(", "x")), (2, Insert("one(", "y")), (3, Insert("three(", "z")));

        Assert.Equal([MissingFix.GuideNotApplicable, MissingFix.GuideNotApplicable, MissingFix.None], fixes.Select(fix => fix.Answer.Missing));
    }

    // A line told without fix stays as it is: the object it is in is fixed on its other lines, or not at all.
    [Theory]
    [InlineData("(b", ", x", 1)]
    [InlineData("three(", "z", 0)]
    [InlineData("three(c);", " // x", 0)]
    [InlineData("three(c);", "\nx();", 1)]
    [InlineData("two(b);\n", "x();\n", 1)]
    [InlineData("two(b);\n", "x(); ", 0)]
    public void A_fix_never_changes_the_line_of_a_call_without_one(string after, string added, int proposed)
    {
        var (fixable, unpublished) = (Call(2), Call(3, "rank"));
        var found = new FoundEdits([new(new(fixable.Line, fixable.Changes[0]), Insert(after, added))], Otherwise(MissingFix.GuideNotApplicable));

        var fixes = CallFixes.Of([fixable, unpublished], Published(fixable), found, Files(Text));

        Assert.Equal([proposed > 0 ? MissingFix.None : MissingFix.GuideNotApplicable, MissingFix.NoPublishedGuide], fixes.Select(fix => fix.Answer.Missing));
        Assert.Equal(proposed, fixes.Count());
    }

    [Fact]
    public void A_line_without_fix_is_not_taken_away_with_those_around_it()
    {
        var (fixable, unpublished) = (Call(2), Call(3, "rank"));
        var whole = new CodeEdit(new CodeSpan(Text.IndexOf("two", StringComparison.Ordinal), Text.IndexOf("four", StringComparison.Ordinal)), string.Empty);

        Assert.Equal(0, CallFixes.Of([fixable, unpublished], Published(fixable), new FoundEdits([new(new(fixable.Line, fixable.Changes[0]), whole)], Otherwise(MissingFix.GuideNotApplicable)), Files(Text)).Count());
    }

    [Fact]
    public void A_line_without_fix_in_another_file_stops_none()
    {
        var (fixable, elsewhere) = (Call(2), Call(2, "rank") with { Line = new SourceLine(new RepositoryPath("src/Other.cs"), 2) });

        Assert.Equal(1, CallFixes.Of([fixable, elsewhere], Published(fixable), new FoundEdits([new(new(fixable.Line, fixable.Changes[0]), Insert("(b", ", x"))], Otherwise(MissingFix.GuideNotApplicable)), Files(Text)).Count());
    }

    // The first is refused for the line of the second, then the third for the line of the first.
    [Fact]
    public void A_fix_refused_so_leaves_its_own_line_as_it_is_too()
    {
        var (first, unpublished, third) = (Call(1), Call(2, "rank"), Call(3));
        CodeEdit around = new(new CodeSpan(4, Text.IndexOf("b)", StringComparison.Ordinal)), "x"), above = Insert("one", "y");

        var fixes = CallFixes.Of([third, first, unpublished], Published(first), new FoundEdits([new(new(first.Line, first.Changes[0]), around), new(new(third.Line, third.Changes[0]), above)], Otherwise(MissingFix.GuideNotApplicable)), Files(Text));

        Assert.Equal(0, fixes.Count());
    }

    // The compiler refuses the second: the first, which changes its line too, goes with it.
    [Fact]
    public void A_fix_the_compiler_refuses_takes_away_those_that_change_its_line()
    {
        var fixes = Fixes(Text, (1, Insert("(b", ", x")), (2, Insert("(d", ", x")), (3, Insert("(c", ", x")));

        Assert.Equal(3, fixes.Count());
        Assert.Equal([3], fixes.Accepted(Runs(), CompilerWarnings.None, Run(Refusal(4, "cannot convert"))).Where(fix => fix.IsProposed()).Select(fix => fix.Call.Line.Number));
    }

    [Fact]
    public void An_edit_beside_another_is_not_in_its_way()
    {
        var removed = new CodeEdit(new CodeSpan(4, 5), string.Empty);

        Assert.StartsWith("one(x);", Assert.Single(Fixes(Text, (1, removed), (2, Insert("one(", "x"))).Files()).Text, StringComparison.Ordinal);
        Assert.Equal(2, Fixes(Text, (1, removed), (2, Insert("one(a", "x"))).Count());
        Assert.Equal(0, Fixes(Text, (1, removed), (2, new CodeEdit(new CodeSpan(3, 6), string.Empty))).Count());
        Assert.Equal(1, Assert.Single(Fixes(Text, (1, removed), (2, removed)).Files()).Text.Split("one();").Length - 1);
    }

    [Fact]
    public void Edits_of_one_call_that_contradict_each_other_are_no_fix()
    {
        var call = Call(1);
        var found = new FoundEdits([new(new(call.Line, call.Changes[0]), Insert("one(", "x")), new(new(call.Line, call.Changes[0]), Insert("one(", "y"))], Otherwise(MissingFix.GuideNotApplicable));

        Assert.Equal(MissingFix.GuideNotApplicable, Assert.Single(CallFixes.Of([call], Published(call), found, Files(Text))).Answer.Missing);
    }

    [Theory]
    [InlineData(MissingFix.GuideNotApplicable)]
    [InlineData(MissingFix.NotLookedFor)]
    public void A_call_without_an_edit_says_why(MissingFix missing)
    {
        var call = Call(1);

        var fix = Assert.Single(CallFixes.Of([call], Published(call), new FoundEdits([], Otherwise(missing)), Files(Text)));

        Assert.Equal((missing, false), (fix.Answer.Missing, fix.IsProposed()));
    }

    [Fact]
    public void A_call_with_nothing_of_the_name_of_the_field_says_so_and_the_others_do_not()
    {
        var (call, other) = (Call(1), Call(2));

        var fixes = CallFixes.Of([call, other], Published(call), new FoundEdits([], new MissingFixes([new EditedCall(call.Line, call.Changes[0])], MissingFix.GuideNotApplicable)), Files(Text));

        Assert.Equal([MissingFix.NoValueOfItsName, MissingFix.GuideNotApplicable], fixes.Select(fix => fix.Answer.Missing));
    }

    // An edit on several lines brings its own, and those another edit made in them brings in its turn, before or after.
    [Fact]
    public void The_lines_shown_hold_each_edit_that_reaches_them_whole()
    {
        const string text = "a(\n  b);c(\n  d);e(\n  f);\n";
        CodeEdit Joined(string word) => new(new CodeSpan(text.IndexOf(word, StringComparison.Ordinal) - 3, text.IndexOf(word, StringComparison.Ordinal)), string.Empty);

        Assert.All(Shown(Fixes(text, (1, Joined("b")), (2, Joined("d")), (3, Joined("f")))), shown => Assert.Equal("-a(-  b);c(-  d);e(-  f);+a(b);c(d);e(f);", shown));
    }

    // A project whose build refuses warnings: one the fix causes is a refusal, one the code already had is not.
    [Fact]
    public void A_warning_the_build_refuses_is_blamed_on_a_fix_when_it_was_not_there()
    {
        var fixes = Fixes(Text, (2, Insert("(b", ",\n  x")));
        var made = Run(Refusal(5, "x is never used"));

        Assert.Equal(0, fixes.Accepted(Runs(), CompilerWarnings.None, made).Count());
        Assert.Equal(0, fixes.Accepted(Runs(), new CompilerWarnings([Refusal(3, "x is never used"), Refusal(4, "y is never used"), Refusal(4, "x is never used", "src/Other.cs")]), made).Count());
        Assert.Equal(1, fixes.Accepted(Runs(), new CompilerWarnings([Refusal(4, "x is never used")]), made).Count());
    }

    // The compiler reads the code with the fixes: its lines are those of that text, which has one more after the first fix.
    [Theory]
    [InlineData(2, new[] { 2 })]
    [InlineData(3, new[] { 2 })]
    [InlineData(5, new[] { 4 })]
    [InlineData(4, new[] { 2, 4 })]
    public void A_line_the_compiler_refuses_is_blamed_on_its_fix_else_on_those_of_the_file(int line, int[] refused)
    {
        var fixes = Fixes(Text, (2, Insert("(b", ",\n  x")), (4, Insert("(d", ", x")));

        var accepted = fixes.Accepted(Runs(Refusal(2, "missing"), Refusal(4, "missing")), CompilerWarnings.None, Run(Refusal(line, "cannot convert")));

        Assert.Equal(refused, accepted.Where(fix => !fix.IsProposed()).Select(fix => fix.Call.Line.Number));
    }

    [Fact]
    public void A_refusal_in_a_file_no_fix_changes_is_blamed_on_all() =>
        Assert.Equal(0, Fixes(Text, (2, Insert("(b", ", x")), (4, Insert("(d", ", x"))).Accepted(Runs(), CompilerWarnings.None, Run(Refusal(1, "gone", "src/Other.cs"))).Count());

    [Fact]
    public void What_the_compiler_already_refused_is_not_blamed_on_a_fix()
    {
        var fixes = Fixes(Text, (2, Insert("(b", ",\n  x")));
        var runs = new CompilerRuns(Run(Refusal(3, "old")), Run(Refusal(2, "missing"), Refusal(4, "other call"), Refusal(7, "elsewhere", "src/Other.cs")));

        Assert.Equal(1, fixes.Accepted(runs, CompilerWarnings.None, Run(Refusal(4, "old"), Refusal(5, "other call"), Refusal(7, "elsewhere", "src/Other.cs"))).Count());
        Assert.Equal(0, fixes.Accepted(runs, CompilerWarnings.None, Run(Refusal(8, "elsewhere", "src/Other.cs"))).Count());
    }

    [Fact]
    public void A_fix_that_leaves_its_call_refused_is_refused() =>
        Assert.Equal(0, Fixes(Text, (2, Insert("(b", ", x"))).Accepted(Runs(Refusal(2, "missing")), CompilerWarnings.None, Run(Refusal(2, "missing"))).Count());

    [Fact]
    public void A_project_no_longer_read_to_the_end_refuses_them_all()
    {
        var fixes = Fixes(Text, (2, Insert("(b", ", x")));
        ValueList<UnreadPlace> unread = [UnreadPlace.Whole(new RepositoryPath("App.csproj"))];
        CompilerRun cut = new([], unread), whole = new([], []);

        Assert.Equal(0, fixes.Accepted(new CompilerRuns(whole, whole), CompilerWarnings.None, cut).Count());
        Assert.Equal(1, fixes.Accepted(new CompilerRuns(whole, cut), CompilerWarnings.None, cut).Count());
        Assert.Equal(0, fixes.Refused().Count());
    }

    private static MissingFixes Otherwise(MissingFix missing) => new([], missing);

    private static CallFixes Fixes(string text, params (int Line, CodeEdit Edit)[] edits)
    {
        var calls = edits.Select(edit => Call(edit.Line)).ToList();
        return CallFixes.Of(calls, Published([.. calls]), new FoundEdits(calls.Zip(edits, (call, edit) => new FoundEdit(new EditedCall(call.Line, call.Changes[0]), edit.Edit)), Otherwise(MissingFix.GuideNotApplicable)), Files(text));
    }

    /// <summary>The lines each fix shows, as a diff on one line.</summary>
    private static List<string> Shown(CallFixes fixes) =>
        [.. fixes.Select(fix => fixes.LinesOf(fix)!).Select(lines => string.Concat(lines.Before.Select(line => "-" + line).Concat(lines.After.Select(line => "+" + line))))];

    private static PublishedGuides Published(params TouchedCall[] calls) => new(calls.Select(call => KeyValuePair.Create(call.Changes[0], Guide)));

    private static SourceFiles Files(string text) => new([new SourceFile(File, text)]);

    private static CodeEdit Insert(string after, string text, string code = Text)
    {
        var place = code.IndexOf(after, StringComparison.Ordinal) + after.Length;
        return new CodeEdit(new CodeSpan(place, place), text);
    }

    private static TouchedCall Call(int line, string field = "customerId") => new(new SourceLine(File, line), [new ClassifiedChange(
        new ChangedPlace(new MigratedOperation("orders.create", OperationAddress.Of("POST /orders")), new ChangedPart("request", ["body", field])),
        new ClassifiedFact(new ChangedFact("required", string.Empty), new ChangeRuling("added", "breaking")))]);

    private static CompilerFinding Refusal(int line, string message, string file = "src/Api.cs") => new(new SourceLine(new RepositoryPath(file), line), new CompilerWords(message, "x"));

    private static CompilerRun Run(params CompilerFinding[] findings) => new(findings.ToValueList(), []);

    private static CompilerRuns Runs(params CompilerFinding[] after) => new(Run(), Run(after));
}
