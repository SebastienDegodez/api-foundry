using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.Toolkit.Messages;

namespace Foundry.Cli;

/// <summary>
/// The words of a pull request description, read from the message file of the team space's language (E1.21): the checks of
/// E1.10 read that text too.
/// </summary>
internal sealed class MessagesPullRequestWording : IPullRequestWording
{
    private readonly Dictionary<Language, MessageBundle> bundles = [];

    public string Title(Language language, string api) => In(language).Text("pr.title", api);

    public string Summary(Language language, int examples, string api) => In(language).Text("pr.summary", examples, api);

    public string FilesHeading(Language language) => In(language).Text("pr.files");

    public string Replacing(Language language) => In(language).Text("pr.replaces");

    public string GroupHeading(Language language, Severity severity, int changes) => In(language).Text("pr.group." + severity.Text(), changes);

    public string Truncated(Language language) => In(language).Text("pr.truncated");

    private MessageBundle In(Language language)
    {
        if (!bundles.TryGetValue(language, out var bundle))
        {
            bundle = MessageBundle.ForCommandLine(language);
            bundles[language] = bundle;
        }
        return bundle;
    }
}
