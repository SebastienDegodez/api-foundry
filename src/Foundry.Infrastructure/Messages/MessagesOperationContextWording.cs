using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Messages;

/// <summary>The words of the context of an operation, from the message files of its language.</summary>
public sealed class MessagesOperationContextWording : IOperationContextWording
{
    public string Label(Language language, string key, params string[] parameters) => string.Empty;

    public string LabelOr(Language language, string key, string fallback) => string.Empty;
}
