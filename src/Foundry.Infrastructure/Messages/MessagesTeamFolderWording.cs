using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Infrastructure.Messages;

/// <summary>The words of the pull request of a team folder change, from the message files of its language (<c>pr.teamFolder.*</c>, E5.3, E1.21).</summary>
internal sealed class MessagesTeamFolderWording : ITeamFolderWording
{
    public string Title(Language language, string path) => MessageBundle.For(language).Text("pr.teamFolder.title", path);

    public string Body(Language language, string author, int addedLines, int removedLines) =>
        MessageBundle.For(language).Text("pr.teamFolder.body", author, addedLines, removedLines);

    public string Flagged(Language language, string path, string kind) => MessageBundle.For(language).Text("pr.teamFolder.flagged", path, kind);
}
