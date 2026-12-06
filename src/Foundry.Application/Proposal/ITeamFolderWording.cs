using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of the words of the pull request of a team folder change in a language (E5.3, E1.21): the entry point owns the
/// message files. Port of the Java <c>TeamFolderWording</c>.
/// </summary>
public interface ITeamFolderWording
{
    /// <summary>« foundry: edit .foundry/config.yaml ».</summary>
    string Title(Language language, string path);

    /// <summary>« Edited in Foundry by Claire: 1 line added, 0 removed. »</summary>
    string Body(Language language, string author, int addedLines, int removedLines);

    /// <summary>
    /// « Warning: .foundry/dictionaries/test-logins.yaml holds a value that looks like a credential (password); check it is
    /// a test value. »: a flag of the no-secret check, added to the body so that the reviewers see it (E1.10).
    /// </summary>
    string Flagged(Language language, string path, string kind);
}
