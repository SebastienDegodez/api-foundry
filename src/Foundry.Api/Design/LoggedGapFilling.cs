using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Design;

/// <summary>
/// The log of the AI gap filling in the HTTP host (the Java <c>System.Logger</c> of <c>AiGapFilling</c>): the team space, the
/// file and the reason are structured arguments of the log entry, never concatenated into its message. The file arrives with
/// its control characters already written <c>?</c> by the use case.
/// </summary>
internal sealed partial class LoggedGapFilling(ILogger<LoggedGapFilling> logger) : IGapFillingLog
{
    public void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason) => LogSkillLeftOut(logger, teamSpaceId.Value, file, reason);

    public void CallNotJournaled(TeamSpaceId teamSpaceId) => LogCallNotJournaled(logger, teamSpaceId.Value);

    public void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure) => LogOutputsNotReadable(logger, teamSpaceId.Value, failure);

    public void OutputsNotKept(TeamSpaceId teamSpaceId, string failure) => LogOutputsNotKept(logger, teamSpaceId.Value, failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skill {File} of team space {TeamSpace} left out of the generation: {Reason}")]
    private static partial void LogSkillLeftOut(ILogger logger, string teamSpace, string file, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI call of team space {TeamSpace} not journaled, its answer is not used")]
    private static partial void LogCallNotJournaled(ILogger logger, string teamSpace);

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI outputs of team space {TeamSpace} not readable, the AI is asked again: {Failure}")]
    private static partial void LogOutputsNotReadable(ILogger logger, string teamSpace, string failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI outputs of team space {TeamSpace} not kept, the next generation asks the AI again: {Failure}")]
    private static partial void LogOutputsNotKept(ILogger logger, string teamSpace, string failure);
}
