using Foundry.Api.Security;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Api.Shared;

/// <summary>
/// <c>GET /api/messages</c>: the web page's labels, from the message file of the language its user chose (E1.21). Every
/// <c>ui.*</c> key, read as a message pattern like every other message (<c>d''équipe</c> gives <c>d'équipe</c>), its
/// parameters left as <c>{0}</c>, <c>{1}</c>… for the page to fill. Open without sign-in: labels hold no data of a team, and
/// the page shows them before anyone is signed in.
/// </summary>
internal static class MessagesEndpoints
{
    private const string UiPrefix = "ui.";

    /// <summary>More placeholders than any label has: each one stands for itself (a method, not a field read once).</summary>
    private static object[] Placeholders() => [.. Enumerable.Range(0, 32).Select(index => "{" + index + "}")];

    public static RouteGroupBuilder MapMessages(this RouteGroupBuilder api)
    {
        NamesNoOne.On(api.MapGet("/messages", (HttpRequest request) => Labels(RequestLanguage.Of(request))));
        return api;
    }

    internal static UiMessages Labels(Language language)
    {
        var bundle = MessageBundle.For(language);
        var placeholders = Placeholders();
        return new UiMessages(language.Tag, bundle.Keys.Where(key => key.StartsWith(UiPrefix, StringComparison.Ordinal))
            .ToDictionary(key => key, key => bundle.Text(key, placeholders), StringComparer.Ordinal));
    }
}
