using System.Collections;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The fixes of the calls a migration touches, one per call and in their order, first-class collection (FR-505). A fix is the
/// change a published guide describes made to the person's own lines: right, or absent. It is never made in part, one the
/// compiler refuses against the version aimed at is not proposed, and the line of a call told without fix is left as it is.
/// </summary>
public sealed class CallFixes : IEnumerable<CallFix>
{
    private readonly IReadOnlyList<CallFix> fixes;
    private readonly SourceFiles files;

    private CallFixes(IReadOnlyList<CallFix> fixes, SourceFiles files)
    {
        this.fixes = fixes;
        this.files = files;
    }

    /// <summary>The fixes of these calls: what the guides published make of them, but those that contradict one another.</summary>
    public static CallFixes Of(IEnumerable<TouchedCall> calls, PublishedGuides guides, FoundEdits found, SourceFiles files)
    {
        var fixes = calls.Select(call => new CallFix(call, Answer(call, guides, found, files))).ToList();
        return new CallFixes([.. fixes.Select(fix => fixes.Any(fix.Conflicts) ? fix.Refused() : fix)], files).Sparing();
    }

    /// <summary>How many fixes are proposed.</summary>
    public int Count() => Proposed().Count();

    /// <summary>The files the proposed fixes change, in the order of the calls.</summary>
    public IReadOnlyList<FixedFile> Files() =>
        [.. Proposed().Select(fix => fix.File).Distinct().Select(file => new FixedFile(files.At(file)!, files.At(file)!.With(EditsOf(file))))];

    /// <summary>The lines this fix changes, before and after, as they are written; none for a call without fix.</summary>
    public ChangedLines? LinesOf(CallFix fix) => fix.IsProposed() ? files.At(fix.File)!.LinesOf(fix.Answer.Edits, EditsOf(fix.File)) : null;

    /// <summary>
    /// Those the compiler accepts, once it read the code with all of them against the version aimed at (<paramref name="made"/>).
    /// Each place it refuses, and that it neither refused before the migration (<see cref="CompilerRuns.Before"/>) nor refuses in a
    /// line no fix changes (<see cref="CompilerRuns.After"/>), is blamed on the fixes of its line; else on those of its file; else
    /// on all. So is a project it no longer reads to the end. What a build that refuses warnings refuses is a fix's doing too, unless
    /// the compiler already warned of it (<paramref name="warned"/>).
    /// </summary>
    public CallFixes Accepted(CompilerRuns runs, CompilerWarnings warned, CompilerRun made)
    {
        var refused = made.Findings.Where(finding => !IsKnown(finding, runs) && !warned.Of(finding.Words.Message).Any(line => CameFrom(line, finding.Line))).SelectMany(BlamedFor).ToHashSet();
        var unread = made.Unread.Except(runs.After.Unread).Any();
        return new CallFixes([.. fixes.Select(fix => fix.IsProposed() && (unread || refused.Contains(fix)) ? fix.Refused() : fix)], files).Sparing();
    }

    /// <summary>The same calls, no fix proposed.</summary>
    public CallFixes Refused() => new([.. fixes.Select(fix => fix.IsProposed() ? fix.Refused() : fix)], files);

    public IEnumerator<CallFix> GetEnumerator() => fixes.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static FixAnswer Answer(TouchedCall call, PublishedGuides guides, FoundEdits found, SourceFiles files)
    {
        var published = call.Changes.Select(guides.Of).ToList();
        return (published.Contains(null), published.TrueForAll(guide => guide?.Transform() == true), files.At(call.Line.File), found.Of(call)) switch
        {
            (true, _, _, _) => FixAnswer.Without(MissingFix.NoPublishedGuide),
            (_, false, _, _) => FixAnswer.Without(MissingFix.GuideNotApplicable),
            (_, _, null, _) => FixAnswer.Without(MissingFix.FileNotChangeable),
            (_, _, _, null) => FixAnswer.Without(found.Missing.Of(call)),
            (_, _, _, { } edits) => FixAnswer.Fixed(edits),
        };
    }

    /// <summary>
    /// These without those that change the line of a call without fix, as the object it is in may be on several lines; each one
    /// refused leaves a line more to spare, hence as many rounds as there are calls.
    /// </summary>
    private CallFixes Sparing()
    {
        var spared = fixes.Where(fix => !fix.IsProposed()).Select(fix => fix.Call.Line).ToHashSet();
        var changing = Proposed().Select(fix => (fix.Call.Line, Changed: LinesChangedBy(fix))).ToList();
        for (var round = 0; round < fixes.Count; round++)
        {
            spared.UnionWith(changing.Where(fix => fix.Changed.Any(spared.Contains)).Select(fix => fix.Line).ToList());
        }
        return new CallFixes([.. fixes.Select(fix => fix.IsProposed() && spared.Contains(fix.Call.Line) ? fix.Refused() : fix)], files);
    }

    private List<SourceLine> LinesChangedBy(CallFix fix) => [.. files.At(fix.File)!.LinesChanged(fix.Answer.Edits).Select(number => new SourceLine(fix.File, number))];

    private IEnumerable<CallFix> Proposed() => fixes.Where(fix => fix.IsProposed());

    private CodeEdits EditsOf(RepositoryPath file) => new(Proposed().Where(fix => fix.File == file).SelectMany(fix => fix.Answer.Edits));

    /// <summary>Whether the compiler already said this of the line it came from, which no fix was to mend.</summary>
    private bool IsKnown(CompilerFinding finding, CompilerRuns runs) => runs.Before.Findings.Any(before => IsSame(before, finding))
        || runs.After.Findings.Any(after => IsSame(after, finding) && !Proposed().Any(fix => fix.Call.Line == after.Line));

    private bool IsSame(CompilerFinding read, CompilerFinding made) => read.Words == made.Words && CameFrom(read.Line, made.Line);

    /// <summary>Whether this line, once the fixes are made, came from that one; the same line in a file no fix changes.</summary>
    private bool CameFrom(SourceLine read, SourceLine made) =>
        read.File == made.File && Proposed().Any(fix => fix.File == made.File) ? files.At(made.File)!.CameFrom(read.Number, EditsOf(made.File), made.Number) : read == made;

    private IReadOnlyList<CallFix> BlamedFor(CompilerFinding refused)
    {
        var ofFile = Proposed().Where(fix => fix.File == refused.Line.File).ToList();
        var ofLine = ofFile.Where(fix => IsAt(fix, refused.Line)).ToList();
        return new[] { ofLine, ofFile }.FirstOrDefault(blamed => blamed.Count > 0) ?? [.. Proposed()];
    }

    /// <summary>Whether this line, once the fixes are made, came from the line of this call or from one its fix changes.</summary>
    private bool IsAt(CallFix fix, SourceLine made) => files.At(fix.File)!.Holds(fix.Call.Line.Number, fix.Answer.Edits, EditsOf(fix.File), made.Number);
}
