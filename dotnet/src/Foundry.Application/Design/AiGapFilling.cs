using System.Text.RegularExpressions;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Design;

/// <summary>
/// Rank 6 of PRD §9 (E4.5): a team space that allows no AI, or names a provider the instance does not enable for it,
/// gets the design of ranks 1 to 5, and no AI engine is asked. One whose provider is enabled for it gets a first design
/// that notes its gaps (<see cref="ValueGaps"/>); when there is one, the engine of that provider is asked once about the
/// gaps only (their operation, path, name and schema, never a value), the call is kept in the team space's journal with
/// its input, skill, score and model version (§11 Audit), and the examples are designed again with its answers the schema
/// accepts. An engine that answers nothing leaves the first design, the one without AI, and its call a score of zero. A
/// call the journal cannot keep is not used either: no AI value without its trace, and the generation still completes
/// without AI.
/// <para>
/// Once a design has a gap, the skills and agents of the company and of the team space are read
/// (<see cref="RetrieveTeamSkillsUseCase"/>, E4.1) and sent with the gaps; a malformed one is left out, logged with its
/// file and reason. An answer naming one of the skills sent gives its value the origin
/// <c>ai &lt;provider&gt; &lt;model&gt; skill &lt;name&gt;@&lt;commit&gt;</c>; a name it was not sent is ignored. The
/// journal names the skills sent (<see cref="AiCallSkills"/>).
/// </para>
/// <para>
/// An AI output is written once and regenerated only on request (E1.7): the answers of a journaled call are kept per team
/// space, provider and API (<see cref="IAiOutputsGateway"/>), by operation with the print of what it was asked. The next
/// generation takes them again for every operation asked the same, with the same model and skills
/// (<see cref="AskedWith"/>), without calling the engine; only the operations never answered, or whose gaps changed since,
/// are asked, and the journal keeps that call with its reason. A person who asks for the AI again
/// (<see cref="AiRegeneration.Requested"/>) gets every gap asked, its answers replacing the written ones, the call
/// journaled as a requested regeneration. Outputs that cannot be read count as none; a failure to keep them is logged and
/// leaves the generation as it is.
/// </para>
/// </summary>
internal sealed partial class AiGapFilling(
    RetrieveAiChoiceUseCase retrieveChoice,
    IAiEngineGateway engine,
    IAiUsageJournalGateway journal,
    RetrieveTeamSkillsUseCase retrieveSkills,
    IAiOutputsGateway outputs,
    IGapFillingLog log)
{
    /// <summary>What no written output was asked with: the score counts the answers just given.</summary>
    private static readonly AskedWith Nothing = new("", []);

    internal ExampleDesign Design(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration)
    {
        var enabled = retrieveChoice.Retrieve(teamSpaceId).Provider is { } provider
            ? engine.Enabled().FirstOrDefault(candidate => candidate.Serves(provider, teamSpaceId))
            : null;
        return enabled is null
            ? designer.Design(contract, resolution)
            : Filled(new Asking(teamSpaceId, enabled, regeneration), designer, contract, resolution);
    }

    /// <summary>
    /// A skill as the AI reads it: its name, description and instructions, so that only a change to what it says asks the
    /// AI again, never a commit that left it as it was, and an edit is seen even where the folder has no commit.
    /// </summary>
    internal static string Sent(TeamSkill skill) => skill.Name.Value + '\u0000' + skill.Description + '\u0000' + skill.Instructions;

    /// <summary>The text for one log line: a control character or a Unicode line or paragraph separator becomes <c>?</c>.</summary>
    internal static string Printable(string text) => Unprintable().Replace(text, "?");

    [GeneratedRegex("[\\x00-\\x1F\\x7F\\u0080-\\u009F\\u2028\\u2029]")]
    private static partial Regex Unprintable();

    private static List<GapAnswer?> Answers(EnabledEngine enabled, AiAnswer given, TeamSkills skills) =>
        [.. Enumerable.Range(0, given.Values.Count).Select(index => given.Values[index] is { } json ? new GapAnswer(json, OriginOf(enabled, given, skills, index)) : null)];

    /// <summary>The skill an answer names when it is one of those sent, the provider and model alone otherwise.</summary>
    private static ValueOrigin OriginOf(EnabledEngine enabled, AiAnswer given, TeamSkills skills, int index) =>
        given.SkillAt(index) is { } name && skills.Cited(name) is { } cited
            ? ValueOrigin.SuggestedBy(enabled.Provider, given.Model, cited.Citation())
            : ValueOrigin.SuggestedBy(enabled.Provider, given.Model);

    private static AskedSkill AskedSkillOf(TeamSkill skill) => new(skill.Name.Value, skill.Description, skill.Instructions);

    private static AskedField AskedFieldOf(ValueField gap) => new(gap.Operation.Value, gap.Path.Text, gap.Name, gap.Schema.Description());

    private ExampleDesign Filled(Asking asking, ExampleDesigner designer, RestContract contract, ValueResolution resolution)
    {
        var gaps = new ValueGaps();
        var first = designer.Design(contract, resolution.With(gaps));
        if (gaps.Fields().Count == 0)
        {
            return first;
        }
        var api = contract.Api;
        var skills = SkillsOf(asking.TeamSpaceId);
        var askedWith = new AskedWith(asking.Enabled.Model, [.. skills.Skills.Select(Sent)]);
        var written = WrittenOf(asking, api);
        var asked = asking.Regeneration == AiRegeneration.Requested ? gaps.Fields() : written.Unwritten(gaps.Fields(), askedWith);
        IReadOnlyList<GapAnswer?> given = [];
        if (asked.Count != 0)
        {
            var answered = Asked(asking, skills, gaps, asked);
            if (answered is not null)
            {
                Write(asking, api, current => current.With(asked, askedWith, answered));
            }
            given = answered ?? [];
        }
        var answers = written.Answers(gaps.Fields(), askedWith, asked, given);
        return designer.Design(contract, resolution.With(gaps.Filled(answers)));
    }

    /// <summary>
    /// The engine's answers about the gaps asked, in their order, once its call is journaled; none when it answered
    /// nothing or its call could not be journaled.
    /// </summary>
    private List<GapAnswer?>? Asked(Asking asking, TeamSkills skills, ValueGaps gaps, IReadOnlyList<ValueField> asked)
    {
        var enabled = asking.Enabled;
        var fields = new ValueList<AskedField>(asked.Select(AskedFieldOf));
        var answer = engine.Fill(new AiQuestion(enabled.Provider, fields, [.. skills.Skills.Select(AskedSkillOf)]));
        var given = answer is null ? null : Answers(enabled, answer, skills);
        var score = given is null
            ? new AiScore(0, asked.Count)
            : new AiScore(gaps.ScoreOf(gaps.Filled(WrittenAiOutputs.None().Answers(gaps.Fields(), Nothing, asked, given))).Accepted, asked.Count);
        var kept = journal.Record(
            asking.TeamSpaceId,
            new AiCalled(enabled.Provider, answer?.Model ?? enabled.Model, AiCallSkills.Of(skills), AiCallInput.Of(fields), score, asking.Reason()));
        if (kept)
        {
            return given;
        }
        log.CallNotJournaled(asking.TeamSpaceId);
        return null;
    }

    private WrittenAiOutputs WrittenOf(Asking asking, ApiIdentity api)
    {
        try
        {
            return outputs.Written(asking.TeamSpaceId, asking.Enabled.Provider, api);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        {
            log.OutputsNotReadable(asking.TeamSpaceId, unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }

    private void Write(Asking asking, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change)
    {
        try
        {
            outputs.Update(asking.TeamSpaceId, asking.Enabled.Provider, api, change);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            log.OutputsNotKept(asking.TeamSpaceId, failed.GetType().Name);
        }
    }

    /// <summary>
    /// The team space's skills, each refused one logged with its file, its control characters written <c>?</c> so that a
    /// file name never forges a log line, and its reason, never its content.
    /// </summary>
    private TeamSkills SkillsOf(TeamSpaceId teamSpaceId)
    {
        var skills = retrieveSkills.Retrieve(teamSpaceId);
        foreach (var refusal in skills.Refusals)
        {
            log.SkillLeftOut(teamSpaceId, Printable(refusal.Place.File), refusal.Defect.Reason);
        }
        return skills;
    }

    /// <summary>Who asks which engine, and whether a person asked for the AI again.</summary>
    private sealed record Asking(TeamSpaceId TeamSpaceId, EnabledEngine Enabled, AiRegeneration Regeneration)
    {
        internal AiCallReason Reason() => Regeneration == AiRegeneration.Requested ? AiCallReason.RequestedRegeneration : AiCallReason.UnwrittenGaps;
    }
}
