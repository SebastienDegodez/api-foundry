using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The fixes compiled before they are proposed (FR-505): those refused are taken away and the others compiled again, three times at most.</summary>
public sealed class FixTrialsTests
{
    private const string Text = "one(a);\ntwo(b);\nthree(c);\nfour(d);\n";
    private static readonly RepositoryPath File = new("src/Api.cs");

    [Fact]
    public async Task What_the_compiler_accepts_is_proposed_and_left_in_the_copy()
    {
        var (accepted, texts) = await TriedAsync([]);

        Assert.Equal(4, accepted.Count());
        Assert.Equal(["one(a, x);\ntwo(b, x);\nthree(c, x);\nfour(d, x);\n"], texts);
    }

    // The copy is as it was before each trial: only the fixes left are made in it.
    [Fact]
    public async Task What_it_refuses_is_taken_away_and_the_others_compiled_again()
    {
        var (accepted, texts) = await TriedAsync([1], [2]);

        Assert.Equal([3, 4], accepted.Where(fix => fix.IsProposed()).Select(fix => fix.Call.Line.Number));
        Assert.Equal(["one(a, x);\ntwo(b, x);\nthree(c, x);\nfour(d, x);\n", Text, "one(a);\ntwo(b, x);\nthree(c, x);\nfour(d, x);\n", Text, "one(a);\ntwo(b);\nthree(c, x);\nfour(d, x);\n"], texts);
    }

    [Fact]
    public async Task None_is_proposed_when_the_third_trial_still_refuses_one()
    {
        var (accepted, texts) = await TriedAsync([1], [2], [3]);

        Assert.Equal((0, 6, Text), (accepted.Count(), texts.Count, texts[^1]));
    }

    [Fact]
    public async Task Nothing_more_is_compiled_when_every_fix_is_refused()
    {
        var (accepted, texts) = await TriedAsync([1, 2, 3, 4]);

        Assert.Equal((0, 2), (accepted.Count(), texts.Count));
    }

    /// <summary>One fix a line, the lines refused at each trial, and each text written in the copy.</summary>
    private static async Task<(CallFixes Accepted, List<string> Texts)> TriedAsync(params int[][] refused)
    {
        var calls = Enumerable.Range(1, 4).Select(Call).ToList();
        var edits = calls.Select((call, rank) => new FoundEdit(new EditedCall(call.Line, call.Changes[0]), new CodeEdit(At("abcd"[rank]), ", x")));
        var fixes = CallFixes.Of(calls, new PublishedGuides(calls.Select(call => KeyValuePair.Create(call.Changes[0], new GuideCalls("call()", "call(x)")))),
            new FoundEdits(edits, new MissingFixes([], MissingFix.GuideNotApplicable)), new SourceFiles([new SourceFile(File, Text)]));
        var texts = new List<string>();
        var trials = new FixTrials((_, text) => texts.Add(text), trial => Task.FromResult(new CompilerRun(
            (refused.ElementAtOrDefault(trial) ?? []).Select(line => new CompilerFinding(new SourceLine(File, line), new CompilerWords("cannot convert", "x"))).ToValueList(), [])));
        return (await trials.AcceptedAsync(fixes, new CompilerRuns(new CompilerRun([], []), new CompilerRun([], [])), CompilerWarnings.None), texts);
    }

    private static CodeSpan At(char argument) => new(Text.IndexOf("(" + argument, StringComparison.Ordinal) + 2, Text.IndexOf("(" + argument, StringComparison.Ordinal) + 2);

    private static TouchedCall Call(int line) => new(new SourceLine(File, line), [new ClassifiedChange(
        new ChangedPlace(new MigratedOperation("orders.create", OperationAddress.Of("POST /orders")), new ChangedPart("request", ["body", "customerId"])),
        new ClassifiedFact(new ChangedFact("required", string.Empty), new ChangeRuling("added", "breaking")))]);
}
