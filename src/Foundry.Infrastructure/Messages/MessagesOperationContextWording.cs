using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words of the context of an operation, from the message files of its language: the labels of the page of the
/// operation (<c>ui.operations.*</c>, the same the web page reads) and those of the Markdown alone (<c>operation.context.*</c>).
/// </summary>
internal sealed class MessagesOperationContextWording : IOperationContextWording
{
    public string Label(Language language, string key, params string[] parameters) => MessageBundle.For(language).Text(key, [.. parameters]);

    public string LabelOr(Language language, string key, string fallback) => MessageBundle.For(language).TextOr(key, fallback);

    public bool Has(Language language, string key) => MessageBundle.For(language).Has(key);
}
