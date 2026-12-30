using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Infrastructure.Messages;

/// <summary>The words of a pull request, from the message files of its language (<c>pr.*</c>).</summary>
internal sealed class MessagesPullRequestWording : IPullRequestWording
{
    public string Title(Language language, string api) => MessageBundle.For(language).Text("pr.title", api);

    public string Summary(Language language, int examples, string api) => MessageBundle.For(language).Text("pr.summary", examples, api);

    public string FilesHeading(Language language) => MessageBundle.For(language).Text("pr.files");

    public string Replacing(Language language) => MessageBundle.For(language).Text("pr.replaces");

    public string GroupHeading(Language language, Severity severity, int changes) =>
        MessageBundle.For(language).Text("pr.group." + severity.ToString().ToLowerInvariant(), changes);

    public string Truncated(Language language) => MessageBundle.For(language).Text("pr.truncated");
}
